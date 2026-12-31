// @vitest-environment node

import { readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { expect, it } from "vitest";
import { tokenHexes, tokens } from "@jjdevhub/theme";
import { themeStyle } from "./themeStyle";

const here = path.dirname(fileURLToPath(import.meta.url));

it("theme_style_copies_the_token_colors", () => {
  const source = readFileSync(path.join(here, "themeStyle.ts"), "utf8");
  expect(source.includes("#")).toBe(false);
  const hexes = themeStyle.match(/#[0-9a-fA-F]{6}/g);
  expect(hexes).toEqual(tokenHexes());
  expect(themeStyle).toContain(`"${tokens.font.family} Variable"`);
  expect(themeStyle).toContain(`"${tokens.font.family}"`);
  expect(themeStyle).toContain(`"${tokens.font.mono} Variable"`);
  expect(themeStyle).toContain(`${tokens.space.lg}px`);
  expect(themeStyle).toContain(`${tokens.radius}px`);
  expect(themeStyle).toContain("[data-theme=\"night\"]");
});
