using System.Collections.Concurrent;

using ArchLucid.Core.Resilience;
using ArchLucid.Host.Core.Services;

using Microsoft.Extensions.Options;

namespace ArchLucid.Host.Composition.AzureOpenAI;

/// <summary>Host-lifetime completion circuits, one per configured tenant connection.</summary>
internal sealed class TenantAzureOpenAiCircuitRegistry(
    IOptionsMonitor<CircuitBreakerOptions> options,
    TimeProvider clock,
    CircuitBreakerAuditBridge? auditBridge = null)
{
    internal const string GateName = "OpenAiCompletionCustomer";

    private readonly ConcurrentDictionary<Guid, CircuitBreakerGate> _gates = new();
    private readonly Action<CircuitBreakerAuditEntry>? _onAudit = auditBridge?.CreateCallback();

    internal CircuitBreakerGate Get(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("A tenant is required to resolve a customer completion circuit.", nameof(tenantId));

        // Keep a low-cardinality telemetry label. Do not register per-tenant gates in the fixed platform health registry.
        return _gates.GetOrAdd(tenantId, _ => new CircuitBreakerGate(GateName, options, clock, _onAudit));
    }

    internal CircuitBreakerGate? TryGet(Guid tenantId) =>
        _gates.TryGetValue(tenantId, out CircuitBreakerGate? gate) ? gate : null;
}
