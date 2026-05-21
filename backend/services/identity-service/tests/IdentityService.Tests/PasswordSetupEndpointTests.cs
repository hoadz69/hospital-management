using System.Net;
using System.Net.Http.Json;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Api.Endpoints;
using IdentityService.Application;
using IdentityService.Application.PasswordSetup;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// HTTP boundary tests cho luồng Clinic Admin đặt mật khẩu lần đầu.
/// </summary>
public sealed class PasswordSetupEndpointTests
{
    [Fact]
    public async Task CompletePasswordSetup_ValidRequest_ReturnsOkActiveUser()
    {
        await using var fixture = await CreateFixtureAsync();
        var tokenId = Guid.NewGuid();

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/identity/password-setup/complete",
            new CompletePasswordSetupRequest(tokenId, "raw-token-from-email", "StrongPassword!2026"));
        var body = await response.Content.ReadFromJsonAsync<CompletePasswordSetupResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("active", body.Status);
        Assert.Equal("read-model", body.Source);
    }

    [Fact]
    public async Task CompletePasswordSetup_InvalidPassword_ReturnsValidationProblem()
    {
        await using var fixture = await CreateFixtureAsync();

        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/identity/password-setup/complete",
            new CompletePasswordSetupRequest(Guid.NewGuid(), "raw-token-from-email", "short"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<PasswordSetupFixture> CreateFixtureAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddIdentityServiceApplication();
        builder.Services.AddSingleton<IPasswordSetupRepository, StubPasswordSetupRepository>();
        var app = builder.Build();

        app.UseRouting();
        app.MapClinicAdminInviteEndpoints();

        await app.StartAsync();

        return new PasswordSetupFixture(app, app.GetTestClient());
    }

    private sealed record PasswordSetupFixture(WebApplication App, HttpClient Client) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.DisposeAsync();
        }
    }

    private sealed class StubPasswordSetupRepository : IPasswordSetupRepository
    {
        public Task<CompletePasswordSetupResponse?> CompleteAsync(
            PasswordSetupCompleteModel model,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<CompletePasswordSetupResponse?>(new CompletePasswordSetupResponse(
                Guid.Parse("11111111-1111-4111-8111-111111111111"),
                Guid.Parse("22222222-2222-4222-8222-222222222222"),
                "active",
                "read-model"));
        }
    }
}
