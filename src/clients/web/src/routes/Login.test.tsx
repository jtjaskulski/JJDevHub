import { ApiProvider } from "@jjdevhub/api-client/ApiProvider";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, expect, it, vi } from "vitest";
import { createMemoryRouter, RouterProvider } from "react-router";
import pl from "@jjdevhub/i18n/pl.json" with { type: "json" };
import { clearSession } from "../auth/session";
import { routes } from "./index";

afterEach(() => {
  cleanup();
  clearSession();
  sessionStorage.clear();
  localStorage.clear();
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

it("password_is_not_placed_in_the_query", async () => {
  const password = "not-a-real-password";
  const submit = vi.spyOn(HTMLFormElement.prototype, "submit").mockImplementation(() => undefined);
  const router = createMemoryRouter(routes, { initialEntries: ["/login"] });
  render(
    <ApiProvider>
      <RouterProvider router={router} />
    </ApiProvider>,
  );
  fireEvent.change(await screen.findByLabelText(pl["auth.email"]), { target: { value: "owner@example.com" } });
  fireEvent.change(screen.getByLabelText(pl["auth.password"]), { target: { value: password } });
  fireEvent.click(screen.getByRole("button", { name: pl["auth.submitLogin"] }));

  await waitFor(() => {
    expect(submit).toHaveBeenCalled();
  });
  const form = submit.mock.instances[0];
  expect(form).toBeInstanceOf(HTMLFormElement);
  if (!(form instanceof HTMLFormElement)) {
    return;
  }

  expect(form.action.includes("/identity/account/login")).toBe(true);
  expect(form.action.includes(password)).toBe(false);
  expect(router.state.location.search.includes(password)).toBe(false);
  expect(window.location.search.includes(password)).toBe(false);
  const posted = new FormData(form);
  expect(posted.get("password")).toBe(password);
  expect(String(posted.get("returnUrl") ?? "").startsWith("/connect/authorize")).toBe(true);
});
