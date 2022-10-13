using DomainQE.Configuration;
using DomainQE.Repositories;
using EventBus.Messages.Core;
using HealthChecks.UI.Client;
using MassTransit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using QuoteEngineAPI.EventBusConsumer;
using QuoteEngineAPI.Service;

namespace QuoteEngineAPI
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
                options.QuoteSqlServerConnectionString = Configuration.GetConnectionString("QuoteSqlServerConnectionString");
            });

            services.Configure<ServerConfiguration>(options =>
            {
                options.AddressUrl = Configuration.GetSection("Server:Address_Service")["Url"];
                options.ServiceAvailabilityUrl = Configuration.GetSection("Server:Service_Availability_Service")["Url"];

                options.BaseUrl = Configuration.GetSection("Server:SFConfig")["baseUrl"];
                options.ServiceRoute = Configuration.GetSection("Server:SFConfig")["serviceRoute"];
                options.AuthRoute = Configuration.GetSection("Server:SFConfig")["authRoute"];
                options.GrantType = Configuration.GetSection("Server:SFConfig")["grantType"];
                options.Username = Configuration.GetSection("Server:SFConfig")["userName"];
                options.Password = Configuration.GetSection("Server:SFConfig")["password"];
                options.ClientID = Configuration.GetSection("Server:SFConfig")["clientId"];
                options.ClientSecret = Configuration.GetSection("Server:SFConfig")["ClientSecret"];
                options.SFOrigin = Configuration.GetSection("Server:SFConfig")["SFOrigin"];
                options.QuoteSubmissionRoute = Configuration.GetSection("Server:SFConfig")["quoteSubmissionRoute"];
            });

            services.AddCors(option =>
            {
                option.AddDefaultPolicy(builder =>
                {
                    builder.WithOrigins("http://localhost:4200","https://qemgrsit.granitenet.com", "https://qemgruat.granitenet.com", "https://qemgr.granitenet.com")
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });

            services.AddAutoMapper(typeof(Startup));

            // MassTransit-RabbitMQ Configuration
            services.AddMassTransit(config =>
            {
                config.AddConsumer<AddressResponseEventConsumer>();
                config.AddConsumer<ResumableQuoteEventConsumer>();
                config.AddConsumer<ServiceAvailabilityResponseEventConsumer>();
                config.AddConsumer<ServiceAvailabilityBBResponseEventConsumer>();
                config.AddConsumer<ServiceAvailabilityPOTSResponseEventConsumer>();

                config.UsingRabbitMq((ctx, cfg) =>
                {
                    cfg.Host(Configuration["EventBusSettings:HostAddress"]);
                    cfg.ReceiveEndpoint(EventBusConstants.AddressResponseQueue, c =>
                    {
                        c.ConfigureConsumer<AddressResponseEventConsumer>(ctx);
                    });
                    cfg.ReceiveEndpoint(EventBusConstants.ResumableQueue, c =>
                    {
                        c.ConfigureConsumer<ResumableQuoteEventConsumer>(ctx);
                    });
                    cfg.ReceiveEndpoint(EventBusConstants.ServiceResponseDIAQueue, c =>
                    {
                        c.ConfigureConsumer<ServiceAvailabilityResponseEventConsumer>(ctx);
                    });
                    cfg.ReceiveEndpoint(EventBusConstants.ServiceResponseBBQueue, c =>
                    {
                        c.ConfigureConsumer<ServiceAvailabilityBBResponseEventConsumer>(ctx);
                    });
                    cfg.ReceiveEndpoint(EventBusConstants.ServiceResponsePOTSQueue, c =>
                    {
                        c.ConfigureConsumer<ServiceAvailabilityPOTSResponseEventConsumer>(ctx);
                    });
                });
            });
            services.AddMassTransitHostedService();
            // General Configuration
            services.AddScoped<AddressResponseEventConsumer>();
            services.AddScoped<ResumableQuoteEventConsumer>();
            services.AddScoped<ServiceAvailabilityResponseEventConsumer>();
            services.AddScoped<ServiceAvailabilityBBResponseEventConsumer>();
            services.AddScoped<ServiceAvailabilityPOTSResponseEventConsumer>();
            services.AddScoped<QuoteRepository>();
            services.AddScoped<QuoteAutoResponseService>();
            services.AddControllers();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "QuoteEngineAPI", Version = "v1" });
            });

            services.AddHealthChecks()
                .AddSqlServer(Configuration.GetConnectionString("QuoteSqlServerConnectionString"));
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            //if (env.IsDevelopment())
           // {
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "QuoteEngineAPI v1"));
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
