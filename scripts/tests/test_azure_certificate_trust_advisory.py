"""Deterministic #8237 regressions for certificate trust and advisory correlation."""
from __future__ import annotations

from dataclasses import replace
from datetime import datetime, timedelta, timezone
import unittest

from cryptography import x509
from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import rsa
from cryptography.x509.oid import NameOID

from scripts.integration.azure_certificate_trust_advisory import (
    AdvisoryCertificateLead,
    CertificateObservation,
    CertificateUsage,
    HostScope,
    ReplacementDependency,
    RuntimeKind,
    TrustPosture,
    TrustStoreAnchor,
    assess_trust_posture,
    correlate_advisory_lead,
    parse_saml_metadata_signing_thumbprints,
    propose_certificate_trust_replacement,
    reject_compromised_anchor_rollback,
    resolve_anchor,
    sha1_thumbprint_hex,
)
from scripts.integration.fnd014_isolated_dry_run import DryRunAuthorization
from scripts.integration.fnd015_rollback_planner import RollbackPlanningDecision
from scripts.integration.fnd014_isolated_dry_run import RemediationStep

TENANT = "cd2284f3-9ff0-42bf-97a2-2a8f1821f94f"
OTHER_TENANT = "dee9f3ec-9b53-412f-9893-5a5a89079650"
PROJECT = "project-1"
PROPOSAL = "ebd0b52e-1969-4f09-8c53-a6dd5cb9e4ef"
T0 = datetime(2026, 11, 27, 12, tzinfo=timezone.utc)
MAX_AGE = timedelta(minutes=10)
SCOPE = HostScope(TENANT, PROJECT, "gateway-1")
SIM = DryRunAuthorization("planner", TENANT, PROJECT, PROPOSAL, "remediation.simulate", True, "sim-1")
PLAN = RollbackPlanningDecision(True, "remediation.plan", TENANT, PROPOSAL, "plan-1")


def _build_self_signed() -> tuple[bytes, str]:
    key = rsa.generate_private_key(public_exponent=65537, key_size=2048)
    subject = issuer = x509.Name([x509.NameAttribute(NameOID.COMMON_NAME, "securenow-test")])
    cert = (
        x509.CertificateBuilder()
        .subject_name(subject)
        .issuer_name(issuer)
        .public_key(key.public_key())
        .serial_number(x509.random_serial_number())
        .not_valid_before(datetime(2026, 1, 1, tzinfo=timezone.utc))
        .not_valid_after(datetime(2027, 1, 1, tzinfo=timezone.utc))
        .sign(key, hashes.SHA256())
    )
    der = cert.public_bytes(serialization.Encoding.DER)
    return der, sha1_thumbprint_hex(der)


