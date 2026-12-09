using ArchLucid.Retrieval.FineTuning.Models;

namespace ArchLucid.Retrieval.FineTuning.Orchestration;

/// <summary>Submits fine-tuning jobs from exported training records. Each adapter owns its wire format.</summary>
public interface IFineTuningJobOrchestrator
{
    bool IsConfigured
    {
        get;
    }

    Task<FineTunedModelRegistryEntry> SubmitJobAsync(
        Guid tenantId,
        IReadOnlyList<FineTuningTrainingRecord> trainingRecords,
        string baseModel,
        CancellationToken cancellationToken);
}
