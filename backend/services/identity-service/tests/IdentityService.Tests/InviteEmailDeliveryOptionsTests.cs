using IdentityService.Infrastructure.Invites;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Unit test cho cấu hình worker gửi email invite Clinic Admin.
/// </summary>
public sealed class InviteEmailDeliveryOptionsTests
{
    [Fact]
    public void Defaults_KeepWorkerDisabled()
    {
        var options = new InviteEmailDeliveryWorkerOptions();

        Assert.False(options.Enabled);
        Assert.Equal(TimeSpan.FromDays(7), options.PasswordSetupTokenTtl);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<SET_PASSWORD_SETUP_URL>")]
    [InlineData("${PASSWORD_SETUP_URL}")]
    [InlineData("not-a-url")]
    public void ResolvePasswordSetupBaseUrl_RejectsInvalidValues(string baseUrl)
    {
        var options = new InviteEmailDeliveryWorkerOptions
        {
            PasswordSetupBaseUrl = baseUrl
        };

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            (Action)(() => options.ResolvePasswordSetupBaseUrl()));
        Assert.Contains("InviteEmailDeliveryWorker PasswordSetupBaseUrl", error.Message);
    }

    [Fact]
    public void ResolvePasswordSetupBaseUrl_AcceptsAbsoluteHttpUrl()
    {
        var options = new InviteEmailDeliveryWorkerOptions
        {
            PasswordSetupBaseUrl = "https://owner.example.test/password-setup"
        };

        var uri = options.ResolvePasswordSetupBaseUrl();

        Assert.Equal("https://owner.example.test/password-setup", uri.ToString().TrimEnd('/'));
    }
}
