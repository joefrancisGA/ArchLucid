# FND-011 test-host startup trial

Compare the four current FND-011 HTTP workflow groups with one test process without altering their test filters. The harness detects skipped and failed cases, requires at least one passing case from each expected class, and compares the exact test case multisets from both runs. Build the API tests once. On a **disposable SQL test environment**, run both orders:

```sh
python3 scripts/ci/benchmark_fnd011_test_host_startup.py --disposable-sql --order four-first
python3 scripts/ci/benchmark_fnd011_test_host_startup.py --disposable-sql --order one-first
```

A controller-only proof measured the four classes in the first workflow group as four separate processes versus a joined invocation. The retained Release test host was based on `db2c1a81`.

| Order | Four processes | One process | Exact passed cases in each |
| --- | ---: | ---: | ---: |
| Four first | 13.710 s | 1.391 s | 24 |
| One first | 5.189 s | 1.426 s | 24 |

The 24 cases cover projection (11), HTTP boundary (4), exchange (8), and seeded tenant isolation (1). Results include local framework and process overhead. They do not establish SQL runtime, fixture interaction, hosted CI savings, or a reason to change the workflow without the disposable SQL trial.
