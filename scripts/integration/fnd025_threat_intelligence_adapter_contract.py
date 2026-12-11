"""Reference threat intelligence adapter contract documents (FND-025).

Validates indicator wire formats, evaluates staleness against adapter policy, and
assembles read-only exchange documents. Does not call live threat feeds or enforce licensing in production.
"""
from __future__ import annotations

import ipaddress
import re
import uuid
from datetime import datetime, timezone

_SHA256_HEX = re.compile(r"^[a-fA-F0-9]{64}$")
_CONTRACT_NAMESPACE = uuid.UUID("c1d2e3f4-a5b6-4789-8025-000000250025")


def summarize_threat_intelligence_adapter_contract(document: dict) -> dict:
    """Recompute summary counters for an in-memory FND-025 document."""
    if not isinstance(document, dict):
        raise ValueError("Adapter contract document is required")

    adapters = document.get("feedAdapters") or []
    indicators = document.get("indicators") or []

    valid_count = sum(
        1
        for row in indicators
        if isinstance(row, dict) and row.get("validationStatus") == "valid"
    )
    rejected_count = sum(
        1
        for row in indicators
        if isinstance(row, dict) and row.get("validationStatus") in ("invalid_format", "rejected_license", "rejected_stale")
    )
    stale_count = sum(
        1
        for row in indicators
        if isinstance(row, dict) and row.get("stalenessStatus") in ("stale", "expired")
    )

    return {
        "feedAdapterCount": len(adapters),
        "enabledFeedAdapterCount": sum(
            1 for adapter in adapters if isinstance(adapter, dict) and adapter.get("enabled", True) is True
        ),
        "indicatorCount": len(indicators),
        "validIndicatorCount": valid_count,
        "rejectedIndicatorCount": rejected_count,
        "staleIndicatorCount": stale_count,
    }


def validate_indicator_value(indicator_kind: str, value: str) -> bool:
    """Return True when the indicator value matches the declared kind (reference checks only)."""
    if not value:
        return False

    if indicator_kind == "ipv4":
        try:
            parsed = ipaddress.ip_address(value)
        except ValueError:
            return False

        return parsed.version == 4

    if indicator_kind == "ipv6":
        try:
            parsed = ipaddress.ip_address(value)
        except ValueError:
            return False

        return parsed.version == 6

    if indicator_kind == "domain":
        return bool(re.match(r"^[a-zA-Z0-9]([a-zA-Z0-9.-]*[a-zA-Z0-9])?$", value)) and "." in value

    if indicator_kind == "url":
        return value.startswith("http://") or value.startswith("https://")

    if indicator_kind == "file_hash_sha256":
        return bool(_SHA256_HEX.match(value))

    if indicator_kind == "email":
        return "@" in value and "." in value.split("@")[-1]

    return indicator_kind == "unknown"


def evaluate_indicator_staleness(
    *,
    observed_at_iso: str,
    evaluated_at_iso: str,
    max_age_seconds: int,
) -> str:
    """Classify indicator staleness relative to adapter policy."""
    observed_at = _parse_utc(observed_at_iso)
    evaluated_at = _parse_utc(evaluated_at_iso)
    age_seconds = (evaluated_at - observed_at).total_seconds()

    if age_seconds < 0:
        return "unknown"

    if age_seconds <= max_age_seconds:
        return "fresh"

    if age_seconds <= max_age_seconds * 2:
        return "stale"

    return "expired"


def validate_and_enrich_indicator(
    indicator: dict,
    *,
    adapter: dict,
    evaluated_at: str,
) -> dict:
    """Apply format, license, and staleness rules to one indicator row."""
    if not isinstance(indicator, dict):
        raise ValueError("Indicator row is required")

    if not isinstance(adapter, dict):
        raise ValueError("Adapter is required")

    enriched = dict(indicator)
    license_block = adapter.get("license") or {}
    staleness_policy = adapter.get("stalenessPolicy") or {}
    max_age = int(staleness_policy.get("maxIndicatorAgeSeconds", 86400))

    enriched["stalenessStatus"] = evaluate_indicator_staleness(
        observed_at_iso=enriched.get("observedAt", evaluated_at),
        evaluated_at_iso=evaluated_at,
        max_age_seconds=max_age,
    )

    if not validate_indicator_value(enriched.get("indicatorKind", "unknown"), enriched.get("value", "")):
        enriched["validationStatus"] = "invalid_format"
        return enriched

    if license_block.get("redistributionAllowed") is False:
        enriched["validationStatus"] = "rejected_license"
        return enriched

    if staleness_policy.get("rejectExpiredIndicators") is True and enriched["stalenessStatus"] == "expired":
        enriched["validationStatus"] = "rejected_stale"
        return enriched

    enriched["validationStatus"] = "valid"
    return enriched


