using DomainQE.Configuration;
using DomainQE.Models;
using DomainQE.Repositories;
using EventBus.Messages.Core;
using HealthChecks.UI.Client;
using MassTransit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Models;
using NLog.Extensions.Logging;
using QuoteEngineAPI.EventBusConsumer;
using QuoteEngineAPI.Service;
using System;
using System.Reflection.Metadata;
using System.Text.Json.Serialization;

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
            var fac = LoggerFactory.Create((builder) =>
            {
                builder.SetMinimumLevel(LogLevel.Information);
                builder.AddEventLog();
                builder.AddNLog();
            });
            Logger<Startup> myLogger = new Logger<Startup>(fac);

            services.Configure<ServerConfiguration>(options =>
            {
                // Elastic APM
                options.ElasticAPMConfig = new ServerConfiguration.ElasticAPM
                {
                    ServiceName = Configuration.GetSection("ElasticAPM")["ServiceName"],
                    SecretToken = Configuration.GetSection("ElasticAPM")["SecretToken"],
                    ServerUrl = Configuration.GetSection("ElasticAPM")["ServerUrl"],
                    Environment = Configuration.GetSection("ElasticAPM")["Environment"],
                };

                bool isDev = Shared.StringHelper.CompareString(
                    options.ElasticAPMConfig.Environment,
                    "DEV",
                    Shared.StringHelper.ComparisonType.Equals
                );

                options.AddressUrl = Configuration.GetSection("Server:Address_Service")["Url"];
                options.ServiceAvailabilityUrl = Configuration.GetSection(
                    "Server:Service_Availability_Service"
                )["Url"];

                options.QuoteSqlServerConnectionString = isDev
                    ? Configuration[EnvironmentVariables.QE_QUOTING_DB]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.QE_QUOTING_DB);

                myLogger.LogInformation($"Found QE DB Connection String: {!string.IsNullOrEmpty(options.QuoteSqlServerConnectionString)}");

                options.CPSAPIConfig = new ServerConfiguration.CPSConfig
                {
                    BaseUrl = Configuration.GetSection("Server:CentralPricingService")["baseUrl"],
                    UtilitiesRoute = Configuration.GetSection("Server:CentralPricingService")[
                        "utilitiesRoute"
                    ],
                    VoCRoute = Configuration.GetSection("Server:CentralPricingService")["vocRoute"],
                    CircuitSpeedRoute = Configuration.GetSection("Server:CentralPricingService")[
                        "circuitSpeedRoute"
                    ],
                    SaveRequestResponse = Convert.ToBoolean(
                        Configuration.GetSection("Server:CentralPricingService")[
                            "saveRequestResponse"
                        ]
                    ),
                };

                options.BaseUrl = Configuration.GetSection("Server:SFConfig")["baseUrl"];
                options.ServiceRoute = Configuration.GetSection("Server:SFConfig")["serviceRoute"];
                options.AuthRoute = Configuration.GetSection("Server:SFConfig")["authRoute"];
                options.GrantType = Configuration.GetSection("Server:SFConfig")["grantType"];

                options.Username = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_USER]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_USER);
                options.Password = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_PASS]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_PASS);
                options.ClientID = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_CLIENT_ID]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_CLIENT_ID);
                options.ClientSecret = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_CLIENT_SECRET]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_CLIENT_SECRET);

                options.SFOrigin = Configuration.GetSection("Server:SFConfig")["SFOrigin"];
                options.QuoteSubmissionRoute = Configuration.GetSection("Server:SFConfig")[
                    "quoteSubmissionRoute"
                ];
                options.QuoteStatusRoute = Configuration.GetSection("Server:SFConfig")[
                    "quoteStatusRoute"
                ];

                //Dyn Env if available
                options.Env1_Name = Configuration.GetSection("Server:SFConfig:Env1")["EnvName"];
                options.Env1_BaseUrl = Configuration.GetSection("Server:SFConfig:Env1")["baseUrl"];

                options.Env1_Username = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_1_USER]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_1_USER);
                options.Env1_Password = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_1_PASS]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_1_PASS);
                options.Env1_ClientID = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_1_CLIENT_ID]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_1_CLIENT_ID);
                options.Env1_ClientSecret = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_1_CLIENT_SECRET]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_1_CLIENT_SECRET);

                options.Env2_Name = Configuration.GetSection("Server:SFConfig:Env2")["EnvName"];
                options.Env2_BaseUrl = Configuration.GetSection("Server:SFConfig:Env2")["baseUrl"];

                options.Env2_Username = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_2_USER]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_2_USER);
                options.Env2_Password = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_2_PASS]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_2_PASS);
                options.Env2_ClientID = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_2_CLIENT_ID]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_2_CLIENT_ID);
                options.Env2_ClientSecret = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_2_CLIENT_SECRET]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_2_CLIENT_SECRET);

                options.Env3_Name = Configuration.GetSection("Server:SFConfig:Env3")["EnvName"];
                options.Env3_BaseUrl = Configuration.GetSection("Server:SFConfig:Env3")["baseUrl"];

                options.Env3_Username = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_3_USER]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_3_USER);
                options.Env3_Password = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_3_PASS]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_3_PASS);
                options.Env3_ClientID = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_3_CLIENT_ID]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_3_CLIENT_ID);
                options.Env3_ClientSecret = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_3_CLIENT_SECRET]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_3_CLIENT_SECRET);

                options.Env4_Name = Configuration.GetSection("Server:SFConfig:Env4")["EnvName"];
                options.Env4_BaseUrl = Configuration.GetSection("Server:SFConfig:Env4")["baseUrl"];

                options.Env4_Username = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_4_USER]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_4_USER);
                options.Env4_Password = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_4_PASS]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_4_PASS);
                options.Env4_ClientID = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_4_CLIENT_ID]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_4_CLIENT_ID);
                options.Env4_ClientSecret = isDev
                    ? Configuration[EnvironmentVariables.SF_CONFIG_ENV_4_CLIENT_SECRET]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.SF_CONFIG_ENV_4_CLIENT_SECRET);
            });

            services.AddCors(option =>
            {
                option.AddDefaultPolicy(builder =>
                {
                    builder
                        .WithOrigins(
                            "http://localhost:4200",
                            "https://qemgrsit.granitenet.com",
                            "https://qemgruat.granitenet.com",
                            "https://qemgr.granitenet.com"
                        )
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });

            services.AddAllElasticApm();
            services.AddMemoryCache();
            services.AddAutoMapper(typeof(AssemblyReference).Assembly);
            // MassTransit-RabbitMQ Configuration
            services.AddMassTransit(config =>
            {
                config.AddConsumer<AddressResponseEventConsumer>();
                config.AddConsumer<ResumableQuoteEventConsumer>();
                config.AddConsumer<ServiceAvailabilityDIAResponseEventConsumer>();
                config.AddConsumer<ServiceAvailabilityBBResponseEventConsumer>();
                config.AddConsumer<ServiceAvailabilityResponseEventConsumer>();
                config.AddConsumer<ServiceAvailabilityPOTSResponseEventConsumer>();

                config.UsingRabbitMq(
                    (ctx, cfg) =>
                    {
                        cfg.Host(Configuration["EventBusSettings:HostAddress"]);
                        cfg.ReceiveEndpoint(
                            EventBusConstants.AddressResponseQueue,
                            c =>
                            {
                                c.ConfigureConsumer<AddressResponseEventConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ResumableQueue,
                            c =>
                            {
                                c.ConfigureConsumer<ResumableQuoteEventConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceResponseDIAQueue,
                            c =>
                            {
                                c.ConfigureConsumer<ServiceAvailabilityDIAResponseEventConsumer>(
                                    ctx
                                );
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceResponseBBQueue,
                            c =>
                            {
                                c.ConfigureConsumer<ServiceAvailabilityBBResponseEventConsumer>(
                                    ctx
                                );
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceResponseQueue,
                            c =>
                            {
                                c.ConfigureConsumer<ServiceAvailabilityResponseEventConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceResponsePOTSQueue,
                            c =>
                            {
                                c.ConfigureConsumer<ServiceAvailabilityPOTSResponseEventConsumer>(
                                    ctx
                                );
                            }
                        );
                    }
                );
            });

            // General Configuration
            services.AddScoped<AddressResponseEventConsumer>();
            services.AddScoped<ResumableQuoteEventConsumer>();
            services.AddScoped<ServiceAvailabilityDIAResponseEventConsumer>();
            services.AddScoped<ServiceAvailabilityBBResponseEventConsumer>();
            services.AddScoped<ServiceAvailabilityResponseEventConsumer>();
            services.AddScoped<ServiceAvailabilityPOTSResponseEventConsumer>();
            services.AddScoped<QuoteRepository>();
            services.AddScoped<QuoteAutoResponseService>();
            services.AddScoped<SpecialPricingService>();
            services.AddControllers();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "QuoteEngineAPI", Version = "v1" });
            });

/*            services
                .AddHealthChecks()
                .AddSqlServer(Configuration.GetConnectionString("QuoteSqlServerConnectionString"));*/
            services
                .AddControllers()
                .AddJsonOptions(opts =>
                {
                    opts.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                });
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            app.UseDeveloperExceptionPage();
            app.UseSwagger();
            app.UseSwaggerUI(c =>
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "QuoteEngineAPI v1")
            );

            app.UseHttpsRedirection();

            app.UseRouting();

            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapHealthChecks(
                    "/hc",
                    new HealthCheckOptions()
                    {
                        Predicate = _ => true,
                        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse,
                    }
                );
            });
        }
    }
}
