// @vitest-environment node

import { expect, it } from "vitest";
import en from "./en.json" with { type: "json" };
import pl from "./pl.json" with { type: "json" };
import { translate } from "./translate";

it("translate_reads_the_active_catalog", () => {
  expect(translate("pl", "footer.versionLabel")).toBe(pl["footer.versionLabel"]);
  expect(translate("en", "footer.versionLabel")).toBe(en["footer.versionLabel"]);
  expect(translate("pl", "footer.versionLabel")).not.toBe(translate("en", "footer.versionLabel"));
  expect(translate("pl", "missing.key")).toBe("missing.key");
});
