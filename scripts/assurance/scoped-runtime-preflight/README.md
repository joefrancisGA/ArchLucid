# Scoped .NET test runtime preflight

A temporary project referencing built DLLs directly does not automatically inherit their runtime packages.
For example, a projection observer can swallow a missing MessagePack load as a best-effort telemetry failure,
making its event assertions look like a product regression.

Prefer the normal test project when it fits the environment. If a scoped harness is necessary, build it
with the repository's package versions. Then run its tests through the preflight and declare the managed
assemblies exercised by the selected paths.

```sh
python3 scripts/assurance/run_scoped_dotnet_tests.py /path/to/ScopedTests.dll \
  --require MessagePack \
  --filter 'FullyQualifiedName~SecureNowProjectionReuseObserverTests'
```

Only declare assemblies required by the selected path. The script loads those assemblies with the
scoped harness's runtime config and dependency manifest. A load failure stops before test discovery.
Fix the scoped project's references or use the normal test project. Do not count setup errors as
product failures. A successful preflight does not check undeclared dependencies, native libraries,
external services, or the behavior covered by the tests.
