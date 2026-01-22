using System;
using System.Reflection.Metadata;
using System.Text.Json.Serialization;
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
                options.Username = Configuration.GetSection("Server:SFConfig")["userName"];
                options.Password = Configuration.GetSection("Server:SFConfig")["password"];
                options.ClientID = Configuration.GetSection("Server:SFConfig")["clientId"];
                options.ClientSecret = Configuration.GetSection("Server:SFConfig")["ClientSecret"];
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
                options.Env1_Username = Configuration.GetSection("Server:SFConfig:Env1")[
                    "userName"
                ];
                options.Env1_Password = Configuration.GetSection("Server:SFConfig:Env1")[
                    "password"
                ];
                options.Env1_ClientID = Configuration.GetSection("Server:SFConfig:Env1")[
                    "clientId"
                ];
                options.Env1_ClientSecret = Configuration.GetSection("Server:SFConfig:Env1")[
                    "ClientSecret"
                ];

                options.Env2_Name = Configuration.GetSection("Server:SFConfig:Env2")["EnvName"];
                options.Env2_BaseUrl = Configuration.GetSection("Server:SFConfig:Env2")["baseUrl"];
                options.Env2_Username = Configuration.GetSection("Server:SFConfig:Env2")[
                    "userName"
                ];
                options.Env2_Password = Configuration.GetSection("Server:SFConfig:Env2")[
                    "password"
                ];
                options.Env2_ClientID = Configuration.GetSection("Server:SFConfig:Env2")[
                    "clientId"
                ];
                options.Env2_ClientSecret = Configuration.GetSection("Server:SFConfig:Env2")[
                    "ClientSecret"
                ];

                options.Env3_Name = Configuration.GetSection("Server:SFConfig:Env3")["EnvName"];
                options.Env3_BaseUrl = Configuration.GetSection("Server:SFConfig:Env3")["baseUrl"];
                options.Env3_Username = Configuration.GetSection("Server:SFConfig:Env3")[
                    "userName"
                ];
                options.Env3_Password = Configuration.GetSection("Server:SFConfig:Env3")[
                    "password"
                ];
                options.Env3_ClientID = Configuration.GetSection("Server:SFConfig:Env3")[
                    "clientId"
                ];
                options.Env3_ClientSecret = Configuration.GetSection("Server:SFConfig:Env3")[
                    "ClientSecret"
                ];

                options.Env4_Name = Configuration.GetSection("Server:SFConfig:Env4")["EnvName"];
                options.Env4_BaseUrl = Configuration.GetSection("Server:SFConfig:Env4")["baseUrl"];
                options.Env4_Username = Configuration.GetSection("Server:SFConfig:Env4")[
                    "userName"
                ];
                options.Env4_Password = Configuration.GetSection("Server:SFConfig:Env4")[
                    "password"
                ];
                options.Env4_ClientID = Configuration.GetSection("Server:SFConfig:Env4")[
                    "clientId"
                ];
                options.Env4_ClientSecret = Configuration.GetSection("Server:SFConfig:Env4")[
                    "ClientSecret"
                ];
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

            services
                .AddHealthChecks()
                .AddSqlServer(Configuration.GetConnectionString("QuoteSqlServerConnectionString"));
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
            //if (env.IsDevelopment())
            // {
            app.UseDeveloperExceptionPage();
            app.UseSwagger();
            app.UseSwaggerUI(c =>
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "QuoteEngineAPI v1")
            );
            //}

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
