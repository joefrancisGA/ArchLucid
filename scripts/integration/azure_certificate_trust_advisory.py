"""Read-only reference adapter for certificate trust inventory and advisory correlation (#8237)."""
from __future__ import annotations

import base64
import hashlib
import xml.etree.ElementTree as ET
from dataclasses import dataclass
from datetime import datetime, timedelta
from enum import Enum
from typing import Mapping, Sequence
from uuid import UUID

from scripts.integration.fnd014_isolated_dry_run import (
    DryRunAuthorization,
    RemediationStep,
    simulate_remediation,
)
from scripts.integration.fnd015_rollback_planner import (
    RollbackPlanningDecision,
    plan_rollout_and_rollback,
)


class RuntimeKind(Enum):
    VIRTUAL_MACHINE = "vm"
    CONTAINER = "container"
    GATEWAY = "gateway"
    RUNTIME = "runtime"


class CertificateUsage(Enum):
    TLS = "tls"
    SIGNING = "signing"


class TrustPosture(Enum):
    TRUSTED = "trusted"
    DISTRUSTED = "distrusted"
    OVERRIDDEN = "overridden"
    UNKNOWN = "unknown"


def _local_name(tag: str) -> str:
    return tag.rsplit("}", 1)[-1]


def sha1_thumbprint_hex(der: bytes) -> str:
    return hashlib.sha1(der, usedforsecurity=False).hexdigest().upper()


def parse_saml_metadata_signing_thumbprints(metadata_xml: str) -> tuple[str, ...]:
    if not metadata_xml or not metadata_xml.strip():
        return ()
    try:
        root = ET.fromstring(metadata_xml)
    except ET.ParseError:
        return ()
    thumbprints: list[str] = []
    for node in root.iter():
        if _local_name(node.tag) != "KeyDescriptor":
            continue
        use = node.attrib.get("use")
        if use is not None and use != "signing":
            continue
        for cert_node in node.iter():
            if _local_name(cert_node.tag) != "X509Certificate" or not cert_node.text:
                continue
            try:
                der = base64.b64decode(cert_node.text.strip())
            except (ValueError, TypeError):
                continue
            if der:
                thumbprints.append(sha1_thumbprint_hex(der))
    return tuple(dict.fromkeys(thumbprints))


@dataclass(frozen=True)
class HostScope:
    tenant_id: str
    project_id: str
    host_id: str


@dataclass(frozen=True)
class CertificateObservation:
    scope: HostScope
    runtime_kind: RuntimeKind
    usage: CertificateUsage
    certificate_id: str
    issuer_certificate_id: str | None
    effective_anchor_id: str | None
    observed_at: datetime
    evidence_ref: str
    host_reachable: bool = True


@dataclass(frozen=True)
class TrustStoreAnchor:
    scope: HostScope
    anchor_id: str
    posture: TrustPosture
    evidence_ref: str


@dataclass(frozen=True)
class AdvisoryCertificateLead:
    advisory_id: str
    alleged_certificate_ids: tuple[str, ...]
    alleged_compromised_anchor_ids: tuple[str, ...]
    evidence_ref: str
    independently_verified: bool


@dataclass(frozen=True)
class TrustAssessment:
    posture: TrustPosture
    reason: str
    usage: CertificateUsage
    anchor_id: str | None


@dataclass(frozen=True)
class AdvisoryCorrelation:
    advisory_id: str
    matched_certificate_ids: tuple[str, ...]
    matched_hosts: tuple[str, ...]
    compromise_correlated: bool


@dataclass(frozen=True)
class ReplacementDependency:
    anchor_id: str
    host_id: str
    replacement_certificate_id: str
    evidence_ref: str


@dataclass(frozen=True)
class CertificateReplacementPlan:
    tenant_id: str
    project_id: str
    proposal_id: str
    planner_id: str
    inverse_steps: tuple[RemediationStep, ...]
    rollout_document: Mapping[str, object]
    prepared_at: datetime


@dataclass(frozen=True)
class RollbackSafetyVerdict:
    allowed: bool
    reason: str


def _uuid(value: str) -> bool:
    try:
        parsed = UUID(value)
        return str(parsed) == value and parsed.int != 0
    except (TypeError, ValueError, AttributeError):
        return False


def _text(value: object) -> bool:
    return isinstance(value, str) and bool(value.strip())


def resolve_anchor(observation: CertificateObservation, issuer_links: Mapping[str, str]) -> str | None:
    if observation.effective_anchor_id:
        return observation.effective_anchor_id
    walked: set[str] = set()
    current = observation.certificate_id
    while current and current not in walked:
        walked.add(current)
        parent = issuer_links.get(current)
        if parent is None:
            return current
        current = parent
    return None


def _anchor_posture(scope: HostScope, anchor_id: str | None, anchors: Sequence[TrustStoreAnchor]) -> TrustPosture | None:
    if not anchor_id:
        return None
    postures = {
        entry.posture
        for entry in anchors
        if entry.anchor_id == anchor_id
        and entry.scope.tenant_id == scope.tenant_id
        and entry.scope.project_id == scope.project_id
    }
    if not postures:
        return None
    if TrustPosture.DISTRUSTED in postures:
        return TrustPosture.DISTRUSTED
    if TrustPosture.OVERRIDDEN in postures:
        return TrustPosture.OVERRIDDEN
    if TrustPosture.TRUSTED in postures:
        return TrustPosture.TRUSTED
    return TrustPosture.UNKNOWN


