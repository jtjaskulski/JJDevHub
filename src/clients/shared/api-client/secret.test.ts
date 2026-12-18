import { readdirSync, readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { expect, it } from "vitest";

const clientsDir = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../..");

it("client_secret_is_absent_from_clients", () => {
  const needle = "client" + "_secret";
  for (const file of listFiles(clientsDir)) {
    const text = readFileSync(file, "utf8");
    expect(text.includes(needle), file).toBe(false);
  }
});

function listFiles(dir: string): string[] {
  const files: string[] = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    if (entry.name === "node_modules" || entry.name === "dist" || entry.name === "coverage") {
      continue;
    }

    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      files.push(...listFiles(full));
      continue;
    }

    if (entry.name.endsWith(".test.ts") || entry.name.endsWith(".test.tsx") || entry.name === "pnpm-lock.yaml") {
      continue;
    }

    if (!entry.name.endsWith(".ts") && !entry.name.endsWith(".tsx") && !entry.name.endsWith(".css") && !entry.name.endsWith(".json") && !entry.name.endsWith(".html") && !entry.name.endsWith(".mjs")) {
      continue;
    }

    files.push(full);
  }

  return files;
}
