using ClinicSaaS.Contracts.Templates;
using TemplateService.Application.Templates;
using Xunit;

namespace TemplateService.Tests;

/// <summary>
/// Regression tests bổ sung từ Gate 2 Challenge cho <see cref="OwnerTemplateLibraryHandler"/>.
/// </summary>
public sealed class OwnerTemplateLibraryGate2RegressionTests
{
    [Fact]
    public async Task ListTemplatesAsync_CombinedSearchAndSpecialtyFilters_AppliesBothAndPreservesTotals()
    {
        var repo = new StubCountRepository(new Dictionary<string, int>
        {
            ["dental"] = 3,
            ["optic-care-v3"] = 2
        });
        var handler = new OwnerTemplateLibraryHandler(repo);

        var noMatch = await handler.ListTemplatesAsync(
            search: "LASIK",
            specialty: "Răng Hàm Mặt & Thẩm mỹ",
            CancellationToken.None);

        Assert.Empty(noMatch.Items);
        Assert.Equal(6, noMatch.TotalTemplates);
        Assert.Equal(5, noMatch.TotalActiveTenants);

        var matched = await handler.ListTemplatesAsync(
            search: "  lasik ",
            specialty: " Khám mắt & Phẫu thuật khúc xạ ",
            CancellationToken.None);

        var item = Assert.Single(matched.Items);
        Assert.Equal("optic-care-v3", item.TemplateKey);
        Assert.Equal(2, item.ActiveTenantCount);
    }

    [Fact]
    public async Task ListTemplatesAsync_IgnoresWhitespaceUnknownAndNonPositiveCounts()
    {
        var repo = new StubCountRepository(new Dictionary<string, int>
        {
            [""] = 10,
            ["   "] = 5,
            ["unknown-legacy-key"] = 7,
            ["dental-smile-v3"] = -3,
            ["general"] = 2
        });
        var handler = new OwnerTemplateLibraryHandler(repo);

        var response = await handler.ListTemplatesAsync(search: null, specialty: null, CancellationToken.None);

        Assert.Equal(2, response.TotalActiveTenants);
        var general = Assert.Single(response.Items, item => item.TemplateKey == "medicore-general-v3");
        Assert.Equal(2, general.ActiveTenantCount);
        var dental = Assert.Single(response.Items, item => item.TemplateKey == "dental-smile-v3");
        Assert.Equal(0, dental.ActiveTenantCount);
    }

    private sealed class StubCountRepository(IReadOnlyDictionary<string, int> counts) : ITenantTemplateStateRepository
    {
        public Task<TemplateApplyResponse> UpsertActiveTemplateAsync(
            Guid tenantId,
            string templateKey,
            string mode,
            string? appliedBy,
            string? reason,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ActiveTemplateResponse?> GetActiveTemplateAsync(Guid tenantId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<IReadOnlyDictionary<string, int>> GetActiveTemplateCountsByKeyAsync(CancellationToken cancellationToken)
            => Task.FromResult(counts);
    }
}
