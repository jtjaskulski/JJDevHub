import { ApiProvider } from "@jjdevhub/api-client/ApiProvider";
import { cleanup, render, screen } from "@testing-library/react";
import { afterEach, expect, it } from "vitest";
import { createMemoryRouter, RouterProvider } from "react-router";
import pl from "@jjdevhub/i18n/pl.json" with { type: "json" };
import { clearSession } from "./session";
import { routes } from "../routes";

afterEach(() => {
  cleanup();
  clearSession();
  sessionStorage.clear();
});

it("callback_shows_an_error_without_a_code", async () => {
  const router = createMemoryRouter(routes, { initialEntries: ["/callback"] });
  render(
    <ApiProvider>
      <RouterProvider router={router} />
    </ApiProvider>,
  );

  expect((await screen.findByRole("heading", { name: pl["auth.error"] })).textContent).toBe(pl["auth.error"]);
  expect(router.state.location.pathname).toBe("/callback");
});
