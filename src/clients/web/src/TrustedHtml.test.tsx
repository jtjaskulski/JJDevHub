import { render } from "@testing-library/react";
import { expect, it } from "vitest";
import { TrustedHtml } from "./TrustedHtml";

it("trusted_html_strips_script", () => {
  const view = render(<TrustedHtml html={"<script>alert(1)</script><p>Akapit</p>"} />);
  expect(view.container.querySelector("script")).toBeNull();
  expect(view.container.querySelector("p")?.textContent).toBe("Akapit");
});

it("trusted_html_drops_javascript_uri_and_iframe", () => {
  const html = '<iframe src="https://evil.example"></iframe><a href="javascript:alert(1)">zle</a><a href="https://jjdevhub.com">ok</a>';
  const view = render(<TrustedHtml html={html} />);
  expect(view.container.querySelector("iframe")).toBeNull();
  expect(view.container.innerHTML.toLowerCase()).not.toContain("javascript:");
  expect(view.container.querySelector('a[href="https://jjdevhub.com"]')).not.toBeNull();
});
