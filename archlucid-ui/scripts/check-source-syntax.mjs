import { readFileSync } from "node:fs";
import ts from "typescript";

const paths = readFileSync(0, "utf8").split("\0").filter(Boolean);
let errors = 0;
for (const path of paths) {
  const source = ts.createSourceFile(path, readFileSync(path, "utf8"), ts.ScriptTarget.Latest);
  for (const diagnostic of source.parseDiagnostics) {
    const { line, character } = source.getLineAndCharacterOfPosition(diagnostic.start ?? 0);
    const text = ts.flattenDiagnosticMessageText(diagnostic.messageText, "\n");
    console.error(path + ":" + (line + 1) + ":" + (character + 1) + ": TS" + diagnostic.code + ": " + text);
    errors++;
  }
}

console.info("TypeScript syntax: " + paths.length + " changed file(s), " + errors + " error(s).");
process.exitCode = errors > 0 ? 1 : 0;
