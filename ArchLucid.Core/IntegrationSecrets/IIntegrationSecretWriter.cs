namespace ArchLucid.Core.IntegrationSecrets;

/// <summary>Persists integration secrets (e.g. OAuth refresh tokens) into tenant-bound secret storage (TB-600).</summary>
public interface IIntegrationSecretWriter
{
    /// <summary>Attempts to persist a secret. Returns false for a storage failure.</summary>
    /// <exception cref="OperationCanceledException">The caller canceled the operation.</exception>
    Task<bool> TryUpsertSecretAsync(string secretName, string secretValue, CancellationToken cancellationToken);
}
