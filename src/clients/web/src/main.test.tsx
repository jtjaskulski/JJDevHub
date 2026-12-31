import { waitFor } from "@testing-library/react";
import { expect, it } from "vitest";
import pl from "@jjdevhub/i18n/pl.json" with { type: "json" };
import { tokens } from "@jjdevhub/theme";
import { installGateway } from "./stubGateway";
import { webVersion } from "./webVersion";

it("main_paints_the_shell", async () => {
  installGateway();
  document.body.innerHTML = '<div id="root"></div>';
  window.history.pushState({}, "", "/pl");
  await import("./main");
  const style = document.head.querySelector("style");
  expect(style?.textContent).toContain(tokens.color.day.canvas);
  await waitFor(() => {
    expect(document.querySelector("header")).not.toBeNull();
  });
  expect(document.body.textContent).toContain(webVersion());
  expect(document.body.textContent).toContain(pl["nav.home"]);
});
