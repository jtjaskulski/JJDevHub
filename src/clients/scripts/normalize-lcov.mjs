import { readFileSync, writeFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const repoRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../../..");
const lcovPath = path.join(repoRoot, "artifacts/coverage/lcov.info");
const text = readFileSync(lcovPath, "utf8");
const normalized = text.replace(/^SF:(.*)$/gm, (_line, filePath) => {
  return `SF:${filePath.replaceAll("\\", "/")}`;
});
writeFileSync(lcovPath, normalized);
const first = normalized.match(/^SF:(.*)$/m)?.[1] ?? "";
if (!first.startsWith("src/clients/")) {
  console.error(`SF nie zaczyna się od src/clients/: ${first}`);
  process.exit(1);
}
