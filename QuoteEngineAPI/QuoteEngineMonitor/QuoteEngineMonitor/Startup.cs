#region Using
using DomainQE.Models;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Server.IISIntegration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using QuoteEngineMonitor.Model;
using QuoteEngineMonitor.Repository;
using System;
using System.Text;
#endregion

namespace QuoteEngineMonitor
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public void ConfigureServices(IServiceCollection services)
        {
            services.Configure<ConfigOptions>(options =>
            {
                string env = Configuration.GetValue<string>("Server:ENV");
                bool isDev = Shared.StringHelper.CompareString(env, "Dev", Shared.StringHelper.ComparisonType.Equals);

                options.ApplicationName = "QuoteEngineUI";
                options.ApplicationCode = "QEUI";

                options.CornerstoneConnectionString = isDev ?
                    Configuration[EnvironmentVariables.CORNERSTONE_DB]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.CORNERSTONE_DB);

                options.QuotingConnectionString = isDev ?
                    Configuration[EnvironmentVariables.QE_QUOTING_DB]
                    : Environment.GetEnvironmentVariable(EnvironmentVariables.QE_QUOTING_DB);

                options.RedisConnection = new RedisConfig
                {
                    Url = Configuration.GetSection("Server:Redis")["Url"],
                    User = isDev ? Configuration[EnvironmentVariables.REDIS_USER] : Environment.GetEnvironmentVariable(EnvironmentVariables.REDIS_USER),
                    Password = isDev ? Configuration[EnvironmentVariables.REDIS_PASS] : Environment.GetEnvironmentVariable(EnvironmentVariables.REDIS_PASS),
                    Enabled = bool.Parse(Configuration.GetSection("Server:Redis")["Enabled"]),
                };
            });

            services.AddDistributedMemoryCache();

            services.AddCors(option =>
            {
                option.AddDefaultPolicy(builder =>
                {
                    builder
                        .WithOrigins(
                            "http://localhost:4400",
                            "https://qemgrsit.granitenet.com",
                            "https://qemgruat.granitenet.com",
                            "https://qemgr.granitenet.com"
                        )
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                });
                //TODO: Added for Api development, will be commented before going to Prod
                option.AddPolicy(
                    "AllowAll",
                    builder => builder.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()
                );
            });
            services.AddSession(options =>
            {
                options.Cookie.HttpOnly = true;
                options.IdleTimeout = TimeSpan.FromDays(1);
            });

            services.AddAuthentication(IISDefaults.AuthenticationScheme);

            services
                .AddControllers(o =>
                {
                    var policy = new AuthorizationPolicyBuilder()
                        .RequireAuthenticatedUser()
                        .Build();
                    o.Filters.Add(new AuthorizeFilter(policy));
                })
                .AddNewtonsoftJson(options =>
                {
                    options.SerializerSettings.ReferenceLoopHandling = Newtonsoft
                        .Json
                        .ReferenceLoopHandling
                        .Ignore;
                });

            // In production, the Angular files will be served from this directory
            services.AddSpaStaticFiles(configuration =>
            {
                configuration.RootPath = "ClientApp/dist/browser";
            });

            services.AddScoped<EmployeeRepository>();
            services.AddScoped<QuoteRepository>();
            services.AddScoped<BroadbandRepository>();
            services
                .AddHealthChecksUI()
                .AddInMemoryStorage();

            services.AddSwaggerGen();

            // MassTransit-RabbitMQ Configuration
            services.AddMassTransit(config =>
            {
                config.UsingRabbitMq(
                    (ctx, cfg) =>
                    {
                        cfg.Host(Configuration["EventBusSettings:HostAddress"]);
                    }
                );
            });

            services.AddMemoryCache();
        }

        public void Configure(
            IApplicationBuilder app,
            IWebHostEnvironment env,
            ILogger<Startup> logger
        )
        {
            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "QuoteEngineMonitor v1");
                c.RoutePrefix = "OpenAPI";
            });

            app.UseExceptionHandler(exceptionHandlerApp =>
            {
                exceptionHandlerApp.Run(async context =>
                {
                    var sb = new StringBuilder();
                    var exceptionHandlerPathFeature =
                        context.Features.Get<IExceptionHandlerPathFeature>();
                    context.Response.StatusCode = 500; // or another Status accordingly to Exception Type
                    context.Response.ContentType = "application/json";

                    if (exceptionHandlerPathFeature?.Error is not null)
                    {
                        var ex = exceptionHandlerPathFeature?.Error;
                        if (ex != null)
                        {
                            if (ex is NotImplementedException)
                            {
                                context.Response.StatusCode = StatusCodes.Status501NotImplemented;
                            }
                            else
                            {
                                context.Response.StatusCode =
                                    StatusCodes.Status500InternalServerError;
                            }
                            while (ex != null)
                            {
                                if (!string.IsNullOrEmpty(ex.Message))
                                {
                                    if (sb.Length > 0)
                                    {
                                        sb.AppendLine(" ");
                                    }

                                    sb.AppendLine(ex.Message);
                                }
                                ex = ex.InnerException;
                            }
                        }
                        var cmsException = new AppException()
                        {
                            ErrorCode = context.Response.StatusCode,
                            ErrorMessage = sb.ToString().Trim(),
                        };
                        logger.LogError(
                            ex,
                            "QEMonitorException ID: "
                                + cmsException.Id
                                + " ErrorCode: "
                                + cmsException.ErrorCode
                                + " OccurenceDateTime: "
                                + cmsException.OccurenceDateTime
                                + " ErrorMessage: "
                                + cmsException.ErrorMessage
                        );
                        await context.Response.WriteAsync(cmsException.ToString(), Encoding.UTF8);
                    }
                });
            });
            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseSpaStaticFiles();

            app.UseRouting();
            app.UseCors();
            app.UseAuthorization();
            app.UseSession();
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapHealthChecksUI();
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}"
                );

                endpoints.MapControllers();
            });

            app.UseSpa(spa =>
            {
                spa.Options.SourcePath = "ClientApp";
                spa.Options.StartupTimeout = new TimeSpan(0, 5, 0);
            });
        }

        public IConfiguration Configuration { get; }
    }
}
