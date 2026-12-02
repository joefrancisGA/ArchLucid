/**
 * TB-693 — Run Lighthouse CI against a mock-backed production standalone server.
 * Reuses `e2e/start-e2e-with-mock.ts` (deterministic loopback API + Next standalone).
 */
import { spawn } from "node:child_process";
import { existsSync } from "node:fs";
import http from "node:http";
import path from "node:path";
import { setTimeout as delay } from "node:timers/promises";
import { fileURLToPath } from "node:url";

const scriptDir = path.dirname(fileURLToPath(import.meta.url));
const uiRoot = path.resolve(scriptDir, "..");

const port = process.env.MOCK_E2E_PORT ?? process.env.PORT ?? "3000";
const baseUrl = `http://127.0.0.1:${port}`;

function runCommand(command, args, options = {}) {
  return new Promise((resolve, reject) => {
    const child = spawn(command, args, {
      cwd: uiRoot,
      stdio: "inherit",
      shell: process.platform === "win32",
      ...options,
    });

    child.on("error", reject);
    child.on("exit", (code) => {
      if (code === 0) {
        resolve();
        return;
      }

      reject(new Error(`${command} ${args.join(" ")} exited with code ${code ?? "null"}`));
    });
  });
}

function readHttpStatus(url, signal) {
  return new Promise((resolve, reject) => {
    const request = http.get(url, { signal }, (response) => {
      resolve(response.statusCode);
      response.destroy();
    });

    request.once("error", reject);
  });
}

export async function waitForHttpOk(url, timeoutMs = 180_000, retryDelayMs = 1_000) {
  const deadline = AbortSignal.timeout(timeoutMs);
  let lastStatus;

  while (!deadline.aborted) {
    const attempt = AbortSignal.any([deadline, AbortSignal.timeout(5_000)]);

    try {
      lastStatus = await readHttpStatus(url, attempt);

      if (lastStatus >= 200 && lastStatus < 300) {
        return;
      }
    } catch (error) {
      // Connection failures and stalled requests are normal until the mock server is ready.
      // However, non-transient failures (invalid URL/args/unsupported protocol) should surface
      // immediately to avoid a misleading "Timed out waiting..." error.
      const code = error && typeof error === "object" && "code" in error ? error.code : undefined;
      const nonRetryableCodes = new Set([
        "ERR_INVALID_URL",
        "ERR_UNESCAPED_CHARACTERS",
        "ERR_INVALID_ARG_TYPE",
        "ERR_INVALID_ARG_VALUE",
        "ERR_UNSUPPORTED_PROTOCOL",
      ]);

      if (error instanceof TypeError || (typeof code === "string" && nonRetryableCodes.has(code))) {
        throw error;
      }
    }

    try {
      await delay(retryDelayMs, undefined, { signal: deadline });
    } catch (error) {
      if (!deadline.aborted) {
        throw error;
      }
    }
  }

  const detail = lastStatus === undefined ? "" : ` (last HTTP status: ${lastStatus})`;
  throw new Error(`Timed out waiting for ${url}${detail}`);
}

function startMockServer() {
  const standaloneServer = path.join(uiRoot, ".next", "standalone", "server.js");

  if (!existsSync(standaloneServer)) {
    throw new Error(`Missing ${standaloneServer}. Run "npm run build" in archlucid-ui first.`);
  }

  const child = spawn(
    "npx",
    ["tsx", "--tsconfig", "e2e/tsconfig.json", "e2e/start-e2e-with-mock.ts"],
    {
      cwd: uiRoot,
      stdio: "inherit",
      shell: process.platform === "win32",
      env: {
        ...process.env,
        MOCK_E2E_SKIP_NEXT_BUILD: "1",
        PORT: port,
        MOCK_E2E_PORT: port,
        NEXT_PUBLIC_DEMO_MODE: process.env.NEXT_PUBLIC_DEMO_MODE ?? "true",
        NEXT_PUBLIC_DEMO_STATIC_OPERATOR: process.env.NEXT_PUBLIC_DEMO_STATIC_OPERATOR ?? "true",
        NEXT_PUBLIC_SUPPRESS_ONBOARDING_TOUR: process.env.NEXT_PUBLIC_SUPPRESS_ONBOARDING_TOUR ?? "1",
        NEXT_PUBLIC_CTO_DEMO_NAV_EXPANDED: process.env.NEXT_PUBLIC_CTO_DEMO_NAV_EXPANDED ?? "true",
        NEXT_PUBLIC_E2E_ALLOW_DEMO_BLOCKED_ROUTES:
          process.env.NEXT_PUBLIC_E2E_ALLOW_DEMO_BLOCKED_ROUTES ?? "1",
      },
    },
  );

  return child;
}

async function main() {
  const skipBuild = process.env.MOCK_E2E_SKIP_NEXT_BUILD === "1";

  if (!skipBuild) {
    await runCommand("npm", ["run", "build"]);
  }

  const server = startMockServer();

  const stopServer = () => {
    if (!server.killed) {
      server.kill("SIGTERM");
    }
  };

  process.on("SIGINT", () => {
    stopServer();
    process.exit(1);
  });

  process.on("SIGTERM", () => {
    stopServer();
    process.exit(1);
  });

  try {
    await waitForHttpOk(`${baseUrl}/welcome`);
    await runCommand("npx", ["lhci", "autorun", "--config=./lighthouserc.cjs"]);
  }
  finally {
    stopServer();
  }
}

if (process.argv[1] !== undefined && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main().catch((error) => {
    console.error(error);
    process.exit(1);
  });
}
