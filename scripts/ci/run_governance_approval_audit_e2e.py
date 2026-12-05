#!/usr/bin/env python3
"""Run only the approval-to-audit browser case with an owned, disposable SQL catalog."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import secrets
import shutil
import signal
import socket
import subprocess
import sys
import tempfile
import time
from urllib.error import HTTPError, URLError
from urllib.request import build_opener, HTTPRedirectHandler, ProxyHandler, Request

from governance_review_retry import exercise as exercise_review_retry
from governance_worker_recovery import recover


ROOT = Path(__file__).resolve().parents[2]
UI = ROOT / "archlucid-ui"
SPEC = "live-api-governance-approval-audit.spec.ts"
FIXTURE = ROOT / "fixtures/demo-workspaces/demo-workspaces.fixture.manifest.json"
# Same approved image as the disposable SQL rehearsal.
SQL_IMAGE = "mcr.microsoft.com/mssql/server:2022-CU22-ubuntu-22.04"
SQL_DIGEST = "sha256:db9a8fe3098b7e8bbde41106bdc7caee942e97124e5fdb71b872ca208de3092d"
CATALOG = "ArchLucidGovernanceApprovalE2e"
ISSUER = "https://governance-approval-e2e.archlucid.local"
AUDIENCE = "api://archlucid-governance-approval-e2e"
PROOF_STAGES = ("fixture", "browser-approval", "durable-audit")
RETRY_SCENARIOS = {"retry": "recover", "retry-cancel": "cancel", "retry-publish-wins": "publish",
                   "retry-restart": "restart"}
SPLIT_HOST_CASES = ("worker", *RETRY_SCENARIOS)
CASES = {
    "approval": (SPEC, "governance-approval-audit", "approval-audit", PROOF_STAGES),
    "sealed-export": (SPEC, "governance-sealed-export", "approval-audit",
                      ("evidence-backed-fixture", *PROOF_STAGES, "sealed-control-denied", "sealed-export")),
    "sealed-export-api": ("sealed-export-api.proof.ts", "sealed-export-api", "sealed-export-api",
                          ("evidence-backed-fixture", "zip-matches-seal", "durable-export-audit")),
    "graph-complete": ("live-api-first-signed-in-session.spec.ts", "first-session-archlucid-complete", "first-session-proof",
                       ("graph-api", "graph-browser", "complete-export")),
    "graph-conflict": ("live-api-first-signed-in-session.spec.ts", "first-session-archlucid-conflict", "first-session-proof",
                       ("conflict-unpublished", "conflict-export-denied")),
    "worker": ("live-api-authority-worker-recovery.spec.ts", "authority-worker-recovery", "worker-recovery",
               ("browser-admission", "durable-replacement", "browser-result")),
    "retry": ("live-api-authority-review-retry.spec.ts", "authority-review-retry", "review-retry",
              ("browser-admission", "browser-retry", "durable-recovery")),
    "retry-cancel": ("live-api-authority-review-retry.spec.ts", "authority-review-retry-cancel", "review-retry",
                     ("browser-admission", "browser-retry", "cancel-request", "browser-cancel", "durable-cancellation")),
    "retry-publish-wins": ("live-api-authority-review-retry.spec.ts", "authority-review-retry-publish-wins", "review-retry",
                           ("browser-admission", "browser-retry", "cancel-request", "cancel-conflict", "durable-recovery")),
    "retry-restart": ("live-api-authority-review-retry.spec.ts", "authority-review-retry-restart", "review-retry",
                      ("browser-admission", "browser-retry", "api-worker-restart", "durable-recovery")),
}
STAGE_LIMITS = {
    "preflight": 30,
    "api-build": 900,
    "worker-build": 900,
    "sql-startup": 240,
    "sql-readiness": 120,
    "fixture-setup": 110,
    "api-readiness": 240,
    "fixture-readiness": 100,
    "api-export-case": 420,
    "api-export-result": 15,
    "browser-case": 1200,
    "browser-result": 15,
}


class SetupError(Exception):
    pass


class ProcessExit(SetupError):
    def __init__(self, message, status):
        super().__init__(message)
        self.status = status


class StageDeadline(SetupError):
    pass


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


def mark(stage, status):
    print(f"approval-audit: {stage}={status}", flush=True)


def source_revision():
    try:
        result = subprocess.run(
            ["git", "rev-parse", "HEAD"], cwd=ROOT, capture_output=True, text=True, timeout=3,
        )
        revision = result.stdout.strip()
        if result.returncode == 0 and re.fullmatch(r"[0-9a-f]{40}", revision):
            return revision
    except (OSError, subprocess.TimeoutExpired, ValueError):
        pass
    return None


class RunStage:
    def __init__(self, case):
        self.case = case
        self.revision = source_revision()
        self.name = None
        self.last_passed = None

    def start(self, name):
        if self.name is not None:
            self.pass_current()
        self.name = name
        self.started = time.monotonic()
        mark(name, "started")

    def limit(self, seconds):
        remaining = STAGE_LIMITS[self.name] - (time.monotonic() - self.started)
        if remaining <= 0:
            raise StageDeadline("stage deadline exceeded")
        return min(seconds, remaining)

    def pass_current(self):
        self.limit(STAGE_LIMITS[self.name])
        self.last_passed = self.name
        mark(self.name, "passed")

    def command(self, args, *, timeout, **kwargs):
        return command(args, timeout=self.limit(timeout), **kwargs)

    def wait_for(self, label, check, seconds):
        wait_for(label, check, self.limit(seconds))

    def api_status(self, *args, **kwargs):
        return api_status(*args, timeout=self.limit(5), **kwargs)

    def retain_failure(self, exc):
        # Serialize known fields only. Exception text can contain arguments, URLs or paths.
        if isinstance(exc, ProcessExit):
            kind, exit_code = "process_exit", exc.status
        elif isinstance(exc, (StageDeadline, subprocess.TimeoutExpired)):
            kind, exit_code = "deadline_exceeded", None
        elif isinstance(exc, OSError):
            kind, exit_code = "operating_system_error", None
        elif isinstance(exc, ValueError):
            kind, exit_code = "invalid_input_or_report", None
        else:
            kind, exit_code = "stage_failed", None
        report = {
            "schema_version": 1, "case": self.case, "source_revision": self.revision,
            "stage": self.name, "last_passed_stage": self.last_passed, "failure_kind": kind,
            "exit_code": exit_code, "stage_limit_seconds": STAGE_LIMITS[self.name],
            "stage_elapsed_seconds": round(time.monotonic() - self.started, 3),
        }
        try:
            output = UI / "test-results"
            output.mkdir(exist_ok=True)
            saved = Path(tempfile.mkdtemp(prefix="e2e-runner-", dir=output)) / "e2e-runner-failure.json"
            saved.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
            print(f"E2E runner failure report: {saved}", file=sys.stderr)
        except OSError:
            print("E2E runner failure report could not be retained.", file=sys.stderr)


def finish_process(proc):
    try:
        os.killpg(proc.pid, signal.SIGTERM)
    except ProcessLookupError:
        return
    try:
        proc.wait(timeout=5)
    except subprocess.TimeoutExpired:
        os.killpg(proc.pid, signal.SIGKILL)
        proc.wait(timeout=5)


def command(args, *, timeout, env=None, cwd=ROOT, capture=False, quiet=False):
    stdout = subprocess.PIPE if capture else subprocess.DEVNULL if quiet else None
    stderr = subprocess.DEVNULL if quiet else None
    with subprocess.Popen(
        args, cwd=cwd, env=env, stdout=stdout, stderr=stderr, text=True, start_new_session=True
    ) as proc:
        try:
            output, _ = proc.communicate(timeout=timeout)
        except BaseException:
            finish_process(proc)
            raise
        if proc.returncode:
            raise ProcessExit(f"{args[0]} exited with status {proc.returncode}", proc.returncode)
        return output.strip() if output is not None else ""


def owned_sql_port(binding):
    match = re.fullmatch(r"127\.0\.0\.1:([0-9]{1,5})", binding)
    if not match or not 0 < int(match[1]) <= 65535:
        raise SetupError("SQL must publish one loopback-only port")
    return int(match[1])


def local_docker(run_command=None):
    run_command = command if run_command is None else run_command
    context = os.environ.get("DOCKER_CONTEXT")
    if context or not os.environ.get("DOCKER_HOST"):
        daemon = run_command(
            ["docker", "context", "inspect", *([context] if context else []),
             "--format", "{{.Endpoints.docker.Host}}"], timeout=10, capture=True,
        )
    else:
        daemon = os.environ["DOCKER_HOST"]
    if not daemon.startswith("unix:///"):
        raise SetupError("the SQL fixture needs a local Docker Unix socket")


def pinned_sql_image(run_command=None):
    run_command = command if run_command is None else run_command
    run_command(["docker", "pull", SQL_IMAGE], timeout=180, quiet=True)
    # Verify the pulled tag, then start the immutable local image ID.
    details = run_command(
        ["docker", "image", "inspect", "--format",
         "{{.Id}}{{range .RepoDigests}}{{println}}{{.}}{{end}}", SQL_IMAGE],
        timeout=15, capture=True,
    ).splitlines()
    if (not details or not re.fullmatch(r"sha256:[0-9a-f]{64}", details[0])
            or not any(d.rsplit("@", 1)[-1] == SQL_DIGEST for d in details)):
        raise SetupError("SQL Server image did not match the approved digest")
    return details[0]


def wait_for(label, check, seconds):
    end = time.monotonic() + seconds
    while time.monotonic() < end:
        if check() and time.monotonic() < end:
            return
        time.sleep(max(0, min(2, end - time.monotonic())))
    raise StageDeadline(f"{label} did not become ready")


def api_status(url, method="GET", headers=None, body=None, *, timeout=5):
    # Do not forward the ephemeral credentials to proxy servers or redirects.
    client = build_opener(ProxyHandler({}), NoRedirect())
    try:
        with client.open(Request(url, data=body, headers=headers or {}, method=method), timeout=timeout) as response:
            return response.status
    except HTTPError as exc:
        return exc.code
    except (URLError, TimeoutError):
        return 0


def reserve_ports():
    with socket.socket() as api, socket.socket() as ui:
        for listener in (api, ui):
            listener.bind(("127.0.0.1", 0))
        return api.getsockname()[1], ui.getsockname()[1]


def verify_report(report, case="approval"):
    spec_file, _, prefix, stages = CASES[case]
    def tests(suites, inherited_file=""):
        for suite in suites:
            file = suite.get("file") or inherited_file
            for spec in suite.get("specs", []):
                for test in spec.get("tests", []):
                    yield spec.get("file") or file, test
            yield from tests(suite.get("suites", []), file)

    recorded = list(tests(report.get("suites", [])))
    if len(recorded) != 1:
        raise SetupError("expected one selected browser case")
    file, test = recorded[0]
    results = test.get("results", [])
    if (Path(file).name != spec_file or test.get("status") != "expected"
            or len(results) != 1 or results[0].get("status") != "passed"):
        raise SetupError("the selected browser case did not complete with one pass")
    stdout = "".join(item.get("text", "") for item in results[0].get("stdout", []))
    observed = re.findall(rf"^{re.escape(prefix)}: ([a-z-]+)=passed$", stdout, re.M)
    if tuple(observed) != stages:
        raise SetupError("the browser result did not record its ordered proof stages")


def clean_env():
    # Do not inherit a developer's API, cloud, mail, database, or token configuration.
    allow = {"PATH", "HOME", "USER", "LOGNAME", "TMPDIR", "LANG", "LC_ALL", "DOTNET_ROOT",
             "DOTNET_CLI_HOME", "NUGET_PACKAGES", "PLAYWRIGHT_BROWSERS_PATH", "SSL_CERT_FILE",
             "SSL_CERT_DIR", "NODE_EXTRA_CA_CERTS", "XDG_CACHE_HOME"}
    return {key: value for key, value in os.environ.items() if key in allow}


def mint(tmp, fixture, role, subject, *, run_command):
    token_file = tmp / f"{role}.jwt"
    run_command([
        "python3", str(ROOT / "scripts/ci/mint_ci_jwt.py"),
        "--private-key", str(tmp / "jwt-private.pem"), "--issuer", ISSUER, "--audience", AUDIENCE,
        "--tenant-id", fixture["defaultTenantId"], "--workspace-id", fixture["workspaceA"]["workspaceId"],
        "--project-id", fixture["workspaceA"]["projectId"], "--name", role, "--sub", subject,
        "--out-token", str(token_file),
    ], timeout=20, quiet=True)
    return token_file.read_text().strip()


def remove_sql(container):
    try:
        command(["docker", "rm", "-f", "-v", container], timeout=20, quiet=True)
    except SetupError:
        if command(["docker", "ps", "-a", "--filter", f"name=^/{container}$",
                    "--format", "{{.Names}}"], timeout=10, capture=True, quiet=True):
            raise


def retain_approval_failure(tmp):
    reports = list((tmp / "test-results").glob("*/governance-approval-failure.json"))
    if len(reports) != 1 or not reports[0].is_file():
        return
    try:
        output = UI / "test-results"
        output.mkdir(exist_ok=True)
        saved = Path(tempfile.mkdtemp(prefix="approval-audit-", dir=output)) / reports[0].name
        shutil.copyfile(reports[0], saved)
        print(f"Approval browser failure report: {saved}", file=sys.stderr)
    except OSError:
        print("Approval browser failure report could not be retained.", file=sys.stderr)


def run(tmp, case="approval"):
    spec_file, tag, _, _ = CASES[case]
    api_only = case == "sealed-export-api"
    stage = RunStage(case)
    stage.start("preflight")
    container = None
    api_process = None
    old_umask = os.umask(0o077)
    try:
        for tool in ("docker", "dotnet", "node", "npm", "python3", "openssl"):
            if not shutil.which(tool):
                raise SetupError(f"{tool} is not installed")
        if not (UI / "node_modules/playwright/cli.js").is_file():
            raise SetupError("install the UI dependencies and Playwright Chromium before running")
        if not api_only:
            chromium = stage.command(
                ["node", "-e", "process.stdout.write(require('playwright').chromium.executablePath())"],
                cwd=UI, timeout=10, capture=True,
            )
            if not chromium or not Path(chromium).is_file():
                raise SetupError("install Chromium with npx playwright install --with-deps chromium")
        local_docker(stage.command)

        stage.start("api-build")
        stage.command(["dotnet", "build", "ArchLucid.Api/ArchLucid.Api.csproj", "-c", "Release"], timeout=900)

        if case in SPLIT_HOST_CASES:
            stage.start("worker-build")
            stage.command(["dotnet", "build", "ArchLucid.Worker/ArchLucid.Worker.csproj", "-c", "Release"], timeout=900)

        stage.start("sql-startup")
        image = pinned_sql_image(stage.command)
        container = f"archlucid-approval-audit-{secrets.token_hex(8)}"
        password = f"Aa1!{secrets.token_hex(20)}"
        stage.command([
            "docker", "run", "--detach", "--rm", "--name", container, "--publish", "127.0.0.1::1433",
            "--env", "ACCEPT_EULA=Y", "--env", "MSSQL_PID=Developer", "--env", "MSSQL_SA_PASSWORD",
            "--env", "MSSQL_MEMORY_LIMIT_MB=2048", image,
        ], timeout=30, env={**os.environ, "MSSQL_SA_PASSWORD": password}, quiet=True)
        sql_port = owned_sql_port(stage.command(["docker", "port", container, "1433/tcp"], timeout=10, capture=True))

        def sql(query, catalog="master"):
            return stage.command(["docker", "exec", "--env", "SQLCMDPASSWORD", container, "/opt/mssql-tools18/bin/sqlcmd",
                            "-S", "localhost", "-U", "sa", "-C", "-b", "-l", "3", "-t", "10",
                            "-d", catalog, "-h", "-1", "-W", "-Q", query],
                           timeout=15, env={**os.environ, "SQLCMDPASSWORD": password}, capture=True, quiet=True)

        def sql_ready():
            try:
                sql("SET NOCOUNT ON; SELECT 1;")
                return True
            except StageDeadline:
                raise
            except (SetupError, subprocess.TimeoutExpired):
                return False

        stage.start("sql-readiness")
        stage.wait_for("disposable SQL", sql_ready, 120)
        stage.start("fixture-setup")
        sql(f"CREATE DATABASE [{CATALOG}]; ALTER DATABASE [{CATALOG}] SET READ_COMMITTED_SNAPSHOT ON;")
        fixture = json.loads(FIXTURE.read_text())
        run_id = fixture["workspaceA"]["runId"]
        stage.command(["openssl", "genrsa", "-out", str(tmp / "jwt-private.pem"), "2048"], timeout=20, quiet=True)
        stage.command(["openssl", "rsa", "-in", str(tmp / "jwt-private.pem"), "-pubout",
                 "-out", str(tmp / "jwt-public.pem")], timeout=20, quiet=True)
        submitter = mint(tmp, fixture, "e2e-approval-submitter", "e2e-approval-submit", run_command=stage.command)
        reviewer = mint(tmp, fixture, "e2e-approval-reviewer", "e2e-approval-review", run_command=stage.command)
        api_port, ui_port = reserve_ports()
        api_url, app_url = (f"http://127.0.0.1:{port}" for port in (api_port, ui_port))
        harness_secret = secrets.token_hex(24)
        sql_connection = (
            f"Server=127.0.0.1,{sql_port};Initial Catalog={CATALOG};User ID=sa;Password={password};"
            "Encrypt=True;TrustServerCertificate=True;Connect Timeout=8"
        )
        async_authority = {
            "FeatureManagement__FeatureFlags__AsyncAuthorityPipeline": "true",
            "FeatureManagement__AsyncAuthorityPipeline": "true",
            "AnalysisExecution__EnableDurableAuthorityRecovery": "true",
        }
        suffix = hashlib.sha256(tmp.name.encode()).hexdigest()[:16]
        api_application = "ArchLucid.E2eAuthorityApi." + suffix

        def start_api(label, seed):
            with (tmp / f"{label}.log").open("w") as log:
                return subprocess.Popen(
                    ["dotnet", "run", "--no-build", "--no-launch-profile", "-c", "Release",
                     "--project", "ArchLucid.Api/ArchLucid.Api.csproj"],
                    cwd=ROOT, stdout=log, stderr=subprocess.STDOUT, start_new_session=True, env={
                    **clean_env(), "ASPNETCORE_ENVIRONMENT": "Development", "ASPNETCORE_URLS": api_url,
                    "ConnectionStrings__ArchLucid": f"{sql_connection};Application Name={api_application}",
                    **({"Hosting__Role": "Api", **async_authority} if case in SPLIT_HOST_CASES else {}),
                    **({"AnalysisExecution__EnableDurableSecureNowRecovery": "true",
                        "AnalysisExecution__EnableDependencyAwareAnalysisReuse": "true"}
                       if case.startswith("graph-") else {}),
                    **({"AuthorityPipelineWork__MaxAttemptsBeforeDeadLetter": "1"} if case == "graph-conflict" else {}),
                    "ArchLucid__StorageProvider": "Sql", "ArchLucid__SqlTopology__Mode": "SingleCatalog",
                    "ArchLucidAuth__Mode": "JwtBearer",
                    "ArchLucidAuth__Authority": "", "ArchLucidAuth__Audience": "",
                    "ArchLucidAuth__JwtSigningPublicKeyPemPath": str(tmp / "jwt-public.pem"),
                    "ArchLucidAuth__JwtLocalIssuer": ISSUER, "ArchLucidAuth__JwtLocalAudience": AUDIENCE,
                    "Authentication__ApiKey__DevelopmentBypassAll": "false",
                    "Demo__Enabled": "true", "Demo__SeedOnStartup": "true" if seed else "false",
                    "AgentExecution__Mode": "Simulator",
                    "Cors__AllowedOrigins__0": app_url, "HostLeaderElection__Enabled": "false",
                    "ArchLucid__E2eHarness__SharedSecret": harness_secret,
                    "ArchLucid__CiLiveE2e__GrantDefaultTenantEnterprise": "true",
                    "AzureOpenAI__Endpoint": "", "AzureOpenAI__ApiKey": "", "AzureOpenAI__DeploymentName": "",
                    "AzureOpenAI__EmbeddingDeploymentName": "",
                    },
                )

        stage.start("api-readiness")
        api_process = start_api("api", seed=True)

        def api_ready():
            status = api_process.poll()
            if status is not None:
                raise ProcessExit("disposable API exited before readiness", status)
            return stage.api_status(api_url + "/health/ready") == 200

        stage.wait_for("disposable API", api_ready, 240)

        def restart_api():
            nonlocal api_process
            prior = api_process.pid
            finish_process(api_process)
            api_process = start_api("restarted-api", seed=False)
            if api_process.pid == prior:
                raise SetupError("the retry did not restart the API process")
            stage.wait_for("restarted disposable API", api_ready, 100)

        stage.start("fixture-readiness")
        grant_status = stage.api_status(
            api_url + "/v1/e2e/tenant/grant-enterprise-commercial", "POST",
            {"Content-Type": "application/json", "X-ArchLucid-E2e-Harness-Secret": harness_secret},
            json.dumps({"tenantId": fixture["defaultTenantId"]}).encode(),
        )
        if grant_status != 204:
            raise SetupError(f"disposable tenant grant returned HTTP {grant_status}")
        summary = f"{api_url}/v1/authority/reviews/{run_id}/buyer-summary"
        stage.wait_for("seeded review", lambda: stage.api_status(summary, headers={
            "Authorization": f"Bearer {submitter}", "Accept": "application/json"
        }) == 200, 90)

        execution_stage = "api-export-case" if api_only else "browser-case"
        stage.start(execution_stage)
        report_path = tmp / "playwright.json"
        config = ["-c", "playwright.sealed-export-api.proof.config.ts"] if api_only else []
        browser_args = ["node", "node_modules/playwright/cli.js", "test", *config, spec_file,
                        "--grep", f"@{tag}$", "--workers=1", "--retries=0", "--reporter=list,json",
                        f"--global-timeout={STAGE_LIMITS[execution_stage] * 1000}",
                        f"--output={tmp / 'test-results'}"]
        browser_env = {
                     **clean_env(), "CI": "1", "PORT": str(ui_port), "PLAYWRIGHT_BASE_URL": app_url,
                     "LIVE_API_URL": api_url, "LIVE_JWT_TOKEN": submitter, "LIVE_JWT_PEER_TOKEN": reviewer,
                     "ARCHLUCID_BFF_SESSION_SIGNING_SECRET": secrets.token_hex(32),
                     "NEXT_PUBLIC_ARCHLUCID_AUTH_MODE": "jwt-bearer",
                     "NEXT_PUBLIC_E2E_ALLOW_DEMO_BLOCKED_ROUTES": "1",
                     "LIVE_E2E_BIND_LOOPBACK": "1",
                     "ARCHLUCID_PROXY_ALLOW_CLIENT_SCOPE_HEADERS": "false",
                     "ARCHLUCID_PROXY_TRUST_SERVER_SCOPE_ONLY": "true",
                     # The deterministic demo GUIDs are accepted by the API but do not all
                     # have RFC version/variant bits, so trust the same fixed scope as the JWTs.
                     "ARCHLUCID_PROXY_TENANT_ID": fixture["defaultTenantId"],
                     "ARCHLUCID_PROXY_WORKSPACE_ID": fixture["workspaceA"]["workspaceId"],
                     "ARCHLUCID_PROXY_PROJECT_ID": fixture["workspaceA"]["projectId"],
                     "LIVE_E2E_GOVERNANCE_APPROVAL_AUDIT": "1" if case == "approval" else "0",
                     "LIVE_E2E_GOVERNANCE_SEALED_EXPORT": "1" if case == "sealed-export" else "0",
                     "LIVE_E2E_GOVERNANCE_PREPARE_SEALED_FIXTURE": "1" if case == "sealed-export" else "0",
                     "LIVE_E2E_SEALED_EXPORT_API_ONLY": "1" if api_only else "0",
                     "LIVE_E2E_EXPORT_CONTROL_RUN_ID": run_id if case == "sealed-export" else "",
                     "LIVE_E2E_FIRST_SIGNED_IN_SESSION": "1" if case.startswith("graph-") else "0",
                     "LIVE_E2E_APPROVAL_FIXTURE_RUN_ID": run_id,
                     "LIVE_E2E_APPROVAL_API_LOG_FILE": str(tmp / "api.log"),
                     "PLAYWRIGHT_JSON_OUTPUT_FILE": str(report_path),
        }
        if case in SPLIT_HOST_CASES:
            exchange = tmp / "worker-exchange"
            exchange.mkdir()
            application = "ArchLucid.E2eWorkerRecovery." + suffix

            def start_worker(label):
                # Use the exact executable and only the disposable, runner-created catalog.
                build_root = ROOT / "ArchLucid.Worker/bin/Release/net10.0"
                with (tmp / f"{label}.log").open("w") as log:
                    return subprocess.Popen(["dotnet", str(build_root / "ArchLucid.Worker.dll")],
                        cwd=build_root, stdout=log, stderr=subprocess.STDOUT, start_new_session=True, env={
                            **clean_env(), **async_authority, "ASPNETCORE_ENVIRONMENT": "Development",
                            "ASPNETCORE_URLS": "http://127.0.0.1:0", "Hosting__Role": "Worker",
                            "ArchLucid__StorageProvider": "Sql", "ArchLucid__SqlTopology__Mode": "SingleCatalog",
                            "ArchLucidAuth__Mode": "DevelopmentBypass", "AgentExecution__Mode": "Simulator",
                            "ConnectionStrings__ArchLucid": f"{sql_connection};Application Name={application}",
                            "Demo__Enabled": "false", "Demo__SeedOnStartup": "false",
                            "ArchLucid__TenantHealthScoring__Enabled": "false",
                            "HostLeaderElection__LeaseDurationSeconds": "15",
                            "HostLeaderElection__RenewIntervalSeconds": "5",
                            **({"AuthorityPipelineWork__MaxAttemptsBeforeDeadLetter": "1"} if case in RETRY_SCENARIOS else {}),
                            **({"AuthorityPipelineWork__LeaseDurationSeconds": "60"} if case == "retry-restart" else {}),
                        })

            with subprocess.Popen(browser_args, cwd=UI, start_new_session=True, env={
                **browser_env,
                ("LIVE_E2E_REVIEW_RETRY_EXCHANGE" if case in RETRY_SCENARIOS else "LIVE_E2E_WORKER_RECOVERY_EXCHANGE"): str(exchange),
            }) as browser:
                try:
                    kwargs = dict(exchange=exchange, sql=lambda query: sql(query, CATALOG), application=application,
                                  start_worker=start_worker, browser=browser, error=SetupError)
                    if case in RETRY_SCENARIOS:
                        exercise_review_retry(**kwargs, finish_process=finish_process, scenario=RETRY_SCENARIOS[case],
                                              api_application=api_application, restart_api=restart_api)
                    else:
                        recover(**kwargs)
                    status = browser.wait(timeout=stage.limit(85))
                    if status:
                        raise ProcessExit("the recovered review did not pass its browser checks", status)
                finally:
                    finish_process(browser)
        else:
            stage.command(browser_args, cwd=UI, timeout=STAGE_LIMITS[execution_stage], env=browser_env)
        stage.start("api-export-result" if api_only else "browser-result")
        try:
            verify_report(json.loads(report_path.read_text()), case)
        except (AttributeError, TypeError) as exc:
            raise ValueError("browser report has an invalid structure") from exc
        stage.pass_current()
    except (SetupError, OSError, ValueError, subprocess.TimeoutExpired) as exc:
        mark(stage.name, "failed")
        stage.retain_failure(exc)
        if case in ("approval", "sealed-export") and stage.name in ("browser-case", "browser-result"):
            retain_approval_failure(tmp)
        # TimeoutExpired may stringify arguments; print only the stage in that case.
        print("stage deadline exceeded" if isinstance(exc, subprocess.TimeoutExpired) else str(exc),
              file=sys.stderr)
        return 1
    finally:
        try:
            if api_process is not None:
                finish_process(api_process)
        finally:
            try:
                if container is not None:
                    remove_sql(container)
            finally:
                os.umask(old_umask)
    return 0


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--case", choices=CASES, default="approval", help="run one disposable journey")
    args = parser.parse_args()

    def terminate(_signum, _frame):
        raise SystemExit(143)

    signal.signal(signal.SIGTERM, terminate)
    try:
        with tempfile.TemporaryDirectory(prefix="archlucid-approval-audit-") as tmp:
            return run(Path(tmp), args.case)
    except (SetupError, OSError, subprocess.TimeoutExpired):
        mark("cleanup", "unverified")
        return 1


if __name__ == "__main__":
    sys.exit(main())
