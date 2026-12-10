namespace ArchLucid.Persistence.Connections;

/// <summary>
///     SQL connections for SecureNow-operator persistence. Delegates to the tenant catalog until physical split is enabled.
/// </summary>
public interface ISecureNowProductLineSqlConnectionFactory : ISqlConnectionFactory;