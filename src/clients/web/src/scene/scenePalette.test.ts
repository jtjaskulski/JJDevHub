import { expect, it } from "vitest";
import { tokens } from "@jjdevhub/theme";
import { scenePalette } from "./scenePalette";

it("scene_palette_reads_day_and_night_tokens", () => {
  const day = scenePalette("day");
  const night = scenePalette("night");
  expect(day.tone.accent).toBe(tokens.color.day.accent);
  expect(night.tone.pink).toBe(tokens.color.night.pink);
  expect(day.night).toBe(false);
  expect(night.night).toBe(true);
});

it("scene_palette_changes_the_light_between_day_and_night", () => {
  const day = scenePalette("day");
  const night = scenePalette("night");
  expect(day.skyTop).not.toBe(night.skyTop);
  expect(day.sea).not.toBe(night.sea);
  expect(day.wall.pink).not.toBe(night.wall.pink);
});
