using ArchLucid.Retrieval.FineTuning.Models;

namespace ArchLucid.Retrieval.FineTuning.Orchestration;

/// <summary>Vendor-neutral fine-tuning job submission seam; production registers an Azure OpenAI adapter from host composition.</summary>
public interface IFineTuningJobSubmissionClient
{
    bool IsConfigured
    {
        get;
    }

    Task<FineTunedModelRegistryEntry> SubmitJobAsync(
        Guid tenantId,
        string trainingJsonl,
        string baseModelDeploymentName,
        CancellationToken cancellationToken);
}