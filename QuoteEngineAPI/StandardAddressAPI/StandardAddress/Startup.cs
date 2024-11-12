using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Models;
using StandardAddressDataAccess.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using StandardAddressDataAccess;
using StandardAddressAPI.Models;
using MassTransit;
using EventBus.Messages.Core;
using StandardAddressAPI.EventBusConsumer;
using HealthChecks.UI.Client;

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
                options.QuotingSqlServerConnectionString = Configuration.GetConnectionString("QuotingSqlServer");
            });
            
            services.Configure<ServerConfiguration>(options =>
            {
                options.MelissaDataClientBaseUrl = Configuration.GetSection("Server")["MelissaDataClientLink"];
                options.MelissaDataCustomerID = Configuration.GetSection("Server")["MelissaDataCustomerID"];
                options.QEUrl = Configuration.GetSection("Server:QE_Service")["Url"];
                options.ServiceAvailabilityUrl = Configuration.GetSection("Server:Service_Availability_Service")["Url"];

                options.ElasticAPMConfig = new ElasticAPM
                {
                    ServiceName = Configuration.GetSection("Server:ElasticAPM")["ServiceName"],
                    SecretToken = Configuration.GetSection("Server:ElasticAPM")["SecretToken"],
                    ServerUrl = Configuration.GetSection("Server:ElasticAPM")["ServerUrl"],
                    Environment = Configuration.GetSection("Server:ElasticAPM")["Environment"],
                };
            });

            services.AddAutoMapper(typeof(Startup));
            services.AddAllElasticApm();

            // MassTransit-RabbitMQ Configuration
            services.AddMassTransit(config => {

                config.AddConsumer<AddressEventConsumer>();

                config.UsingRabbitMq((ctx, cfg) => {
                    cfg.Host(Configuration["EventBusSettings:HostAddress"]);

                    cfg.ReceiveEndpoint(EventBusConstants.AddressQueue, c => {
                        c.ConfigureConsumer<AddressEventConsumer>(ctx);
                    });
                });
            });
            services.AddMassTransitHostedService();
            
            // General Configuration
            services.AddScoped<AddressEventConsumer>();
            services.AddScoped<StandardAddressRepository>();
            
            services.AddControllers();

            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "StandardAddress", Version = "v1" });
            });

            services.AddHealthChecks()
                 .AddSqlServer(Configuration.GetConnectionString("QuotingSqlServer"));
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
           

            //if (env.IsDevelopment())
            //{
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI(c => c.SwaggerEndpoint("v1/swagger.json", "StandardAddress v1"));
           // }

            app.UseHttpsRedirection();

            app.UseRouting();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapHealthChecks("/hc", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions()
                {
                    Predicate = _ => true,
                    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
                });
            });
        }
    }
}