def build_threat_intelligence_adapter_contract_document(
    *,
    tenant_id: str,
    workspace_id: str,
    project_id: str,
    evaluated_at: str,
    feed_adapters: list[dict],
    indicators: list[dict] | None = None,
    adapter_contract_document_id: str | None = None,
    warnings: list[str] | None = None,
) -> dict:
    """Assemble a read-only FND-025 threat intelligence adapter contract document."""
    if not feed_adapters:
        raise ValueError("At least one feed adapter is required")

    adapters_by_id = {row["adapterId"]: row for row in feed_adapters if isinstance(row, dict) and row.get("adapterId")}
    warnings = warnings or []
    indicators = indicators or []
    enriched_indicators: list[dict] = []

    for indicator in indicators:
        adapter_id = indicator.get("adapterId") if isinstance(indicator, dict) else None
        adapter = adapters_by_id.get(adapter_id)

        if adapter is None:
            raise ValueError("Indicator references unknown adapterId: %s" % adapter_id)

        enriched_indicators.append(
            validate_and_enrich_indicator(indicator, adapter=adapter, evaluated_at=evaluated_at)
        )

    document_id = adapter_contract_document_id or str(
        uuid.uuid5(_CONTRACT_NAMESPACE, "%s:%s:%s" % (tenant_id, project_id, evaluated_at))
    )
    document = {
        "schemaVersion": "1.0.0",
        "tenantId": tenant_id,
        "workspaceId": workspace_id,
        "projectId": project_id,
        "adapterContractDocumentId": document_id,
        "evaluatedAt": evaluated_at,
        "feedAdapters": feed_adapters,
        "indicators": enriched_indicators,
        "readOnly": True,
        "warnings": warnings,
    }
    document["summary"] = summarize_threat_intelligence_adapter_contract(document)

    return document


def build_sample_offline_fixture_adapter_contract(
    declared_topology_graph: dict,
    *,
    evaluated_at: str = "2026-12-11T05:00:00Z",
) -> dict:
    """Offline fixture feed with mixed valid and rejected indicators for contract tests."""
    return build_threat_intelligence_adapter_contract_document(
        tenant_id=declared_topology_graph["tenantId"],
        workspace_id=declared_topology_graph["workspaceId"],
        project_id=declared_topology_graph["projectId"],
        evaluated_at=evaluated_at,
        feed_adapters=[
            {
                "adapterId": "adapter:offline-fixture",
                "providerKind": "offline_fixture",
                "enabled": True,
                "license": {
                    "licenseRef": "license:engineering-fixture-redistribution-ok",
                    "redistributionAllowed": True,
                    "attributionRequired": True,
                    "commercialUseAllowed": False,
                },
                "provenance": {
                    "sourceLabel": "fixture:declared-topology-graph",
                    "feedRef": "feeds/offline/sample-iocs.json",
                    "retrievedAt": "2026-12-11T04:30:00Z",
                    "freshnessStatus": "fresh",
                    "evidenceRefs": ["evidence:fixture-threat-feed"],
                },
                "stalenessPolicy": {
                    "maxIndicatorAgeSeconds": 86400,
                    "rejectExpiredIndicators": True,
                },
            }
        ],
        indicators=[
            {
                "indicatorId": "ioc:ipv4-sample",
                "adapterId": "adapter:offline-fixture",
                "indicatorKind": "ipv4",
                "value": "203.0.113.10",
                "observedAt": "2026-12-11T04:00:00Z",
                "validationStatus": "unknown",
                "stalenessStatus": "unknown",
                "confidence": "medium",
            },
            {
                "indicatorId": "ioc:bad-domain",
                "adapterId": "adapter:offline-fixture",
                "indicatorKind": "domain",
                "value": "not-a-valid-domain",
                "observedAt": "2026-12-11T04:00:00Z",
                "validationStatus": "unknown",
                "stalenessStatus": "unknown",
                "confidence": "low",
            },
        ],
        warnings=["offline_fixture_feed_only"],
    )


def _parse_utc(value: str) -> datetime:
    if value.endswith("Z"):
        value = value[:-1] + "+00:00"

    parsed = datetime.fromisoformat(value)

    if parsed.tzinfo is None:
        return parsed.replace(tzinfo=timezone.utc)

    return parsed.astimezone(timezone.utc)