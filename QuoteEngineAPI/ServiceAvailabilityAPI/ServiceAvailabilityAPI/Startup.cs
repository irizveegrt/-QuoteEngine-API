#region Using
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Threading.Tasks;
using Domain.Configuration;
using Domain.Model;
using Domain.Repositories;
using Domain.SARepositories;
using DomainQE.Models;
using EbondedCarrier.Services;
using Elastic.Apm.AspNetCore;
using EventBus.Messages.Core;
using HealthChecks.UI.Client;
using MassTransit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using NetworkIntelligence.Services;
using RabbitMQ.Client;
using ServiceAvailabilityAPI.EventBusConsumer;
using ServiceAvailabilityAPI.Handlers;
using ServiceAvailabilityAPI.NAPService;
using ServiceAvailabilityAPI.Repositories;
using ServiceAvailabilityAPI.Services;
using ServiceAvailabilityAPI.Services.HostedServices;
using ServiceAvailabilityAPI.Services.PIM;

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
            services.AddMemoryCache();
            services.Configure<ServerConfiguration>(options =>
            {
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

                options.QuotingConnectionString = isDev ?
                    Configuration[EnvironmentVariables.QE_QUOTING_DB]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.QE_QUOTING_DB);

                options.CornerstoneConnection = isDev ?
                    Configuration[EnvironmentVariables.CORNERSTONE_DB]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.CORNERSTONE_DB);

                options.CornerstoneBroadbandConnection = isDev ?
                    Configuration[EnvironmentVariables.CORNERSTONE_BROADBAND_DB]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.CORNERSTONE_BROADBAND_DB);

                options.CornerstoneCanadaConnection = isDev ?
                    Configuration[EnvironmentVariables.CORNERSTONE_CANADA_DB]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.CORNERSTONE_CANADA_DB);

                options.QEUrl = Configuration.GetSection("Server:QE_Service")["Url"];

                options.MasterstreamConfig = new ServerConfiguration.MasterstreamAPIConfig
                {
                    MasterStreamAPIUrl = Configuration.GetSection("Server")[
                        "MasterStreamAPIUrl"
                    ],
                    EasyQuoteToken = isDev ?
                        Configuration[EnvironmentVariables.MASTERSTREAM_EASY_TOKEN]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.MASTERSTREAM_EASY_TOKEN),
                    EasyQuoteSecret = isDev ?
                        Configuration[EnvironmentVariables.MASTERSTREAM_EASY_SECRET]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.MASTERSTREAM_EASY_SECRET),
                    GetQuoteToken = isDev ?
                        Configuration[EnvironmentVariables.MASTERSTREAM_GET_TOKEN]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.MASTERSTREAM_GET_TOKEN),
                    GetQuoteSecret = isDev ?
                        Configuration[EnvironmentVariables.MASTERSTREAM_GET_SECRET]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.MASTERSTREAM_GET_SECRET),
                };

                options.RedisConfig = new ServerConfiguration.RedisAPIConfig
                {
                    Url = Configuration.GetSection("Server:Redis")["Url"],
                    User = Configuration.GetSection("Server:Redis")["User"],
                    Password = isDev ?
                        Configuration[EnvironmentVariables.REDIS_PASS]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.REDIS_PASS),
                    Enabled = Convert.ToBoolean(
                        Configuration.GetSection("Server:Redis")["Enabled"]
                    ),
                };

                options.ExchangeAPIConfig = new ServerConfiguration.ExchangeAPI
                {
                    BaseUrl = Configuration.GetSection("Server:ExchangeAPI")["BaseUrl"],
                    APIKey = isDev ?
                        Configuration[EnvironmentVariables.EXCHANGE_API_KEY]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.EXCHANGE_API_KEY),
                };

                options.NetworkIntelligenceApiV6Config =
                    new ServerConfiguration.NetworkIntelligenceApiV6
                    {
                        BaseUrl = Configuration.GetSection("Server:NetworkIntelligenceApiV6")[
                            "BaseUrl"
                        ],
                        PrimaryKey = isDev
                            ? Configuration[EnvironmentVariables.NETWORK_INTELLIGENCE_KEY]
                            : Environment.GetEnvironmentVariable(
                                EnvironmentVariables.NETWORK_INTELLIGENCE_KEY
                            ),
                    };

                options.ConnectedWorldBuildingSilverConfig =
                    new ServerConfiguration.NetworkIntelligenceApiV6
                    {
                        BaseUrl = Configuration.GetSection("Server:ConnectedWorldBuildingSilver")[
                            "BaseUrl"
                        ],
                        PrimaryKey = isDev
                            ? Configuration[EnvironmentVariables.BUILDING_SILVER_KEY]
                            : Environment.GetEnvironmentVariable(
                                EnvironmentVariables.BUILDING_SILVER_KEY
                            ),
                    };

                options.CmsApiConfig = new ServerConfiguration.CmsApi
                {
                    CmsAuthUrl = Configuration.GetSection("Server:CMSAPIConfig")["AuthUrl"],
                    CmsBaseUrl = Configuration.GetSection("Server:CMSAPIConfig")["BaseUrl"],
                    CmsClientId = isDev ?
                        Configuration[EnvironmentVariables.CMS_CLIENT_ID]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.CMS_CLIENT_ID),
                    CmsClientSecret = isDev ?
                        Configuration[EnvironmentVariables.CMS_CLIENT_SECRET]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.CMS_CLIENT_SECRET),
                };

                options.PIMAPIConfig = new ServerConfiguration.PIMAPI
                {
                    PimAuthUrl = Configuration.GetSection("Server:PIMAPIConfig")["AuthUrl"],
                    PimBaseUrl = Configuration.GetSection("Server:PIMAPIConfig")["BaseUrl"],
                    PimClientID = isDev ?
                        Configuration[EnvironmentVariables.PIM_CLIENT_ID]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.PIM_CLIENT_ID),
                    PimClientSecret = isDev ?
                        Configuration[EnvironmentVariables.PIM_CLIENT_SECRET]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.PIM_CLIENT_SECRET),
                };

                options.ComcastAPIConfig = new ServerConfiguration.ComcastAPI
                {
                    ApiUrl = Configuration.GetSection("Server:ComcastAPIConfig")["ApiUrl"],
                    AuthToken = isDev ?
                        Configuration[EnvironmentVariables.COMCAST_API_KEY]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.COMCAST_API_KEY),
                    Enabled = Convert.ToBoolean(
                        Configuration.GetSection("Server:ComcastAPIConfig")["Enabled"]
                    ),
                };

                options.TelusAPIConfig = new ServerConfiguration.TelusAPI
                {
                    CertName = Configuration.GetSection("Server:TelusAPIConfig")["CertName"],
                    APIKey = isDev ?
                        Configuration[EnvironmentVariables.TELUS_API_KEY]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.TELUS_API_KEY),
                    AddressValidationUrl = Configuration.GetSection("Server:TelusAPIConfig")[
                        "AddressValidationBaseURL"
                    ],
                    ServiceQualificationUrl = Configuration.GetSection("Server:TelusAPIConfig")[
                        "ServiceQualificationBaseURL"
                    ],
                };
                options.VerizonAPIConfig = new ServerConfiguration.VerizonAPI
                {
                    APIUrl = Configuration.GetSection("Server:VerizonAPIConfig")["APIUrl"],
                    CertName = Configuration.GetSection("Server:VerizonAPIConfig")["CertName"],
                    apiKey = isDev ?
                        Configuration[EnvironmentVariables.VERIZON_API_KEY]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.VERIZON_API_KEY),
                    authType = Configuration.GetSection("Server:VerizonAPIConfig")["authType"],
                    Enabled = Convert.ToBoolean(
                        Configuration.GetSection("Server:VerizonAPIConfig")["Enabled"]
                    ),
                };
                options.VerizonV2APIConfig = new ServerConfiguration.VerizonAPI
                {
                    APIUrl = Configuration.GetSection("Server:VerizonV2APIConfig")["APIUrl"],
                    CertName = Configuration.GetSection("Server:VerizonV2APIConfig")["CertName"],
                    apiKey = isDev ?
                        Configuration[EnvironmentVariables.VERIZON_POQ_API_KEY]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.VERIZON_POQ_API_KEY),
                    authType = Configuration.GetSection("Server:VerizonV2APIConfig")["authType"],
                    Enabled = Convert.ToBoolean(
                        Configuration.GetSection("Server:VerizonV2APIConfig")["Enabled"]
                    ),
                };
                options.ATTV2APIConfig = new ServerConfiguration.ATTV2API
                {
                    APIUrl = Configuration.GetSection("Server:ATTV2APIConfig")["APIUrl"],
                    ClientId = isDev ?
                        Configuration[EnvironmentVariables.ATT_CLIENT_ID]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.ATT_CLIENT_ID),
                    ClientSecret = isDev ?
                        Configuration[EnvironmentVariables.ATT_SECRET_KEY]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.ATT_SECRET_KEY),
                    Source = Configuration.GetSection("Server:ATTV2APIConfig")["Source"],
                    Enabled = Convert.ToBoolean(
                        Configuration.GetSection("Server:ATTV2APIConfig")["Enabled"]
                    ),
                };
                options.SpectrumAPIConfig = new ServerConfiguration.SpectrumAPI
                {
                    APIUrl = Configuration.GetSection("Server:SpectrumAPIConfig")["APIUrl"],
                    TokenUrl = Configuration.GetSection("Server:SpectrumAPIConfig")["TokenUrl"],
                    ClientId = Configuration.GetSection("Server:SpectrumAPIConfig")["ClientId"],
                    ClientPwd = isDev ?
                        Configuration[EnvironmentVariables.SPECTRUM_CLIENT_PASS]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.SPECTRUM_CLIENT_PASS),
                    TokenClientId = isDev ?
                        Configuration[EnvironmentVariables.SPECTRUM_TOKEN_ID]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.SPECTRUM_TOKEN_ID),
                    TokenClientPwd = isDev ?
                        Configuration[EnvironmentVariables.SPECTRUM_TOKEN_PASS]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.SPECTRUM_TOKEN_PASS),
                    Scope = Configuration.GetSection("Server:SpectrumAPIConfig")["Scope"],
                    GrantType = Configuration.GetSection("Server:SpectrumAPIConfig")["GrantType"],
                    TokenValidityInSeconds = Convert.ToInt32(
                        Configuration.GetSection("Server:SpectrumAPIConfig")[
                            "tokenValidityInSeconds"
                        ]
                    ),
                    Enabled = Convert.ToBoolean(
                        Configuration.GetSection("Server:SpectrumAPIConfig")["Enabled"]
                    ),
                };
                options.LumenAPIConfig = new ServerConfiguration.LumenAPI
                {
                    APIUrl = Configuration.GetSection("Server:LumenAPIConfig")["APIUrl"],
                    TokenUrl = Configuration.GetSection("Server:LumenAPIConfig")["TokenUrl"],
                    ClientId = isDev ?
                        Configuration[EnvironmentVariables.LUMEN_CLIENT_ID]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.LUMEN_CLIENT_ID),
                    ClientSecret = isDev ?
                        Configuration[EnvironmentVariables.LUMEN_CLIENT_SECRET]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.LUMEN_CLIENT_SECRET),
                    GrantType = Configuration.GetSection("Server:LumenAPIConfig")["GrantType"],
                    Enabled = Convert.ToBoolean(
                        Configuration.GetSection("Server:LumenAPIConfig")["Enabled"]
                    ),
                };
                options.FrontierAPIConfig = new ServerConfiguration.FrontierAPI
                {
                    APIUrl = Configuration.GetSection("Server:FrontierAPIConfig")["APIUrl"],
                    TokenUrl = Configuration.GetSection("Server:FrontierAPIConfig")["TokenUrl"],
                    CertName = Configuration.GetSection("Server:FrontierAPIConfig")["CertName"],
                    Enabled = Convert.ToBoolean(
                        Configuration.GetSection("Server:FrontierAPIConfig")["Enabled"]
                    ),
                };
                options.WindstreamAPIConfig = new ServerConfiguration.WindstreamAPI
                {
                    APIUrl = Configuration.GetSection("Server:WindstreamAPIConfig")["APIUrl"],
                    ClientUN = isDev ?
                        Configuration[EnvironmentVariables.WINDSTREAM_CLIENT_UN]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.WINDSTREAM_CLIENT_UN),
                    ClientPwd = isDev ?
                        Configuration[EnvironmentVariables.WINDSTREAM_CLIENT_PASS]
                        : Environment.GetEnvironmentVariable(EnvironmentVariables.WINDSTREAM_CLIENT_PASS),
                    Enabled = Convert.ToBoolean(
                        Configuration.GetSection("Server:WindstreamAPIConfig")["Enabled"]
                    ),
                };
            });

            services.AddAllElasticApm();
            services.AddAutoMapper(typeof(AssemblyReference).Assembly);
            #region Add MassTransit-RabbitMQ Configuration
            services.AddMassTransit(config =>
            {
                config
                    .AddConsumer<DIAResumableQuoteConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
                config
                    .AddConsumer<DIAServiceEventConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
                config
                    .AddConsumer<NetworkIntelligenceConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });

                config
                    .AddConsumer<EquipmentServiceEventConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
                config
                    .AddConsumer<OneIntakeEventConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });

                config
                    .AddConsumer<GridConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
                config
                    .AddConsumer<POTSServiceEventConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
                config
                    .AddConsumer<VoipServiceConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
                config
                    .AddConsumer<MobilityEventServiceConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
                config
                    .AddConsumer<EpikEventConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
                config
                    .AddConsumer<VocConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
                config
                    .AddConsumer<EdgebootEventServiceConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
                config
                    .AddConsumer<ConnectBaseMappingConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
                config
                    .AddConsumer<ManagedStarlinkEventServiceConsumer>()
                    .Endpoint(e =>
                    {
                        e.ConcurrentMessageLimit = 8;
                        e.PrefetchCount = 8;
                    });
            #endregion


                #region Configure Mass Transit to use RabbitMq
                config.UsingRabbitMq(
                    (ctx, cfg) =>
                    {
                        cfg.Host(Configuration["EventBusSettings:HostAddress"]);
                        //cfg.UseHealthCheck(ctx);

                        cfg.ReceiveEndpoint(
                            EventBusConstants.DIAResumableQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<DIAResumableQuoteConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceDIAQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<DIAServiceEventConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceDIAHPQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<DIAServiceEventConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceDIAG360Queue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<DIAServiceEventConsumer>(ctx);
                            }
                        );

                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceDIAUpdateQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<DIAServiceEventConsumer>(ctx);
                            }
                        );

                        cfg.ReceiveEndpoint(
                            EventBusConstants.OneIntakeBBQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<OneIntakeEventConsumer>(ctx);
                            }
                        );

                        cfg.ReceiveEndpoint(
                            EventBusConstants.OneIntakeDIAQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<OneIntakeEventConsumer>(ctx);
                            }
                        );

                        cfg.ReceiveEndpoint(
                            EventBusConstants.OneIntakeEpikQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<OneIntakeEventConsumer>(ctx);
                            }
                        );

                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceBBQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<NetworkIntelligenceConsumer>(ctx);
                            }
                        );

                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceBBHPQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<NetworkIntelligenceConsumer>(ctx);
                            }
                        );

                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceBBG360Queue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<NetworkIntelligenceConsumer>(ctx);
                            }
                        );

                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceBBUpdateQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<NetworkIntelligenceConsumer>(ctx);
                            }
                        );

                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceEqupimentQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<EquipmentServiceEventConsumer>(ctx);
                            }
                        );

                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceGridQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<GridConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServicePOTSQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<POTSServiceEventConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceVoipQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<VoipServiceConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceMobilityQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<MobilityEventServiceConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.EpikQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<EpikEventConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ServiceVOCQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<VocConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.EdgeBootQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<EdgebootEventServiceConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ConnectBaseMappingQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<ConnectBaseMappingConsumer>(ctx);
                            }
                        );
                        cfg.ReceiveEndpoint(
                            EventBusConstants.ManagedStarlinkQueue,
                            c =>
                            {
                                c.ConcurrentMessageLimit = 8;
                                c.PrefetchCount = 8;
                                c.ConfigureConsumer<ManagedStarlinkEventServiceConsumer>(ctx);
                            }
                        );
                    }
                );

                #endregion
            });

            // General Configuration
            services.AddScoped<DIAResumableQuoteConsumer>();
            services.AddScoped<DIAServiceEventConsumer>();
            services.AddScoped<DIAService>();
            services.AddScoped<NetworkIntelligenceConsumer>();
            services.AddScoped<GridConsumer>();
            services.AddScoped<DIARepository>();
            services.AddScoped<NetworkIntelligenceService>();
            services.AddScoped<BroadbandRepository>();
            services.AddScoped<CurrencyRespository>();
            services.AddScoped<QuoteRepository>();
            services.AddScoped<PimService>();
            services.AddScoped<Mobility>();
            services.AddScoped<CmsApiClient>();
            services.AddScoped<CmsService>();
            services.AddScoped<CarriersService>();
            services.AddScoped<BBProductRankingService>();

            services.AddScoped<NAPServicePort, NAPServicePortClient>();
            services.AddScoped<EbondedCarrierRepository>();
            services.AddScoped<EbondedCarrierService>();
            services.AddScoped<EbondedCarrierHandlers>();
            services.AddScoped<POTSService>();
            services.AddScoped<POTSRepository>();
            services.AddScoped<VocConsumer>();
            services.AddScoped<EdgebootEventServiceConsumer>();
            services.AddScoped<OneIntakeEventConsumer>();
            services.AddScoped<ConnectBaseMappingConsumer>();

            services.AddScoped<BroadbandRepositoryExtCaching>();
            services.AddScoped<CarrierCachingRepository>();

            services.AddHostedService<ExchangeRateHostedService>();
            services.AddHostedService<CBMappingHostedService>();
            services.AddHostedService<RedisHostedService>();

            services.AddControllers();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc(
                    "v1",
                    new OpenApiInfo { Title = "ServiceAvailabilityAPI", Version = "v1" }
                );
            });

            /*services
                .AddHealthChecks()
                .AddSqlServer(
                    Configuration.GetConnectionString(
                        "ServiceAvailabilitySqlServerConnectionString"
                    )
                );*/

            services.AddCors(option =>
            {
                option.AddDefaultPolicy(builder =>
                {
                    builder
                        .WithOrigins(
                            "http://localhost:4200",
                            "http://localhost:4400",
                            "https://qemgrsit.granitenet.com",
                            "https://qemgruat.granitenet.com",
                            "https://qemgr.granitenet.com"
                        )
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
            });
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            app.UseDeveloperExceptionPage();
            app.UseSwagger();
            app.UseSwaggerUI(c =>
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "ServiceAvailabilityAPI v1")
            );

            app.UseHttpsRedirection();

            app.UseRouting();

            app.UseAuthorization();

            app.UseCors();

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
