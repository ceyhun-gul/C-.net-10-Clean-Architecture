using Serilog;
using Elastic.Serilog.Sinks;
using Elastic.Ingest.Elasticsearch;

namespace CommerceAPI.Api.Extensions;

public static class LoggingExtensions
{
    public static WebApplicationBuilder AddCustomLogging(
        this WebApplicationBuilder builder)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information().WriteTo.Console()
            .WriteTo.File(
                "Logs/log-.txt",
                rollingInterval: RollingInterval.Day
            )
            .WriteTo.Elasticsearch(
                new[] { new Uri("http://localhost:9200") },
                options => { options.BootstrapMethod = BootstrapMethod.Failure; }
            )
            .CreateLogger();

        builder.Host.UseSerilog();

        return builder;
    }
}