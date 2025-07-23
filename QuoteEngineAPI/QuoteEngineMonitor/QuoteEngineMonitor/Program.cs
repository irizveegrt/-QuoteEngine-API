using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
#region Using
using System;
using Microsoft.Extensions.Logging;
using NLog.Web;
using NLog;
#endregion;

namespace QuoteEngineMonitor
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var nlogSetup = LogManager.Setup().LoadConfigurationFromFile("nlog.config");
            var logger = nlogSetup.GetCurrentClassLogger();
            try
            {
                logger.Debug("NLog: init main...");
                CreateHostBuilder(args).Build().Run();
            }
            catch (Exception e)
            {
                logger.Error(e, "Stopped program because of exception: NLog initiation failed...");
                throw;
            }
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                })
                .UseNLog();
    }
}
