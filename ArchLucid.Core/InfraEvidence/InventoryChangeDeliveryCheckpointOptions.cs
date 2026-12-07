namespace ArchLucid.Core.InfraEvidence;

/// <summary>Durable single-stream observation checkpoint (FND-124). Default off until SQL storage is wired.</summary>
public sealed class InventoryChangeDeliveryCheckpointOptions
{
    public const string SectionName = "ArchLucid:InfraEvidence:InventoryChangeDeliveryCheckpoint";

    public bool Enabled
    {
        get;
        init;
    }
}