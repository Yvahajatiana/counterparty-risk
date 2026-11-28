using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CounterpartyRisk.Bff.IntegrationTests;

/// <summary>
/// Public portfolio demo (<c>Bff:DemoMode</c>): anonymous synthetic data, no identity provider, no Api
/// proxy, and the X-CSRF rule kept.
/// </summary>
public sealed class DemoModeTests : IClassFixture<DemoModeTests.DemoFactory>
{
    private readonly DemoFactory _factory;

    public DemoModeTests(DemoFactory factory) => _factory = factory;

    [Fact]
    public async Task Synthetic_dashboard_is_served_anonymously()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/dashboard/summary");
        request.Headers.Add("X-CSRF", "1");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl?.NoStore.ShouldBeTrue();
    }

    [Fact]
    public async Task Csrf_header_is_still_required()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var response = await client.GetAsync(new Uri("/api/dashboard/summary", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("/bff/login")]
    [InlineData("/api/v1/widgets/w1")]
    public async Task No_login_and_no_route_to_the_api(string path)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-CSRF", "1");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public void Demo_mode_without_synthetic_data_is_refused_at_startup()
    {
        using var factory = new DemoFactory(useMockData: false);

        Should.Throw<InvalidOperationException>(() => factory.CreateClient());
    }

    public sealed class DemoFactory : WebApplicationFactory<Program>
    {
        private readonly bool _useMockData;

        public DemoFactory()
            : this(useMockData: true)
        {
        }

        internal DemoFactory(bool useMockData) => _useMockData = useMockData;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            // Production, without any Authentication:* setting: nothing of the OIDC stack may be required.
            builder.UseEnvironment("Production");
            builder.UseSetting("Bff:DemoMode", "true");
            builder.UseSetting("Bff:UseMockData", _useMockData ? "true" : "false");
            builder.UseSetting("AllowedHosts", "localhost");
        }
    }
}
