using AutoMapper;
using DomainQE.Models;
using EventBus.Messages.Core;
using EventBus.Messages.Events;
using HealthChecks.UI.Client;
using MassTransit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Models;
using NLog.Extensions.Logging;
using StandardAddress.Model;
using StandardAddressAPI.EventBusConsumer;
using StandardAddressAPI.Models;
using StandardAddressDataAccess;
using StandardAddressDataAccess.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Threading.Tasks;

namespace StandardAddressAPI
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            var fac = LoggerFactory.Create((builder) =>
            {
                builder.SetMinimumLevel(LogLevel.Information);
                builder.AddEventLog();
                builder.AddNLog();
            });
            Logger<Startup> myLogger = new Logger<Startup>(fac);
            services.Configure<DatabaseOptions>(options =>
            {
                options.QuotingSqlServerConnectionString = Configuration.GetConnectionString(
                    "QuotingSqlServer"
                );
            });

            services.Configure<ServerConfiguration>((options) =>
            {
                options.ElasticAPMConfig = new ElasticAPM
                {
                    ServiceName = Configuration.GetSection("ElasticAPM")["ServiceName"],
                    SecretToken = Configuration.GetSection("ElasticAPM")["SecretToken"],
                    ServerUrl = Configuration.GetSection("ElasticAPM")["ServerUrl"],
                    Environment = Configuration.GetSection("ElasticAPM")["Environment"],
                };

                options.MelissaDataClientBaseUrl = Configuration.GetSection("Server")[
                    "MelissaDataClientLink"
                ];

                if (Shared.StringHelper.CompareString(options.ElasticAPMConfig?.Environment, "DEV", Shared.StringHelper.ComparisonType.Equals))
                {
                    myLogger.LogInformation("Attempting to get Dev MD");
                    options.MelissaDataCustomerID = Configuration[EnvironmentVariables.MELISSA_DATA_CUSTOMER_ID];
                }
                else
                {
                    myLogger.LogInformation("Attempting to get ENV MD");
                    options.MelissaDataCustomerID = Environment.GetEnvironmentVariable($"{EnvironmentVariables.MELISSA_DATA_CUSTOMER_ID}_{options.ElasticAPMConfig.Environment}");
                }

                if (!string.IsNullOrEmpty(options?.MelissaDataCustomerID))
                {
                    myLogger.LogInformation("Found MD");
                }
                else
                {
                    myLogger.LogInformation("NOT Found MD");
                }

                options.QEUrl = Configuration.GetSection("Server:QE_Service")["Url"];
                options.ServiceAvailabilityUrl = Configuration.GetSection(
                    "Server:Service_Availability_Service"
                )["Url"];
            });

            services.AddAllElasticApm();
            services.AddAutoMapper(typeof(AssemblyReference).Assembly);
            // MassTransit-RabbitMQ Configuration
            services.AddMassTransit(config =>
            {
                config.AddConsumer<AddressEventConsumer>();

                config.UsingRabbitMq(
                    (ctx, cfg) =>
                    {
                        cfg.Host(Configuration["EventBusSettings:HostAddress"]);

                        cfg.ReceiveEndpoint(
                            EventBusConstants.AddressQueue,
                            c =>
                            {
                                c.ConfigureConsumer<AddressEventConsumer>(ctx);
                            }
                        );
                    }
                );
            });

            // General Configuration
            services.AddScoped<AddressEventConsumer>();
            services.AddScoped<StandardAddressRepository>();

            services.AddControllers();

            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "StandardAddress", Version = "v1" });
            });

            services
                .AddHealthChecks()
                .AddSqlServer(Configuration.GetConnectionString("QuotingSqlServer"));
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            app.UseDeveloperExceptionPage();
            app.UseSwagger();
            app.UseSwaggerUI(c => c.SwaggerEndpoint("v1/swagger.json", "StandardAddress v1"));

            app.UseHttpsRedirection();

            app.UseRouting();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapHealthChecks(
                    "/hc",
                    new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions()
                    {
                        Predicate = _ => true,
                        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse,
                    }
                );
            });
        }
    }
}
