#region Using
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MassTransit;
using Domain.Configuration;
using Domain.SARepositories;
using ServiceAvailabilityAPI.Repositories;
using EventBus.Messages.Core;
using ServiceAvailabilityAPI.EventBusConsumer;
using NetworkIntelligence.Services;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
#endregion

namespace ServiceAvailabilityAPI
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
                options.ApplicationName = "QuoteEngine";
                options.ApplicationCode = "QE";
                options.QuotingConnectionString = Configuration.GetConnectionString("QuotingConnectionString");
                options.QuotingDataStoreConnectionString = Configuration.GetConnectionString("QuotingDataStoreConnectionString");
            });

            services.Configure<ServerConfiguration>(options =>
            {
                options.MasterStreamAPIUrl = Configuration.GetSection("Server")["MasterStreamAPIUrl"];
                options.token1 = Configuration.GetSection("Server:rfqeasyquote")["Token"];
                options.tokenSecret1 = Configuration.GetSection("Server:rfqeasyquote")["Secret"];

                options.token2 = Configuration.GetSection("Server:rfqgetquote")["Token"];
                options.tokenSecret2 = Configuration.GetSection("Server:rfqgetquote")["Secret"];

                options.NetworkIntelligenceApiV6Config = new ServerConfiguration.NetworkIntelligenceApiV6
                {
                    BaseUrl = Configuration.GetSection("Server:NetworkIntelligenceApiV6")["BaseUrl"],
                    PrimaryKey = Configuration.GetSection("Server:NetworkIntelligenceApiV6")["PrimaryKey"],
                    SecondaryKey = Configuration.GetSection("Server:NetworkIntelligenceApiV6")["SecondaryKey"]
                };


                options.ConnectedWorldBuildingSilverConfig = new ServerConfiguration.NetworkIntelligenceApiV6
                {
                    BaseUrl = Configuration.GetSection("Server:ConnectedWorldBuildingSilver")["BaseUrl"],
                    PrimaryKey = Configuration.GetSection("Server:ConnectedWorldBuildingSilver")["PrimaryKey"],
                    SecondaryKey = Configuration.GetSection("Server:ConnectedWorldBuildingSilver")["SecondaryKey"]
                };


                options.PIMAPIConfig = new ServerConfiguration.PIMAPI
                {
                    PimAuthUrl = Configuration.GetSection("Server:PIMAPIConfig")["AuthUrl"],
                    PimBaseUrl = Configuration.GetSection("Server:PIMAPIConfig")["BaseUrl"],
                    PimClientID = Configuration.GetSection("Server:PIMAPIConfig")["ClientId"],
                    PimClientSecret = Configuration.GetSection("Server:PIMAPIConfig")["ClientSecret"],
                };
               


            });

            //services.Configure<ServerConfiguration>(options =>
            //{
            //    options.PartnerAPILinkUrl = Configuration.GetSection("Server")["PartnerAPILink"];
            //});

            // MassTransit-RabbitMQ Configuration
            services.AddMassTransit(config => {

                config.AddConsumer<DIAServiceEventConsumer>();
                config.AddConsumer<NetworkIntelligenceConsumer>();

                config.UsingRabbitMq((ctx, cfg) => {
                    cfg.Host(Configuration["EventBusSettings:HostAddress"]);
                    cfg.UseHealthCheck(ctx);

                    cfg.ReceiveEndpoint(EventBusConstants.ServiceDIAQueue, c => {
                        c.ConfigureConsumer<DIAServiceEventConsumer>(ctx);
                    });
                    cfg.ReceiveEndpoint(EventBusConstants.ServiceBBQueue, c => {
                        c.ConfigureConsumer<NetworkIntelligenceConsumer>(ctx);
                    });
                });
            });
            services.AddMassTransitHostedService();

            // General Configuration
            services.AddScoped<DIAServiceEventConsumer>();
            services.AddScoped<NetworkIntelligenceConsumer>();
            services.AddScoped<ServiceAvailabilityRepository>();
            services.AddScoped<NetworkIntelligenceService>();
            services.AddScoped<NetworkIntelligenceRepository>();
            services.AddScoped<QuoteRepository>();
            services.AddScoped<QuoteDataStoreRepository>();
            services.AddControllers();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "ServiceAvailabilityAPI", Version = "v1" });
            });

            services.AddHealthChecks()
                    .AddSqlServer(Configuration.GetConnectionString("ServiceAvailabilitySqlServerConnectionString"));
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            //if (env.IsDevelopment())
            //{
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "ServiceAvailabilityAPI v1"));
            //}

            app.UseHttpsRedirection();

            app.UseRouting();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapHealthChecks("/hc", new HealthCheckOptions()
                {
                    Predicate = _ => true,
                    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
                });
            });
        }
    }
}
