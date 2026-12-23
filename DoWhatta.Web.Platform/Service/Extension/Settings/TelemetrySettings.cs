using Microsoft.Extensions.Configuration;

namespace DoWhatta.Web.Platform.Service.Settings
{
    /// <summary>
    /// Where the app sends errors and traces. Telemetry is on only when an Application Insights connection
    /// string is configured, so local runs and tests send nothing. Keep the string out of committed appsettings:
    /// set APPLICATIONINSIGHTS_CONNECTION_STRING (the name Azure App Service uses) or
    /// ApplicationInsights__ConnectionString on the server.
    /// </summary>
    public static class TelemetrySettings
    {
        public const string SectionKey = "ApplicationInsights:ConnectionString";
        public const string EnvironmentKey = "APPLICATIONINSIGHTS_CONNECTION_STRING";

        /// <summary>The connection string to send telemetry to, or null when telemetry is off.</summary>
        public static string? ConnectionString(IConfiguration configuration)
        {
            foreach (var key in new[] { SectionKey, EnvironmentKey })
            {
                var value = configuration[key];
                if (!string.IsNullOrWhiteSpace(value))
                    return value.Trim();
            }
            return null;
        }
    }
}
