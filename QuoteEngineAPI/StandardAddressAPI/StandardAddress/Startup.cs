using AutoMapper;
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
            services.Configure<DatabaseOptions>(options =>
            {
                options.QuotingSqlServerConnectionString = Configuration.GetConnectionString(
                    "QuotingSqlServer"
                );
            });

            services.Configure<ServerConfiguration>(options =>
            {
                options.MelissaDataClientBaseUrl = Configuration.GetSection("Server")[
                    "MelissaDataClientLink"
                ];
                options.MelissaDataCustomerID = Configuration.GetSection("Server")[
                    "MelissaDataCustomerID"
                ];
                options.QEUrl = Configuration.GetSection("Server:QE_Service")["Url"];
                options.ServiceAvailabilityUrl = Configuration.GetSection(
                    "Server:Service_Availability_Service"
                )["Url"];

                options.ElasticAPMConfig = new ElasticAPM
                {
                    ServiceName = Configuration.GetSection("Server:ElasticAPM")["ServiceName"],
                    SecretToken = Configuration.GetSection("Server:ElasticAPM")["SecretToken"],
                    ServerUrl = Configuration.GetSection("Server:ElasticAPM")["ServerUrl"],
                    Environment = Configuration.GetSection("Server:ElasticAPM")["Environment"],
                };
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
