// @vitest-environment node

import { readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { expect, it } from "vitest";
import { webVersion, webVersionFrom } from "./webVersion";

const here = path.dirname(fileURLToPath(import.meta.url));
const versionPath = path.resolve(here, "../../../../versions/web.json");

it("web_version_falls_back_when_the_variable_is_empty", () => {
  expect(webVersionFrom(undefined)).toBe("web-v0.0.0");
  expect(webVersionFrom("")).toBe("web-v0.0.0");
  expect(webVersionFrom("web-v1.2.3")).toBe("web-v1.2.3");
});

it("footer_version_matches_the_component_file", () => {
  const parsed = JSON.parse(readFileSync(versionPath, "utf8")) as { version: string };
  expect(webVersion()).toBe(`web-v${parsed.version}`);
  expect(import.meta.env.VITE_WEB_VERSION).toBe(`web-v${parsed.version}`);
});
