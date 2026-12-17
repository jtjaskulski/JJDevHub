// @vitest-environment node

import { expect, it } from "vitest";
import { resolveLocale } from "./locale";

it("resolve_locale_accepts_only_pl_and_en", () => {
  expect(resolveLocale("pl")).toBe("pl");
  expect(resolveLocale("en")).toBe("en");
  expect(resolveLocale("de")).toBe("pl");
  expect(resolveLocale("EN")).toBe("pl");
  expect(resolveLocale("")).toBe("pl");
  expect(resolveLocale(undefined)).toBe("pl");
});
