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
        Assert.True(options.HasValidPasswordSetupBaseUrl());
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

    [Theory]
    [InlineData("")]
    [InlineData("<SET_PASSWORD_SETUP_URL>")]
    [InlineData("${PASSWORD_SETUP_URL}")]
    [InlineData("ftp://owner.example.test/password-setup")]
    public void HasValidPasswordSetupBaseUrl_EnabledWorkerRejectsUnsafeValues(string baseUrl)
    {
        var options = new InviteEmailDeliveryWorkerOptions
        {
            Enabled = true,
            PasswordSetupBaseUrl = baseUrl
        };

        Assert.False(options.HasValidPasswordSetupBaseUrl());
    }

    [Fact]
    public void HasValidPasswordSetupBaseUrl_DisabledWorkerDoesNotRequireSetupUrl()
    {
        var options = new InviteEmailDeliveryWorkerOptions
        {
            Enabled = false,
            PasswordSetupBaseUrl = string.Empty
        };

        Assert.True(options.HasValidPasswordSetupBaseUrl());
    }

    [Fact]
    public void EnabledWorker_WithSetupUrlAndSmtpConfig_PassesRuntimeConfigGate()
    {
        var options = new InviteEmailDeliveryWorkerOptions
        {
            Enabled = true,
            PasswordSetupBaseUrl = "https://owner.example.test/password-setup",
            SmtpHost = "smtp.example.test",
            SmtpPort = 587,
            SmtpFromEmail = "no-reply@example.test"
        };

        Assert.True(options.HasValidPasswordSetupBaseUrl());
        Assert.True(options.HasValidSmtpConfiguration());
    }
}
