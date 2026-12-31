import { readdirSync, readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { expect, it } from "vitest";
import { tokenHexes, tokens } from "./tokens";

const themeDir = path.dirname(fileURLToPath(import.meta.url));
const clientsDir = path.resolve(themeDir, "../..");
const palette = tokenHexes();

function listClientFiles(dir: string): string[] {
  const files: string[] = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    if (entry.name === "node_modules" || entry.name === "dist" || entry.name === "coverage") {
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

it("tokens_match_the_day_palette", () => {
  expect(tokens.color.day.canvas).toBe("#ffffff");
  expect(tokens.color.day.ink).toBe("#0d0e14");
  expect(tokens.color.day.accent).toBe("#7a5cff");
  expect(tokens.color.day.pink).toBe("#ff2e7e");
  expect(tokens.color.day.orange).toBe("#ff8a3d");
});

it("tokens_match_the_night_palette", () => {
  expect(tokens.color.night.canvas).toBe("#0b0c12");
  expect(tokens.color.night.ink).toBe("#eceef3");
  expect(tokens.color.night.accent).toBe("#ad9bff");
  expect(tokens.color.night.pink).toBe("#ff7aa8");
  expect(tokens.color.night.orange).toBe("#ffa66b");
});

it("tokens_name_the_inter_face", () => {
  expect(tokens.font.family).toBe("Inter");
  expect(tokens.font.mono).toBe("JetBrains Mono");
});

it("tokens_keep_the_type_scale", () => {
  expect(tokens.font.size).toEqual({ sm: 16, md: 18, lg: 22, xl: 32, display: 56 });
  expect(tokens.font.weight.regular).toBe(400);
  for (const size of Object.values(tokens.font.size)) {
    expect(size).toBeGreaterThanOrEqual(16);
  }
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
  expect(tokens.radius).toBe(16);
  const pixels = [...Object.values(tokens.space), tokens.radius];
  for (const pixel of pixels) {
    expect(pixel % 4).toBe(0);
    expect(pixel).toBeGreaterThan(0);
  }
});

it("tokens_keep_duration_in_milliseconds", () => {
  expect(tokens.duration.fast).toBe(150);
  expect(tokens.duration.base).toBe(250);
  expect(tokens.duration.slow).toBe(400);
  expect(Number.isInteger(tokens.duration.fast)).toBe(true);
  expect(Number.isInteger(tokens.duration.base)).toBe(true);
  expect(Number.isInteger(tokens.duration.slow)).toBe(true);
});

it("tokens_keep_day_and_night_hexes", () => {
  const hexes = JSON.stringify(tokens).match(/#[0-9a-fA-F]{6}/g);
  expect(hexes).toEqual(palette);
  expect(new Set(palette).size).toBe(palette.length);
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
    if (/\.(png|webp|jpg|jpeg|ico|woff2?|gif)$/i.test(file)) {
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
