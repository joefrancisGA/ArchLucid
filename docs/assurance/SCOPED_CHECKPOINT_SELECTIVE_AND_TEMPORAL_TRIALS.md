# Scoped checkpoint, selective change and temporal trials

These are synthetic, deterministic regressions and do not claim production-worker verification.

- FND-124 exercises separate processes against a durable SQLite checkpoint. An exact replay is a no-op, a conflicting replay and sequence gap are rejected, and a partially rejected batch cannot lose the next observation.
- FND-125 makes a previously absent dependency available by delivering one scoped change, without a new full collection. The independent recorded snapshots show a 0 to 12 increase and one new material exposure. A second unrelated exposure stays outside the incremental path checks.
- The temporal trial tests a three-edge chain. The edges are individually supported but never supported at one shared instant. Incomplete delivery stays unknown, complete delivery does not verify the path, and the timeless-union negative control produces the expected false verification.

Run `python3 -m unittest discover -s scripts/ci/tests -p test_restart_selective_and_temporal_assurance.py`. No pinned fixtures or CI workflows change.
