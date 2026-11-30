using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Taprakit.Api.Tests;

/// <summary>Runs the API against a throwaway DynamoDB Local container, with header-based test sign-in.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Owner = "owner@example.test";
    public const string BrowserAgent = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 Mobile/15E148 Instagram 350.0";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly IContainer dynamo = new ContainerBuilder("amazon/dynamodb-local:latest")
        .WithPortBinding(8000, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(8000).ForStatusCodeMatching(_ => true)))
        .Build();

    public async ValueTask InitializeAsync() => await dynamo.StartAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await dynamo.DisposeAsync();
    }

    /// <summary>A visitor's browser: no session, a normal mobile user agent, redirects not followed.</summary>
    public HttpClient Visitor()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.UserAgent.ParseAdd(BrowserAgent);
        return client;
    }

    /// <summary>Signed in as <paramref name="email"/>, sending the CSRF header like the React app does.</summary>
    public HttpClient SignedIn(string email = Owner, bool csrfHeader = true)
    {
        var client = Visitor();
        client.DefaultRequestHeaders.Add(TestAuthHandler.Header, email);
        if (csrfHeader)
            client.DefaultRequestHeaders.Add("X-Requested-With", "taprakit");
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("DynamoDb:ServiceUrl", $"http://{dynamo.Hostname}:{dynamo.GetMappedPublicPort(8000)}");
        builder.UseSetting("DynamoDb:TableName", "taprakit-tests");
        builder.UseSetting("DynamoDb:CreateTableOnStartup", "true");
        builder.UseSetting("Auth:AllowedEmails:0", Owner);
        builder.UseSetting("Authentication:Google:ClientId", "test-client");
        builder.UseSetting("Authentication:Google:ClientSecret", "test-secret");

        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultScheme = TestAuthHandler.SchemeName;
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                options.DefaultForbidScheme = TestAuthHandler.SchemeName;
            });
        });
    }
}

/// <summary>Signs the request in as the email in the X-Test-User header. No header: anonymous.</summary>
internal sealed class TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";
    public const string Header = "X-Test-User";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Header, out var email) || string.IsNullOrEmpty(email))
            return Task.FromResult(AuthenticateResult.NoResult());

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Email, email.ToString()), new Claim(ClaimTypes.Name, "Test")], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}

[CollectionDefinition(Name)]
public sealed class ApiGroup : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
