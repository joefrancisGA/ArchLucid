namespace ArchLucid.Persistence.Data.Repositories;

public sealed class ConditionalApprovalWriterUnavailableException : InvalidOperationException
{
    public ConditionalApprovalWriterUnavailableException(string message)
        : base(message)
    {
    }
}