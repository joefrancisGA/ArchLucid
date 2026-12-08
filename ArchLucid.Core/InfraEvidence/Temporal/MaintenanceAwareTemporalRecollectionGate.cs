namespace ArchLucid.Core.InfraEvidence.Temporal;

using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceWindowInstantClassification;

/// <summary>
/// Defers bounded temporal recollection during an authorized maintenance window without claiming coherence improved.
/// </summary>
public static class MaintenanceAwareTemporalRecollectionGate
{
    public const string DeferralDisposition = "recollection-deferred-active-maintenance-window";

    public static bool ShouldDeferRecollection(Placement maintenancePlacement) =>
        maintenancePlacement == Placement.InsideSingleWindow;
}