def assess_trust_posture(
    observation: CertificateObservation,
    anchors: Sequence[TrustStoreAnchor],
    issuer_links: Mapping[str, str],
    *,
    now: datetime,
    max_age: timedelta,
) -> TrustAssessment:
    if not _text(observation.certificate_id) or not _text(observation.evidence_ref):
        return TrustAssessment(TrustPosture.UNKNOWN, "missing-certificate-evidence",
                               observation.usage, None)
    if not observation.host_reachable:
        return TrustAssessment(TrustPosture.UNKNOWN, "host-disconnected",
                               observation.usage, observation.effective_anchor_id)
    if observation.observed_at.tzinfo is None or now.tzinfo is None:
        return TrustAssessment(TrustPosture.UNKNOWN, "timestamp-not-timezone-aware",
                               observation.usage, None)
    if now - observation.observed_at > max_age:
        return TrustAssessment(TrustPosture.UNKNOWN, "stale-runtime-evidence",
                               observation.usage, observation.effective_anchor_id)
    anchor_id = resolve_anchor(observation, issuer_links)
    configured = _anchor_posture(observation.scope, anchor_id, anchors)
    if configured is TrustPosture.DISTRUSTED:
        return TrustAssessment(TrustPosture.DISTRUSTED, "anchor-distrusted",
                               observation.usage, anchor_id)
    if configured is TrustPosture.OVERRIDDEN:
        return TrustAssessment(TrustPosture.OVERRIDDEN, "anchor-overridden",
                               observation.usage, anchor_id)
    if configured is TrustPosture.TRUSTED:
        return TrustAssessment(TrustPosture.TRUSTED, "anchor-trusted",
                               observation.usage, anchor_id)
    return TrustAssessment(TrustPosture.UNKNOWN, "anchor-not-inventory",
                           observation.usage, anchor_id)


def correlate_advisory_lead(
    observations: Sequence[CertificateObservation],
    lead: AdvisoryCertificateLead,
    issuer_links: Mapping[str, str],
) -> AdvisoryCorrelation:
    alleged = set(lead.alleged_certificate_ids)
    matched_ids: list[str] = []
    matched_hosts: list[str] = []
    for observation in observations:
        if observation.certificate_id not in alleged:
            continue
        matched_ids.append(observation.certificate_id)
        matched_hosts.append(observation.scope.host_id)
    anchor_hits = {
        resolve_anchor(observation, issuer_links)
        for observation in observations
        if observation.certificate_id in alleged
    }
    anchor_hits.discard(None)
    compromise_correlated = (
        lead.independently_verified
        and bool(anchor_hits.intersection(set(lead.alleged_compromised_anchor_ids)))
        and bool(matched_ids)
    )
    return AdvisoryCorrelation(
        lead.advisory_id,
        tuple(dict.fromkeys(matched_ids)),
        tuple(dict.fromkeys(matched_hosts)),
        compromise_correlated,
    )


def reject_compromised_anchor_rollback(
    inverse_steps: Sequence[RemediationStep],
    compromised_anchor_ids: Sequence[str],
) -> RollbackSafetyVerdict:
    compromised = {anchor for anchor in compromised_anchor_ids if anchor}
    if not compromised:
        return RollbackSafetyVerdict(True, "no-compromised-anchors-listed")
    for step in inverse_steps:
        if step.key not in ("trust-anchor", "tls-trust-anchor", "signing-trust-anchor"):
            continue
        if step.new_value in compromised:
            return RollbackSafetyVerdict(False, "rollback-would-restore-compromised-anchor")
    return RollbackSafetyVerdict(True, "rollback-does-not-restore-compromised-anchor")


def propose_certificate_trust_replacement(
    replacements: Sequence[ReplacementDependency],
    *,
    tenant_id: str,
    project_id: str,
    planner_id: str,
    proposal_id: str,
    deployment_policy_ref: str,
    simulation_decision: DryRunAuthorization,
    planning_decision: RollbackPlanningDecision,
    inventory_by_host: Mapping[str, CertificateObservation],
    compromised_anchor_ids: Sequence[str],
    prepared_at: datetime,
) -> CertificateReplacementPlan | None:
    if (not _uuid(tenant_id) or not _uuid(proposal_id) or not _text(project_id)
            or not _text(planner_id) or not _text(deployment_policy_ref)
            or not replacements or len(replacements) > 100):
        return None
    source: dict[str, dict[str, str]] = {}
    steps: list[RemediationStep] = []
    for item in replacements:
        observation = inventory_by_host.get(item.host_id)
        if observation is None:
            return None
        if (observation.scope.tenant_id, observation.scope.project_id) != (tenant_id, project_id):
            return None
        if item.anchor_id in compromised_anchor_ids:
            return None
        properties = source.setdefault(item.host_id, {})
        key = "tls-trust-anchor" if observation.usage is CertificateUsage.TLS else "signing-trust-anchor"
        old = observation.certificate_id
        properties[key] = old
        steps.append(RemediationStep("set-property", item.host_id, key, old, item.replacement_certificate_id))
    steps.sort(key=lambda step: (step.resource_id, step.key))
    evidence_refs = tuple(sorted({item.evidence_ref for item in replacements}))
    dry_run = simulate_remediation(
        source, steps, principal_id=planner_id, tenant_id=tenant_id, project_id=project_id,
        proposal_id=proposal_id, decision=simulation_decision,
    )
    rollout = plan_rollout_and_rollback(
        dry_run, tenant_id=tenant_id, proposal_id=proposal_id, evidence_refs=evidence_refs,
        deployment_policy_ref=deployment_policy_ref, decision=planning_decision,
    )
    if rollout.status != "planned" or rollout.document is None:
        return None
    rollback_safety = reject_compromised_anchor_rollback(rollout.inverse_steps, compromised_anchor_ids)
    if not rollback_safety.allowed:
        return None
    return CertificateReplacementPlan(
        tenant_id, project_id, proposal_id, planner_id, rollout.inverse_steps,
        rollout.document, prepared_at,
    )
