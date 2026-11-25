using Serilog;
using Serilog.Extensions.Logging;

namespace Mpft.ClinicSpace.Web.Configuration;

internal static class FileLogging
{
    internal static void AddClinicFileLogging(this ILoggingBuilder logging)
    {
        logging.Services.AddSingleton<ILoggerProvider>(services =>
        {
            var config = services.GetRequiredService<IConfiguration>();
            var environment = services.GetRequiredService<IWebHostEnvironment>();
            var configuredPath = config["Logging:FilePath"];
            if (string.IsNullOrWhiteSpace(configuredPath))
                throw new InvalidOperationException("Configure Logging:FilePath.");

            var path = Path.GetFullPath(configuredPath, environment.ContentRootPath);
            var logger = new LoggerConfiguration()
                .MinimumLevel.Verbose()
                .WriteTo.File(path,
                    rollingInterval: RollingInterval.Day,
                    fileSizeLimitBytes: 10 * 1024 * 1024,
                    rollOnFileSizeLimit: true,
                    retainedFileCountLimit: 14,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} "
                        + "{Message:lj}{NewLine}{Exception}")
                .CreateLogger();

            return new SerilogLoggerProvider(logger, dispose: true);
        });
    }
}
