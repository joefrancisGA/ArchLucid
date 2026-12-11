using System.Globalization;
using System.Text.Json;

using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.InfraEvidence;

using FluentAssertions;

namespace ArchLucid.Contracts.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class TenantBrandingAdminContractsDeserializationTests
{
    private const string SampleUpdatedUtcText = "2026-07-19T15:04:05Z";

    private static readonly DateTime SampleUpdatedUtc = DateTime.Parse(
        SampleUpdatedUtcText,
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);

    private const string PopulatedAdminStateJson = """
        {
          "draft": {
            "companyDisplayName": "Northwind",
            "coBrandingEnabled": true,
            "updatedUtc": "2026-07-19T15:04:05Z"
          },
          "active": {
            "isActive": true,
            "version": 4,
            "updatedUtc": "2026-07-19T15:04:05Z"
          },
          "productDefaults": {
            "primary": "#112233"
          },
          "validationIssues": [
            { "code": "logo-missing", "severity": "warning", "message": "Primary logo is unset" }
          ],
          "canActivate": true
        }
        """;

    private const string PopulatedActivateJson = """
        {
          "succeeded": false,
          "state": {
            "canActivate": true,
            "validationIssues": [
              { "code": "logo-missing", "severity": "warning", "message": "Primary logo is unset" }
            ]
          },
          "validationIssues": [
            { "code": "logo-missing", "severity": "warning", "message": "Primary logo is unset" }
          ]
        }
        """;

    [Fact]
    public void Deserialize_null_validation_issues_on_admin_state_yields_empty_list_not_null()
    {
        const string json = """
            {
              "validationIssues": null
            }
            """;

        TenantBrandingAdminStateResponse? state =
            JsonSerializer.Deserialize<TenantBrandingAdminStateResponse>(json, ContractJson.Default);

        state.Should().NotBeNull();
        state!.ValidationIssues.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_validation_issues_on_activate_response_yields_empty_list_not_null()
    {
        const string json = """
            {
              "validationIssues": null
            }
            """;

        TenantBrandingActivateResponse? response =
            JsonSerializer.Deserialize<TenantBrandingActivateResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.ValidationIssues.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_null_admin_state_nested_objects_yields_non_null_defaults()
    {
        const string json = """
            {
              "draft": null,
              "active": null,
              "productDefaults": null
            }
            """;

        TenantBrandingAdminStateResponse? state =
            JsonSerializer.Deserialize<TenantBrandingAdminStateResponse>(json, ContractJson.Default);

        state.Should().NotBeNull();
        state!.Draft.Should().NotBeNull();
        state.Active.Should().NotBeNull();
        state.ProductDefaults.Should().NotBeNull();
    }

    [Fact]
    public void Deserialize_omitted_admin_state_keeps_empty_defaults()
    {
        const string json = "{}";

        TenantBrandingAdminStateResponse? state =
            JsonSerializer.Deserialize<TenantBrandingAdminStateResponse>(json, ContractJson.Default);

        state.Should().NotBeNull();
        // Omitted properties never call init setters, so the field initializers stay in place.
        state!.Draft.Should().NotBeNull();
        state.Draft.BrandingProfileId.Should().BeNull();
        state.Draft.CompanyDisplayName.Should().BeNull();
        state.Draft.CoBrandingEnabled.Should().BeFalse();
        state.Draft.UpdatedUtc.Should().BeNull();
        state.Active.Should().NotBeNull();
        state.Active.IsActive.Should().BeFalse();
        state.Active.Version.Should().BeNull();
        state.Active.UpdatedUtc.Should().BeNull();
        state.ProductDefaults.Should().NotBeNull();
        state.ProductDefaults.Primary.Should().BeNull();
        state.ValidationIssues.Should().NotBeNull().And.BeEmpty();
        state.CanActivate.Should().BeFalse();
    }

    [Fact]
    public void Deserialize_omitted_activate_response_keeps_empty_defaults()
    {
        const string json = "{}";

        TenantBrandingActivateResponse? response =
            JsonSerializer.Deserialize<TenantBrandingActivateResponse>(json, ContractJson.Default);

        response.Should().NotBeNull();
        response!.Succeeded.Should().BeFalse();
        response.State.Should().BeNull();
        response.ValidationIssues.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public void Deserialize_round_trips_populated_admin_state_and_activate_response()
    {
        TenantBrandingAdminStateResponse? state =
            JsonSerializer.Deserialize<TenantBrandingAdminStateResponse>(PopulatedAdminStateJson, ContractJson.Default);
        TenantBrandingActivateResponse? activate =
            JsonSerializer.Deserialize<TenantBrandingActivateResponse>(PopulatedActivateJson, ContractJson.Default);

        state.Should().NotBeNull();
        activate.Should().NotBeNull();

        string stateRoundTrip = JsonSerializer.Serialize(state, ContractJson.Default);
        string activateRoundTrip = JsonSerializer.Serialize(activate, ContractJson.Default);
        TenantBrandingAdminStateResponse? restoredState =
            JsonSerializer.Deserialize<TenantBrandingAdminStateResponse>(stateRoundTrip, ContractJson.Default);
        TenantBrandingActivateResponse? restoredActivate =
            JsonSerializer.Deserialize<TenantBrandingActivateResponse>(activateRoundTrip, ContractJson.Default);

        restoredState.Should().NotBeNull();
        restoredActivate.Should().NotBeNull();
        AssertPopulatedAdminState(restoredState!);
        AssertPopulatedActivate(restoredActivate!);
    }

    private static void AssertPopulatedAdminState(TenantBrandingAdminStateResponse state)
    {
        state.Draft.CompanyDisplayName.Should().Be("Northwind");
        state.Draft.CoBrandingEnabled.Should().BeTrue();
        state.Draft.UpdatedUtc.Should().Be(SampleUpdatedUtc);
        state.Active.IsActive.Should().BeTrue();
        state.Active.Version.Should().Be(4);
        state.Active.UpdatedUtc.Should().Be(SampleUpdatedUtc);
        state.ProductDefaults.Primary.Should().Be("#112233");
        state.ProductDefaults.Secondary.Should().BeNull();
        state.CanActivate.Should().BeTrue();
        state.ValidationIssues.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Code = "logo-missing",
            Severity = "warning",
            Message = "Primary logo is unset",
        });
    }

    private static void AssertPopulatedActivate(TenantBrandingActivateResponse response)
    {
        response.Succeeded.Should().BeFalse();
        response.State.Should().NotBeNull();
        response.State!.CanActivate.Should().BeTrue();
        response.State.ValidationIssues.Should().ContainSingle().Which.Code.Should().Be("logo-missing");
        response.ValidationIssues.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Code = "logo-missing",
            Severity = "warning",
            Message = "Primary logo is unset",
        });
    }
}
