using System.Globalization;

using ArchLucid.Retrieval.Pricing;

using FluentAssertions;

using Microsoft.Extensions.Caching.Memory;

namespace ArchLucid.Retrieval.Tests;

[Trait("Category", "Unit")]
public sealed class CachedAzureRetailPriceStructuredLookupTests
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public void TryLookup_second_request_for_same_sku_uses_memory_cache()
    {
        CountingAzureRetailPriceStructuredLookup inner = new();
        MemoryCache memoryCache = new(new MemoryCacheOptions { SizeLimit = 32 });
        StubTenantCostSettingsContext tenantContext = new(TenantId, 1.0m);
        CachedAzureRetailPriceStructuredLookup sut = new(inner, memoryCache, tenantContext, TimeProvider.System);

        bool first = sut.TryLookup("Virtual Machines", "eastus", "Standard_D2s_v5", out AzureRetailPriceRow firstRow);
        bool second = sut.TryLookup("Virtual Machines", "eastus", "Standard_D2s_v5", out AzureRetailPriceRow secondRow);

        first.Should().BeTrue();
        second.Should().BeTrue();
        inner.LookupCalls.Should().Be(1);
        secondRow.Should().BeEquivalentTo(firstRow);
    }

    [Fact]
    public void TryLookup_reuses_and_expires_rows_on_the_injected_clock()
    {
        CountingAzureRetailPriceStructuredLookup inner = new();
        using MemoryCache memoryCache = new(new MemoryCacheOptions { SizeLimit = 32 });
        StubTenantCostSettingsContext tenantContext = new(TenantId, 1.0m);
        AdjustableClock clock = new();
        CachedAzureRetailPriceStructuredLookup sut = new(inner, memoryCache, tenantContext, clock);

        bool Lookup() => sut.TryLookup("Virtual Machines", "eastus", "Standard_D2s_v5", out _);

        Lookup().Should().BeTrue();
        clock.Advance(TimeSpan.FromHours(23));
        Lookup().Should().BeTrue();
        inner.LookupCalls.Should().Be(1);

        clock.Advance(TimeSpan.FromHours(1));
        Lookup().Should().BeTrue();
        inner.LookupCalls.Should().Be(2);
    }

    private sealed class AdjustableClock : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2001, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan interval) => _utcNow = _utcNow.Add(interval);
    }

    [Fact]
    public void BuildCacheKey_includes_tenant_and_ea_multiplier()
    {
        string keyA = CachedAzureRetailPriceStructuredLookup.BuildCacheKey(
            TenantId,
            0.8m,
            "Virtual Machines",
            "eastus",
            "Standard_D2s_v5");
        string keyB = CachedAzureRetailPriceStructuredLookup.BuildCacheKey(
            TenantId,
            1.0m,
            "Virtual Machines",
            "eastus",
            "Standard_D2s_v5");

        keyA.Should().NotBe(keyB);
    }

    [Fact]
    public void BuildCacheKey_uses_the_same_key_across_request_cultures()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            string english = CacheKey(0.9125m);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            CacheKey(0.9125m).Should().Be(english);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void BuildCacheKey_preserves_the_tenant_context_discount_precision()
    {
        CacheKey(0.91251m).Should().NotBe(CacheKey(0.91253m));
        CacheKey(0.912510m).Should().Be(CacheKey(0.91251m));
    }

    private static string CacheKey(decimal multiplier) =>
        CachedAzureRetailPriceStructuredLookup.BuildCacheKey(TenantId, multiplier, "Storage", "eastus", "P10");

    private sealed class CountingAzureRetailPriceStructuredLookup : IAzureRetailPriceStructuredLookup
    {
        private readonly InMemoryAzureRetailPriceStructuredLookup _inner = new();

        public int LookupCalls
        {
            get;
            private set;
        }

        public bool TryLookup(string serviceName, string region, string? sku, out AzureRetailPriceRow row)
        {
            LookupCalls++;

            return _inner.TryLookup(serviceName, region, sku, out row);
        }

        public string FormatForPrompt(AzureRetailPriceRow row) => _inner.FormatForPrompt(row);
    }

    private sealed class StubTenantCostSettingsContext(Guid tenantId, decimal eaDiscountMultiplier)
        : IAzureRetailPriceTenantCostSettingsContext
    {
        public Guid TenantId { get; } = tenantId;

        public decimal EaDiscountMultiplier { get; } = eaDiscountMultiplier;
    }
}
