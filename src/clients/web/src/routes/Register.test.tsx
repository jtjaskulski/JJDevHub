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
});

it("password_is_not_placed_in_the_query", async () => {
  const password = "not-a-real-password";
  const calls: { url: string; body: string }[] = [];
  vi.stubGlobal("fetch", async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = input instanceof Request ? input.url : input.toString();
    const body = input instanceof Request ? await input.text() : bodyText(init?.body);
    calls.push({ url, body });
    if (url.includes("/identity/registrations/")) {
      return json({ registrationId: "00000000-0000-7000-8000-000000000001", state: "Completed" }, 200);
    }

    return json({ registrationId: "00000000-0000-7000-8000-000000000001" }, 202);
  });

  const router = createMemoryRouter(routes, { initialEntries: ["/register"] });
  render(
    <ApiProvider>
      <RouterProvider router={router} />
    </ApiProvider>,
  );
  fireEvent.change(await screen.findByLabelText(pl["auth.email"]), { target: { value: "student@example.com" } });
  fireEvent.change(screen.getByLabelText(pl["auth.password"]), { target: { value: password } });
  fireEvent.change(screen.getByLabelText(pl["auth.invite"]), { target: { value: "invite-code" } });
  fireEvent.click(screen.getByRole("button", { name: pl["auth.submitRegister"] }));

  await waitFor(() => {
    expect(calls.some((call) => call.url.includes("/identity/register"))).toBe(true);
  });
  const registerCall = calls.find((call) => call.url.includes("/identity/register"));
  expect(router.state.location.search.includes(password)).toBe(false);
  expect(window.location.search.includes(password)).toBe(false);
  expect(registerCall?.url.includes(password)).toBe(false);
  expect(registerCall?.body.includes(password)).toBe(true);
  for (const call of calls) {
    expect(call.url.includes(password)).toBe(false);
  }
  await waitFor(() => {
    expect(router.state.location.pathname).toBe("/login");
  });
  expect(router.state.location.search.includes(password)).toBe(false);
});

function json(body: unknown, status: number): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "content-type": "application/json" },
  });
}

function bodyText(body: BodyInit | null | undefined): string {
  if (typeof body === "string") {
    return body;
  }

  if (body instanceof URLSearchParams) {
    return body.toString();
  }

  return "";
}
