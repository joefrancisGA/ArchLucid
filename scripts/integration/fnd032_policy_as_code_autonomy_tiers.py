"""Reference policy-as-code autonomy tier documents (FND-032).

Resolves observe → deploy tier grants with deny-by-default semantics against
FND-030 controller authority bounds and FND-031 console coverage. Does not
execute policy in production or mutate tenant configuration.
"""
from __future__ import annotations

import importlib.util
import uuid
from pathlib import Path

_POLICY_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000320032")
_ROOT = Path(__file__).resolve().parents[2]
_CONSOLE_MODULE = _ROOT / "scripts" / "integration" / "fnd031_human_in_the_loop_approval_console.py"

_TIER_RANK = {
    "observe": 1,
    "recommend": 2,
    "stage": 3,
    "approve": 4,
    "deploy": 5,
}


def _load_console_module():
    spec = importlib.util.spec_from_file_location("fnd031_human_in_the_loop_approval_console", _CONSOLE_MODULE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def standard_tier_definitions() -> list[dict]:
    """Canonical FND-032 tier ladder (v1.0.0)."""
    return [
        {
            "tier": "observe",
            "title": "Observe",
            "precedenceRank": 1,
            "description": "Read-only visibility into remediation posture and proposals.",
        },
        {
            "tier": "recommend",
            "title": "Recommend",
            "precedenceRank": 2,
            "description": "Emit recommendations without staging or execution authority.",
        },
        {
            "tier": "stage",
            "title": "Stage",
            "precedenceRank": 3,
            "description": "Prepare sandboxed remediation intents subject to executor gates.",
        },
        {
            "tier": "approve",
            "title": "Approve",
            "precedenceRank": 4,
            "description": "Record human approval evidence for gated intents.",
        },
        {
            "tier": "deploy",
            "title": "Deploy",
            "precedenceRank": 5,
            "description": "Authorize production deploy actions outside simulation envelopes.",
        },
    ]


def standard_capability_catalog() -> list[dict]:
    """Default remediation capability catalog for reference fixtures."""
    return [
        {
            "capabilityId": "remediation.observe",
            "title": "Observe remediation posture",
            "minimumTier": "observe",
        },
        {
            "capabilityId": "remediation.recommend",
            "title": "Recommend remediation actions",
            "minimumTier": "recommend",
        },
        {
            "capabilityId": "remediation.stage",
            "title": "Stage sandbox remediation intents",
            "minimumTier": "stage",
        },
        {
            "capabilityId": "remediation.approve",
            "title": "Approve gated remediation intents",
            "minimumTier": "approve",
        },
        {
            "capabilityId": "remediation.deploy",
            "title": "Deploy remediation to production",
            "minimumTier": "deploy",
        },
    ]


def summarize_policy_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-032 document."""
    if not isinstance(document, dict):
        raise ValueError("Policy document is required")

    grants = document.get("effectiveGrants") or []

    return {
        "tierDefinitionCount": len(document.get("tierDefinitions") or []),
        "capabilityCount": len(document.get("capabilityCatalog") or []),
        "policyRuleCount": len(document.get("policyRules") or []),
        "grantedCapabilityCount": sum(
            1 for row in grants if isinstance(row, dict) and row.get("grantStatus") == "granted"
        ),
        "deniedCapabilityCount": sum(
            1
            for row in grants
            if isinstance(row, dict) and str(row.get("grantStatus", "")).startswith("denied_")
        ),
    }


def _tier_satisfies(assigned_tier: str, required_tier: str) -> bool:
    return _TIER_RANK.get(assigned_tier, 0) >= _TIER_RANK.get(required_tier, 0)


def resolve_effective_grant(
    capability: dict,
    *,
    assigned_tier: str,
    policy_rules: list[dict],
) -> dict:
    """Resolve one capability grant under deny-by-default policy rules."""
    if not isinstance(capability, dict):
        raise ValueError("Capability definition is required")

    capability_id = capability.get("capabilityId")
    matching_rules = [
        row for row in policy_rules if isinstance(row, dict) and row.get("capabilityId") == capability_id
    ]

    if not matching_rules:
        return {
            "capabilityId": capability_id,
            "grantStatus": "denied_implicit_default",
            "resolvedTier": assigned_tier,
            "matchedRuleId": "implicit:deny_by_default",
            "reasons": ["no_explicit_allow_rule"],
        }

    explicit_deny = [row for row in matching_rules if row.get("effect") == "deny"]

    if explicit_deny:
        rule = explicit_deny[0]
        return {
            "capabilityId": capability_id,
            "grantStatus": "denied_explicit",
            "resolvedTier": assigned_tier,
            "matchedRuleId": rule.get("ruleId", "explicit:deny"),
            "reasons": ["explicit_deny_rule"],
        }

    allow_rules = [row for row in matching_rules if row.get("effect") == "allow"]

    if not allow_rules:
        return {
            "capabilityId": capability_id,
            "grantStatus": "denied_implicit_default",
            "resolvedTier": assigned_tier,
            "matchedRuleId": "implicit:deny_by_default",
            "reasons": ["no_allow_rule"],
        }

    rule = allow_rules[0]
    required_tier = rule.get("requiredTier") or capability.get("minimumTier") or "deploy"

    if not _tier_satisfies(assigned_tier, required_tier):
        return {
            "capabilityId": capability_id,
            "grantStatus": "denied_insufficient_tier",
            "resolvedTier": assigned_tier,
            "matchedRuleId": rule.get("ruleId", "allow:insufficient"),
            "reasons": ["assigned_tier_below_required:%s" % required_tier],
        }

    return {
        "capabilityId": capability_id,
        "grantStatus": "granted",
        "resolvedTier": assigned_tier,
        "matchedRuleId": rule.get("ruleId", "allow"),
        "reasons": [],
    }


def enrich_effective_grants(document: dict) -> dict:
    """Evaluate effective grants for every catalog capability."""
    if not isinstance(document, dict):
        raise ValueError("Policy document is required")

    enriched = dict(document)
    assigned_tier = enriched.get("assignedAutonomyTier") or "observe"
    capabilities = enriched.get("capabilityCatalog") or []
    rules = enriched.get("policyRules") or []
    enriched["effectiveGrants"] = [
        resolve_effective_grant(row, assigned_tier=assigned_tier, policy_rules=rules) for row in capabilities
    ]
    enriched["summary"] = summarize_policy_document(enriched)
    enriched["denyByDefault"] = True

    return enriched


def map_controller_autonomy_tier(controller_document: dict | None) -> str:
    """Map FND-030 authority bounds to FND-032 assigned tier."""
    if controller_document is None:
        return "observe"

    bounds = controller_document.get("authorityBounds") or {}
    tier = bounds.get("autonomyTier")

    if tier == "stage_only":
        return "stage"

    if tier in _TIER_RANK:
        return tier

    return "observe"


def build_policy_as_code_autonomy_tiers_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    assigned_autonomy_tier: str,
    tier_definitions: list[dict] | None = None,
    capability_catalog: list[dict] | None = None,
    policy_rules: list[dict],
    console_document_id: str | None = None,
    controller_document_id: str | None = None,
    policy_document_id: str | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-032 policy-as-code autonomy tiers document."""
    if not policy_rules:
        raise ValueError("At least one policy rule is required")

    warnings = warnings or []
    tier_definitions = tier_definitions or standard_tier_definitions()
    capability_catalog = capability_catalog or standard_capability_catalog()
    document_id = policy_document_id or str(
        uuid.uuid5(_POLICY_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "policyDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "assignedAutonomyTier": assigned_autonomy_tier,
        "tierDefinitions": tier_definitions,
        "capabilityCatalog": capability_catalog,
        "policyRules": policy_rules,
        "denyByDefault": True,
        "warnings": warnings,
    }

    if console_document_id:
        document["consoleDocumentId"] = console_document_id

    if controller_document_id:
        document["controllerDocumentId"] = controller_document_id

    return enrich_effective_grants(document)


def build_sample_offline_fixture_autonomy_policy(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T12:00:00Z",
) -> dict:
    """Offline fixture policy aligned with FND-031/030 samples."""
    console_mod = _load_console_module()
    console_document = console_mod.build_sample_offline_fixture_approval_console(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    controller_mod_path = _ROOT / "scripts" / "integration" / "fnd030_autonomous_controller_state_machine.py"
    controller_spec = importlib.util.spec_from_file_location(
        "fnd030_autonomous_controller_state_machine", controller_mod_path
    )
    controller_module = importlib.util.module_from_spec(controller_spec)
    controller_spec.loader.exec_module(controller_module)
    controller_document = controller_module.build_sample_offline_fixture_controller(
        declared_topology_graph,
        evaluated_at=evaluated_at,
    )
    assigned_tier = map_controller_autonomy_tier(controller_document)
    warnings = ["offline_fixture_autonomy_policy_only"]

    if console_document.get("summary", {}).get("completeImpactSummaryCount", 0) < 1:
        warnings.append("console_missing_complete_impact_summary")

    return build_policy_as_code_autonomy_tiers_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        assigned_autonomy_tier=assigned_tier,
        console_document_id=console_document["consoleDocumentId"],
        controller_document_id=controller_document["controllerDocumentId"],
        policy_rules=[
            {
                "ruleId": "rule:observe-allow",
                "capabilityId": "remediation.observe",
                "effect": "allow",
                "requiredTier": "observe",
            },
            {
                "ruleId": "rule:recommend-allow",
                "capabilityId": "remediation.recommend",
                "effect": "allow",
                "requiredTier": "recommend",
            },
            {
                "ruleId": "rule:stage-allow",
                "capabilityId": "remediation.stage",
                "effect": "allow",
                "requiredTier": "stage",
            },
            {
                "ruleId": "rule:approve-allow",
                "capabilityId": "remediation.approve",
                "effect": "allow",
                "requiredTier": "approve",
                "justification": "Requires complete FND-031 impact coverage",
            },
            {
                "ruleId": "rule:deploy-deny",
                "capabilityId": "remediation.deploy",
                "effect": "deny",
                "requiredTier": "deploy",
                "justification": "Production deploy denied in v1 simulation envelopes",
            },
        ],
        warnings=warnings,
    )