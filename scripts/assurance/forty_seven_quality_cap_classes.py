"""Cap-class rules for FND-208 forty-seven-quality ledger (anchor desk 2026-11-15)."""

from __future__ import annotations

CAP_HONESTY_COPY_EXHAUSTED = "honesty-copy-exhausted"
CAP_SUBSTRATE = "substrate"
CAP_OWNER_PROOF = "owner-proof"
CAP_COMMERCIAL_B = "commercial-b"

ALL_CAP_CLASSES = frozenset(
    {
        CAP_HONESTY_COPY_EXHAUSTED,
        CAP_SUBSTRATE,
        CAP_OWNER_PROOF,
        CAP_COMMERCIAL_B,
    }
)

_CAP_OVERRIDES: dict[str, str] = {
    "Cutting-Edge AI Technology": CAP_SUBSTRATE,
    "AI/Agent Readiness": CAP_SUBSTRATE,
    "Time-to-Value": CAP_OWNER_PROOF,
    "Adoption Friction": CAP_OWNER_PROOF,
    "Proof-of-ROI Readiness": CAP_OWNER_PROOF,
    "Marketability": CAP_COMMERCIAL_B,
    "Commercial Packaging Readiness": CAP_COMMERCIAL_B,
    "Procurement Readiness": CAP_COMMERCIAL_B,
    "Correctness": CAP_HONESTY_COPY_EXHAUSTED,
}


def resolve_cap_class(quality_name: str) -> str:
    return _CAP_OVERRIDES.get(quality_name, CAP_HONESTY_COPY_EXHAUSTED)


def cap_blocks_copy_only_score_lift(cap_class: str) -> bool:
    return cap_class in {CAP_SUBSTRATE, CAP_OWNER_PROOF, CAP_COMMERCIAL_B}