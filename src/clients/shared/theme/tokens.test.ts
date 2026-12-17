import { readdirSync, readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { expect, it } from "vitest";
import { tokens } from "./tokens";

const themeDir = path.dirname(fileURLToPath(import.meta.url));
const clientsDir = path.resolve(themeDir, "../..");
const palette = ["#f3efe6", "#1a1814", "#9a3412"] as const;

function listClientFiles(dir: string): string[] {
  const files: string[] = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    if (entry.name === "node_modules" || entry.name === "dist") {
      continue;
    }
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      files.push(...listClientFiles(full));
      continue;
    }
    files.push(full);
  }
  return files;
}

function hasDarkKey(value: unknown): boolean {
  if (typeof value !== "object" || value === null) {
    return false;
  }
  for (const [key, child] of Object.entries(value)) {
    if (key === "dark" || hasDarkKey(child)) {
      return true;
    }
  }
  return false;
}

it("tokens_match_the_palette", () => {
  expect(tokens.color.canvas).toBe("#f3efe6");
  expect(tokens.color.ink).toBe("#1a1814");
  expect(tokens.color.accent).toBe("#9a3412");
  const canvasCount = JSON.stringify(tokens).split("#f3efe6").length - 1;
  expect(canvasCount).toBe(1);
});

it("tokens_name_the_inter_face", () => {
  expect(tokens.font.family).toBe("Inter");
});

it("tokens_keep_the_type_scale", () => {
  expect(tokens.font.size).toEqual({ sm: 14, md: 16, lg: 20, xl: 28 });
});

it("tokens_keep_a_four_pixel_scale", () => {
  expect(tokens.space).toEqual({
    xs: 4,
    sm: 8,
    md: 12,
    lg: 16,
    xl: 24,
    xxl: 32,
    xxxl: 48,
  });
  expect(tokens.radius).toBe(8);
  const pixels = [...Object.values(tokens.space), tokens.radius];
  for (const pixel of pixels) {
    expect(pixel % 4).toBe(0);
    expect(pixel).toBeGreaterThan(0);
  }
});

it("tokens_keep_duration_in_milliseconds", () => {
  expect(tokens.duration.fast).toBe(150);
  expect(tokens.duration.base).toBe(250);
  expect(Number.isInteger(tokens.duration.fast)).toBe(true);
  expect(Number.isInteger(tokens.duration.base)).toBe(true);
});

it("tokens_have_no_second_palette", () => {
  const hexes = JSON.stringify(tokens).match(/#[0-9a-fA-F]{6}/g);
  expect(hexes).toEqual([...palette]);
  expect(hasDarkKey(tokens)).toBe(false);
});

it("palette_hex_stays_in_the_theme_file", () => {
  const allowed = new Set([
    path.resolve(themeDir, "tokens.ts"),
    path.resolve(themeDir, "tokens.test.ts"),
  ]);
  for (const file of listClientFiles(clientsDir)) {
    if (allowed.has(path.resolve(file))) {
      continue;
    }
    const text = readFileSync(file, "utf8");
    for (const hex of palette) {
      expect(text.includes(hex), file).toBe(false);
    }
  }
});

it("clients_have_no_scss", () => {
  const scss = listClientFiles(clientsDir).filter((file) => file.endsWith(".scss"));
  expect(scss).toEqual([]);
});
