#!/usr/bin/env python3
"""Print disposable-SQL + curl template for FND-110 live supersession proof (no credentials)."""

from __future__ import annotations

import argparse
import textwrap


def main() -> int:
    parser = argparse.ArgumentParser(
        description="FND-110 live supersession proof — connection + curl placeholders (ops).",
    )
    parser.add_argument("--run-id", default="<architecture-run-guid>", help="Committed architecture Run.RunId")
    parser.add_argument(
        "--descriptor-sha256",
        default="<64-lowercase-hex-no-sha256-prefix>",
        help="Golden manifest descriptor SHA-256 for originalDescriptorSha256 query param",
    )
    parser.add_argument(
        "--api-base",
        default="https://<disposable-staging-host>",
        help="API base URL (no trailing slash)",
    )
    parser.add_argument(
        "--tenant-id",
        default="<tenant-guid>",
    )
    parser.add_argument(
        "--workspace-id",
        default="<workspace-guid>",
    )
    parser.add_argument(
        "--project-id",
        default="<project-guid>",
    )
    args = parser.parse_args()

    body = textwrap.dedent(
        f"""
        FND-110 live supersession proof template (paste into release evidence after execution)
        ======================================================================================

        1. Disposable SQL
           - Migration 454 applied on staging catalog.
           - Connection: set ARCHLUCID_CONNECTION_STRING locally (never commit).

        2. Operator read API (replace <bearer-jwt> after minting Reader+ token for scope)

           curl -sS -G \\
             -H "Authorization: Bearer <bearer-jwt>" \\
             -H "x-tenant-id: {args.tenant_id}" \\
             -H "x-workspace-id: {args.workspace_id}" \\
             -H "x-project-id: {args.project_id}" \\
             "{args.api_base}/v1/operator/assessment-corrections/{args.run_id}" \\
             --data-urlencode "originalDescriptorSha256={args.descriptor_sha256}" \\
             --data-urlencode "coverageComplete=true"

        3. FND-116 authority oracle (offline; attach log excerpt)
           dotnet test ArchLucid.Application.Tests -c Release \\
             --filter 'FullyQualifiedName~Fnd116CrossProductConflictGateHarnessTests|FullyQualifiedName~Fnd116MountedExportConflictGateTests|FullyQualifiedName~Fnd116CommitConflictGateTests'

        4. Disposable SQL persistence (same catalog as curl proof)
           dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj -c Release \\
             --filter 'FullyQualifiedName~SqlAssessmentCorrectionSupersessionStoreTests'

        5. Record
           - Attach response JSON, run id, descriptor pin, and workflow/commit SHA.
           - Pair Persistence + Api HTTP tests on the same disposable catalog when run.
           - If incremental reuse pilot couples: also attach G-OPS-18 block from print_fnd086_gops18_pilot_evidence_template.py

        See docs/assurance/FND110_LIVE_SUPERSESSION_PROOF.md for full checklist.
        """
    ).strip()

    print(body)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())