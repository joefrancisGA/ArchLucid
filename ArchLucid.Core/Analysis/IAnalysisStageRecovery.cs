namespace ArchLucid.Core.Analysis;

/// <summary>Product-owned checkpoint execution for stages that the product declares replay-safe.</summary>
public interface IAnalysisStageRecovery
{
    bool CanCheckpoint(string stage);

    Task<T> ExecuteAsync<T>(
        string stage,
        Func<CancellationToken, Task<T>> work,
        Func<T, bool>? succeeded,
        CancellationToken upstream);
}
