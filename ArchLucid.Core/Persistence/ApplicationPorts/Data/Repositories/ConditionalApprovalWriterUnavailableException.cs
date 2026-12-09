namespace ArchLucid.Core.Persistence.ApplicationPorts.Data.Repositories;

public sealed class ConditionalApprovalWriterUnavailableException : InvalidOperationException
{
    public ConditionalApprovalWriterUnavailableException(string message)
        : base(message)
    {
    }
}