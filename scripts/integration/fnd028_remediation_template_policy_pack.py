"""Reference remediation template and policy pack documents (FND-028).

Validates template parameter bindings and assembles read-only pack exchange
documents. Does not apply infrastructure or configuration changes.
"""
from __future__ import annotations

import uuid

_TEMPLATE_PACK_NAMESPACE = uuid.UUID("f5a6b7c8-d9e0-4128-8028-000000280028")


def summarize_template_policy_pack_document(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-028 document."""
    if not isinstance(document, dict):
        raise ValueError("Template pack document is required")

    bindings = document.get("templateBindings") or []
    valid_count = sum(
        1 for row in bindings if isinstance(row, dict) and row.get("validationStatus") == "valid"
    )
    invalid_count = sum(
        1
        for row in bindings
        if isinstance(row, dict) and row.get("validationStatus") in ("missing_required_parameter", "unknown_template")
    )

    return {
        "templateCount": len(document.get("templates") or []),
        "policyPackCount": len(document.get("policyPacks") or []),
        "bindingCount": len(bindings),
        "validBindingCount": valid_count,
        "invalidBindingCount": invalid_count,
    }


def validate_template_binding(binding: dict, templates_by_id: dict[str, dict]) -> dict:
    """Validate one template binding against template parameter definitions."""
    if not isinstance(binding, dict):
        raise ValueError("Template binding is required")

    enriched = dict(binding)
    template = templates_by_id.get(enriched.get("templateId"))

    if template is None:
        enriched["validationStatus"] = "unknown_template"
        return enriched

    required_names = {
        row["parameterName"]
        for row in template.get("parameters") or []
        if isinstance(row, dict) and row.get("required") is True
    }
    provided_names = set((enriched.get("parameterValues") or {}).keys())
    missing = required_names - provided_names

    if missing:
        enriched["validationStatus"] = "missing_required_parameter"
        return enriched

    enriched["validationStatus"] = "valid"
    return enriched


def enrich_template_bindings(document: dict) -> dict:
    """Validate all bindings and refresh summary."""
    if not isinstance(document, dict):
        raise ValueError("Template pack document is required")

    enriched = dict(document)
    templates_by_id = {
        row["templateId"]: row for row in enriched.get("templates") or [] if isinstance(row, dict) and row.get("templateId")
    }
    enriched["templateBindings"] = [
        validate_template_binding(row, templates_by_id) for row in enriched.get("templateBindings") or []
    ]
    enriched["summary"] = summarize_template_policy_pack_document(enriched)

    return enriched


def build_remediation_template_policy_pack_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    templates: list[dict],
    policy_packs: list[dict],
    template_bindings: list[dict] | None = None,
    remediation_plan_document_id: str | None = None,
    template_pack_document_id: str | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-028 remediation template policy pack document."""
    if not templates:
        raise ValueError("At least one template is required")

    if not policy_packs:
        raise ValueError("At least one policy pack is required")

    warnings = warnings or []
    template_bindings = template_bindings or []
    document_id = template_pack_document_id or str(
        uuid.uuid5(_TEMPLATE_PACK_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "templatePackDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "templates": templates,
        "policyPacks": policy_packs,
        "templateBindings": template_bindings,
        "readOnly": True,
        "warnings": warnings,
    }

    if remediation_plan_document_id:
        document["remediationPlanDocumentId"] = remediation_plan_document_id

    return enrich_template_bindings(document)


def build_sample_offline_fixture_template_pack(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T08:00:00Z",
) -> dict:
    """Offline fixture templates aligned with FND-027 sample step IDs."""
    return build_remediation_template_policy_pack_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        templates=[
            {
                "templateId": "tmpl:disable-public-blob-access",
                "title": "Disable anonymous blob access",
                "templateKind": "configuration",
                "linkedPlanStepId": "step:disable-public-blob",
                "parameters": [
                    {
                        "parameterName": "storageAccountResourceId",
                        "parameterKind": "resource_id",
                        "required": True,
                    },
                    {
                        "parameterName": "allowBlobPublicAccess",
                        "parameterKind": "boolean",
                        "required": True,
                        "defaultValue": "false",
                    },
                ],
            },
            {
                "templateId": "tmpl:private-endpoint-storage",
                "title": "Attach private endpoint to storage",
                "templateKind": "infrastructure",
                "linkedPlanStepId": "step:bind-private-endpoint",
                "parameters": [
                    {
                        "parameterName": "subnetResourceId",
                        "parameterKind": "resource_id",
                        "required": True,
                    },
                    {
                        "parameterName": "privateEndpointName",
                        "parameterKind": "string",
                        "required": True,
                    },
                ],
            },
        ],
        policy_packs=[
            {
                "packId": "pack:storage-baseline",
                "title": "Storage baseline hardening",
                "policyRefs": ["policy:storage-encryption-required", "policy:deny-public-blob"],
                "requiredControls": ["control:encrypt-data-at-rest"],
            }
        ],
        template_bindings=[
            {
                "bindingId": "bind:public-access-off",
                "templateId": "tmpl:disable-public-blob-access",
                "packId": "pack:storage-baseline",
                "targetRef": "node:storage:declared",
                "parameterValues": {
                    "storageAccountResourceId": "resource:storage:declared",
                    "allowBlobPublicAccess": "false",
                },
            },
            {
                "bindingId": "bind:private-endpoint-missing-param",
                "templateId": "tmpl:private-endpoint-storage",
                "packId": "pack:storage-baseline",
                "targetRef": "node:storage:declared",
                "parameterValues": {
                    "privateEndpointName": "pe-storage-declared",
                },
            },
        ],
        warnings=["offline_fixture_templates_only"],
    )