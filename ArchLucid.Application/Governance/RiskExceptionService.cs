using ArchLucid.Application.Governance.RiskExceptions;
using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Governance;

public sealed partial class RiskExceptionService(
    IRiskExceptionRepository repository,
    IFindingReviewTrailRepository findingReviewTrailRepository,
    IFindingInspectReadRepository findingInspectReadRepository,
    IAuditService auditService,
    IArchLucidUnitOfWorkFactory unitOfWorkFactory,
    ILogger<RiskExceptionService> logger,
    IRiskExceptionConditionalApprovalReader? conditionalApprovalReader = null,
    IConditionalRiskAcceptanceRevalidationIndexMaintainer? revalidationIndexMaintainer = null,
    ConditionalRiskAcceptanceRevalidationTenantClockNotifier? revalidationTenantClockNotifier = null)
    : IRiskExceptionService;
