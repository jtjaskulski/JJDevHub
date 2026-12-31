// @vitest-environment node

import { readdirSync, readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { expect, it } from "vitest";
import { tokenHexes } from "@jjdevhub/theme";

const webDir = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const hexPattern = /#(?:[0-9a-fA-F]{8}|[0-9a-fA-F]{6}|[0-9a-fA-F]{4}|[0-9a-fA-F]{3})\b/g;
const palette = new Set(tokenHexes().map((hex) => hex.toLowerCase()));

function listFiles(dir: string): string[] {
  const files: string[] = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    if (
      entry.name === "node_modules" ||
      entry.name === "dist" ||
      entry.name === "coverage" ||
      entry.name === "e2e" ||
      entry.name === "test-results" ||
      entry.name === "playwright-report" ||
      entry.name === "blob-report"
    ) {
      continue;
    }
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      files.push(...listFiles(full));
      continue;
    }
    files.push(full);
  }
  return files;
}

function isTestFile(file: string): boolean {
  return file.endsWith(".test.ts") || file.endsWith(".test.tsx");
}

function isBinaryAsset(file: string): boolean {
  return /\.(png|webp|jpg|jpeg|ico|woff2?|gif)$/i.test(file);
}

it("styles_hexes_are_a_subset_of_tokens", () => {
  const text = readFileSync(path.join(webDir, "src/styles.css"), "utf8");
  const hexes = text.match(hexPattern) ?? [];
  for (const hex of hexes) {
    expect(palette.has(hex.toLowerCase())).toBe(true);
  }
});

it("web_source_has_no_hex_fetch_or_react_fc", () => {
  const fetchCall = "fetch" + "(";
  const reactFc = "React" + ".FC";
  const rawHtml = "dangerouslySetInner" + "HTML";
  let rawHtmlCount = 0;
  let rawHtmlFile = "";
  for (const file of listFiles(webDir)) {
    if (
      isTestFile(file) ||
      isBinaryAsset(file) ||
      file.endsWith(`${path.sep}styles.css`) ||
      file.endsWith(`${path.sep}playwright.config.ts`)
    ) {
      continue;
    }
    const text = readFileSync(file, "utf8");
    expect(text.match(hexPattern), file).toBeNull();
    if (!file.endsWith(".ts") && !file.endsWith(".tsx")) {
      continue;
    }
    expect(text.includes(fetchCall), file).toBe(false);
    expect(text.includes(reactFc), file).toBe(false);
    const found = text.split(rawHtml).length - 1;
    rawHtmlCount += found;
    if (found > 0) {
      rawHtmlFile = file;
    }
  }
  expect(rawHtmlCount).toBe(1);
  expect(rawHtmlFile.endsWith(`${path.sep}TrustedHtml.tsx`)).toBe(true);
});

it("web_has_a_single_css_file", () => {
  const css = listFiles(webDir).filter((file) => file.endsWith(".css"));
  expect(css.map((file) => path.basename(file))).toEqual(["styles.css"]);
  const importers = listFiles(webDir).filter((file) => {
    if (!file.endsWith(".ts") && !file.endsWith(".tsx")) {
      return false;
    }
    if (isTestFile(file)) {
      return false;
    }
    return readFileSync(file, "utf8").includes("styles.css");
  });
  expect(importers.map((file) => path.basename(file))).toEqual(["main.tsx"]);
});
