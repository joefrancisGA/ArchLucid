using ArchLucid.Retrieval.FineTuning.Models;

namespace ArchLucid.Retrieval.FineTuning.Orchestration;

/// <summary>Azure-named fine-tuning orchestrator; extends the vendor-neutral submission seam.</summary>
public interface IFineTuningJobOrchestrator : IFineTuningJobSubmissionClient
{
}
