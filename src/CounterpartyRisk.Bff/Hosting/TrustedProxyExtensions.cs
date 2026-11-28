using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace CounterpartyRisk.Bff.Hosting;

/// <summary>
/// TLS terminated by a reverse proxy (Traefik on Dokploy): the scheme and client address come from
/// <c>X-Forwarded-Proto</c> / <c>X-Forwarded-For</c>, trusted only from the proxies listed in
/// <c>Bff:TrustedProxies</c> (TM-TB1-07). Without that list the headers are ignored, so a client can
/// never forge them. The host is never taken from the headers (AllowedHosts stays the reference).
/// </summary>
internal static class TrustedProxyExtensions
{
    public const string SectionName = "Bff:TrustedProxies";

    public static IServiceCollection AddTrustedProxies(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);
        // Parsed at startup: an invalid entry stops the host instead of failing on the first request.
        var networks = (section.GetSection("Networks").Get<string[]>() ?? []).Select(ParseNetwork).ToList();
        var addresses = (section.GetSection("Addresses").Get<string[]>() ?? []).Select(ParseAddress).ToList();

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // One proxy hop: only the entry added by the trusted proxy is read.
            options.ForwardLimit = 1;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
            networks.ForEach(options.KnownIPNetworks.Add);
            addresses.ForEach(options.KnownProxies.Add);
        });

        return services;
    }

    /// <summary>First middleware of the pipeline, so that scheme-dependent code (OIDC redirect URI, HSTS) sees HTTPS.</summary>
    public static WebApplication UseTrustedProxies(this WebApplication app)
    {
        app.UseForwardedHeaders();
        return app;
    }

    private static System.Net.IPNetwork ParseNetwork(string value) =>
        System.Net.IPNetwork.TryParse(value, out var network)
            ? network
            : throw new InvalidOperationException($"{SectionName}:Networks contains an invalid CIDR network.");

    private static IPAddress ParseAddress(string value) =>
        IPAddress.TryParse(value, out var address)
            ? address
            : throw new InvalidOperationException($"{SectionName}:Addresses contains an invalid IP address.");
}