class TrustAndAdvisoryTests(unittest.TestCase):
    def setUp(self):
        self.der, self.thumb = _build_self_signed()
        import base64

        b64 = base64.b64encode(self.der).decode("ascii")
        self.metadata = (
            '<EntityDescriptor xmlns="urn:oasis:names:tc:SAML:2.0:metadata">'
            '<IDPSSODescriptor protocolSupportEnumeration="urn:oasis:names:tc:SAML:2.0:protocol">'
            '<KeyDescriptor use="signing"><KeyInfo><X509Data>'
            f'<X509Certificate>{b64}</X509Certificate>'
            "</X509Data></KeyInfo></KeyDescriptor></IDPSSODescriptor></EntityDescriptor>"
        )
        self.obs_tls = CertificateObservation(
            SCOPE,
            RuntimeKind.GATEWAY,
            CertificateUsage.TLS,
            "leaf-a",
            "issuer-cross",
            None,
            T0,
            "runtime-evidence-1",
        )
        self.obs_sign = replace(
            self.obs_tls,
            scope=replace(self.obs_tls.scope, host_id="vm-2"),
            runtime_kind=RuntimeKind.VIRTUAL_MACHINE,
            usage=CertificateUsage.SIGNING,
            certificate_id="leaf-b",
            issuer_certificate_id="issuer-root",
        )
        self.anchor_trusted = TrustStoreAnchor(SCOPE, "anchor-root", TrustPosture.TRUSTED, "store-1")

    def test_saml_signing_thumbprint_parsing(self):
        found = parse_saml_metadata_signing_thumbprints(self.metadata)
        self.assertEqual((self.thumb,), found)

    def test_cross_signed_chains_resolve_distinct_anchors(self):
        links = {"leaf-a": "issuer-cross", "issuer-cross": "anchor-cross", "leaf-b": "issuer-root"}
        self.assertEqual("anchor-cross", resolve_anchor(self.obs_tls, links))
        self.assertEqual("issuer-root", resolve_anchor(self.obs_sign, links))

    def test_missing_runtime_and_disconnected_hosts_stay_unknown(self):
        broken = replace(self.obs_tls, certificate_id="", evidence_ref="")
        empty_anchors: list[TrustStoreAnchor] = []
        result = assess_trust_posture(broken, empty_anchors, {}, now=T0 + timedelta(minutes=1), max_age=MAX_AGE)
        self.assertIs(TrustPosture.UNKNOWN, result.posture)
        disconnected = replace(self.obs_tls, host_reachable=False)
        result2 = assess_trust_posture(
            disconnected, [self.anchor_trusted], {}, now=T0 + timedelta(minutes=1), max_age=MAX_AGE,
        )
        self.assertEqual("host-disconnected", result2.reason)

    def test_advisory_lead_never_correlates_compromise_without_verification(self):
        lead = AdvisoryCertificateLead(
            "advisory-emudhra",
            ("leaf-a",),
            ("anchor-cross",),
            "advisory-evidence-1",
            independently_verified=False,
        )
        correlation = correlate_advisory_lead([self.obs_tls], lead, {"leaf-a": "issuer-cross"})
        self.assertEqual(("leaf-a",), correlation.matched_certificate_ids)
        self.assertFalse(correlation.compromise_correlated)

    def test_verified_advisory_correlates_when_anchor_and_runtime_intersect(self):
        lead = AdvisoryCertificateLead(
            "advisory-emudhra",
            ("leaf-a",),
            ("anchor-cross",),
            "advisory-evidence-1",
            independently_verified=True,
        )
        links = {"leaf-a": "anchor-cross"}
        obs = replace(self.obs_tls, effective_anchor_id="anchor-cross")
        correlation = correlate_advisory_lead([obs], lead, links)
        self.assertTrue(correlation.compromise_correlated)

    def test_safe_replacement_plan_and_tenant_isolation(self):
        inventory = {
            "gateway-1": self.obs_tls,
        }
        plan = propose_certificate_trust_replacement(
            [
                ReplacementDependency("anchor-cross", "gateway-1", "replacement-cert", "dep-evidence-1"),
            ],
            tenant_id=TENANT,
            project_id=PROJECT,
            planner_id="planner",
            proposal_id=PROPOSAL,
            deployment_policy_ref="policy-ref-1",
            simulation_decision=SIM,
            planning_decision=PLAN,
            inventory_by_host=inventory,
            compromised_anchor_ids=("bad-anchor",),
            prepared_at=T0,
        )
        self.assertIsNotNone(plan)
        wrong_tenant = propose_certificate_trust_replacement(
            [
                ReplacementDependency("anchor-cross", "gateway-1", "replacement-cert", "dep-evidence-1"),
            ],
            tenant_id=OTHER_TENANT,
            project_id=PROJECT,
            planner_id="planner",
            proposal_id=PROPOSAL,
            deployment_policy_ref="policy-ref-1",
            simulation_decision=replace(SIM, tenant_id=OTHER_TENANT),
            planning_decision=replace(PLAN, tenant_id=OTHER_TENANT),
            inventory_by_host=inventory,
            compromised_anchor_ids=(),
            prepared_at=T0,
        )
        self.assertIsNone(wrong_tenant)

    def test_rollback_rejects_restoring_compromised_anchors(self):
        steps = (
            RemediationStep("set-property", "gateway-1", "tls-trust-anchor", "replacement-cert", "bad-anchor"),
        )
        verdict = reject_compromised_anchor_rollback(steps, ("bad-anchor",))
        self.assertFalse(verdict.allowed)


if __name__ == "__main__":
    unittest.main()
