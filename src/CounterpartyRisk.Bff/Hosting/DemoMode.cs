namespace CounterpartyRisk.Bff.Hosting;

/// <summary>
/// Public portfolio demo (<c>Bff:DemoMode</c>): the dashboard is served anonymously from synthetic data.
/// Safe only because nothing real is reachable: the identity provider, the session store and the Api
/// proxy are not registered, so the mock endpoints are the only data. The mode is refused at startup
/// unless <c>Bff:UseMockData</c> is also true. The X-CSRF rule and the no-store cache policy still apply.
/// </summary>
internal static partial class DemoMode
{
    public const string SettingName = "Bff:DemoMode";

    public static bool IsEnabled(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (!configuration.GetValue<bool>(SettingName))
        {
            return false;
        }

        if (!configuration.GetValue<bool>("Bff:UseMockData"))
        {
            throw new InvalidOperationException(
                "Bff:DemoMode serves the dashboard anonymously: it requires Bff:UseMockData=true and is never used with real data.");
        }

        return true;
    }

    /// <summary>Authorization without fallback policy: the mock endpoints and the SPA are anonymous.</summary>
    public static IServiceCollection AddDemoMode(this IServiceCollection services)
    {
        services.AddAuthorization();
        return services;
    }

    public static WebApplication LogDemoMode(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DemoMode));
        LogEnabled(logger);
        return app;
    }

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Demo mode: anonymous access to synthetic data, no identity provider, no Api proxy.")]
    private static partial void LogEnabled(ILogger logger);
}
