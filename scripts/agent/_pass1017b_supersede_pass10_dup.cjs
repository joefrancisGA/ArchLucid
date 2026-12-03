const fs = require("fs");
const p = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_3.md";
let t = fs.readFileSync(p, "utf8");
const needle = "- [ ] (candidate) `parseInfraDiagramsSubscriptionFilterFromSearch`";
const start = t.indexOf(needle);
const end = t.indexOf("2026-12-02 seed hunt (seed-only dry #55 pass-9):", start);
if (start < 0 || end < 0 || start > end) { console.log("already clean", start, end); process.exit(0); }
const rep = "- [x] (superseded) pass-10 `(candidate)` queue — **superseded 2026-12-03 seed hunt #57 (pass-11):** closed at zone header.\n\n";
fs.writeFileSync(p, t.slice(0, start) + rep + t.slice(end));
console.log("ok");
