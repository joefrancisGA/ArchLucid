#!/usr/bin/env bash
# Run the disposable SQL repository rehearsal only, with no actual Worker fixture.
set -euo pipefail
image='mcr.microsoft.com/mssql/server:2022-CU22-ubuntu-22.04'
digest='sha256:db9a8fe3098b7e8bbde41106bdc7caee942e97124e5fdb71b872ca208de3092d'
phase=image-pull
mark() { printf 'rehearsal-phase=%s\n' "$phase"; }
container=''
cleanup() {
  local status=$?
  if ((status != 0)); then
    printf 'rehearsal-failed-phase=%s exit=%d\n' "$phase" "$status" >&2
  fi
  if [[ -n "$container" ]]; then
    timeout 15s docker rm -f -v "$container" >/dev/null 2>&1 || true
  fi
}
trap cleanup EXIT
mark
timeout 180s docker pull "$image" >/dev/null
phase=image-validation
mark
manifest=$(docker image inspect --format '{{.Id}}{{range .RepoDigests}}{{println}}{{.}}{{end}}' "$image")
image_id=${manifest%%$'\n'*}
[[ "$image_id" =~ ^sha256:[[:xdigit:]]{64}$ ]]
grep -Eq "(^|@)$digest$" <<< "$manifest"
container="archlucid-restart-${GITHUB_RUN_ID}-${GITHUB_RUN_ATTEMPT}"
phase=container-start
mark
password="Aa1!$(openssl rand -hex 20)"
printf '::add-mask::%s\n' "$password"
MSSQL_SA_PASSWORD="$password" timeout 30s docker run -d --rm --name "$container" --publish 127.0.0.1::1433 \
  --env ACCEPT_EULA=Y --env MSSQL_PID=Developer --env MSSQL_MEMORY_LIMIT_MB=2048 --env MSSQL_SA_PASSWORD "$image_id" >/dev/null
export SQLCMDPASSWORD="$password"
sqlcmd() {
  timeout 40s docker exec -i --env SQLCMDPASSWORD "$container" /opt/mssql-tools18/bin/sqlcmd \
    -S localhost -U sa -C -b -I -l 3 -t 30 "$@"
}
phase=sql-readiness
mark
ready=false
ready_deadline=$((SECONDS + 120))
while ((SECONDS < ready_deadline)); do
  if sqlcmd -Q 'SET NOCOUNT ON; SELECT 1;' >/dev/null 2>&1; then
    ready=true
    break
  fi
  sleep 2
done
if [[ "$ready" != true ]]; then
  echo 'Disposable SQL Server did not become ready.' >&2
  exit 1
fi
phase=loopback-binding
mark
binding=$(docker port "$container" 1433/tcp)
[[ "$binding" =~ ^127\.0\.0\.1:([0-9]+)$ ]]
port=${BASH_REMATCH[1]}
catalog="ArchLucidRestartRehearsal$(python3 -c 'import uuid; print(uuid.uuid4().hex)')"
phase=catalog-create
mark
sqlcmd -Q "CREATE DATABASE [$catalog]"
for migration in 439_AnalysisStageRecovery 440_AnalysisStageRecoveryHistory 441_AnalysisStageCoverageReason; do
  phase="migration-$migration"
  mark
  sqlcmd -d "$catalog" < "ArchLucid.Persistence/Migrations/$migration.sql"
done
unset SQLCMDPASSWORD
phase=process-rehearsal
mark
ARCHLUCID_RESTART_REHEARSAL_SQL="Server=127.0.0.1,$port;Initial Catalog=$catalog;User ID=sa;Password=$password;Encrypt=True;TrustServerCertificate=True;Connect Timeout=8;Pooling=False" \
  timeout --kill-after=10s 130s dotnet run --configuration Release --no-build --no-restore \
    --project scripts/assurance/regression-evidence/worker-restart/SecureNowRestartRehearsal.csproj
phase=complete
mark
