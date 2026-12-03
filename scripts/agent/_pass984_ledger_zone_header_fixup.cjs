const fs = require("fs");
const ledger = "C:/archlucid/archlucid/docs/library/AL_BUG_HUNT_LEDGER_1.md";
let raw = fs.readFileSync(ledger, "utf8");
const useCrlf = raw.includes("\r\n");
let text = raw.replace(/\r\n/g, "\n");
const fixes = [
  ["## Zone: commit-output-integrity\n**Hunts:** 4 · **Bugs found:** 0 · **Consecutive dry hunts:** 3\n", "## Zone: commit-output-integrity\n**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2\n"],
  ["## Zone: alert-simulation\n**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2\n", "## Zone: alert-simulation\n**Hunts:** 4 · **Bugs found:** 0 · **Consecutive dry hunts:** 3\n"],
  ["## Zone: agent-runtime-safety\n**Hunts:** 2 · **Bugs found:** 0 · **Consecutive dry hunts:** 1\n", "## Zone: agent-runtime-safety\n**Hunts:** 3 · **Bugs found:** 0 · **Consecutive dry hunts:** 2\n"],
];
for (const [from, to] of fixes) {
  if (!text.includes(from)) throw new Error("missing block: " + from.slice(0, 60));
  text = text.replace(from, to);
}
if (useCrlf) text = text.replace(/\n/g, "\r\n");
fs.writeFileSync(ledger, text);
console.log("ok");
