using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Value;

public interface IValueReportJobQueue
{
    Guid Enqueue(ValueReportJobRequest request);

    ValueReportJobPollResult TryPoll(Guid jobId, ProjectScopeKey scope);
}
