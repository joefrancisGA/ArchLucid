namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-159: authorized multi-resource ceiling for read-only investigation work (non-interchangeable units).</summary>
public readonly record struct InvestigationResourceBudget(int AzureApiCalls, long WorkerMilliseconds)
{
    public bool IsValid => AzureApiCalls >= 0 && WorkerMilliseconds >= 0;

    public bool CanAfford(InvestigationResourceBudget cost) =>
        AzureApiCalls >= cost.AzureApiCalls && WorkerMilliseconds >= cost.WorkerMilliseconds;

    public InvestigationResourceBudget Minus(InvestigationResourceBudget spent) =>
        new(AzureApiCalls - spent.AzureApiCalls, WorkerMilliseconds - spent.WorkerMilliseconds);
}