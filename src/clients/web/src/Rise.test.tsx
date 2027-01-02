import { render, screen } from "@testing-library/react";
import { afterEach, expect, it, vi } from "vitest";
import { Rise } from "./Rise";

afterEach(() => {
  vi.unstubAllGlobals();
});

it("rise_shows_text_when_motion_is_reduced", () => {
  vi.stubGlobal("matchMedia", (query: string) => ({
    matches: query.includes("prefers-reduced-motion"),
    media: query,
    addEventListener: () => undefined,
    removeEventListener: () => undefined,
  }));
  render(
    <Rise>
      <h1>Tytuł</h1>
    </Rise>,
  );
  expect(screen.getByRole("heading", { name: "Tytuł" })).toBeTruthy();
});
