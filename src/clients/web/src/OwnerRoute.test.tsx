import { ApiProvider, clearQueries } from "@jjdevhub/api-client/ApiProvider";
import { cleanup, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, expect, it } from "vitest";
import { createMemoryRouter, RouterProvider } from "react-router";
import pl from "@jjdevhub/i18n/pl.json" with { type: "json" };
import { clearSession, refreshStorageKey } from "./auth/session";
import { OwnerRoute } from "./OwnerRoute";
import { routes } from "./routes";
import { installGateway } from "./stubGateway";

afterEach(() => {
  cleanup();
  clearSession();
  sessionStorage.clear();
  localStorage.clear();
});

beforeEach(() => {
  clearQueries();
  installGateway();
});

function renderAt(entry: string) {
  const router = createMemoryRouter(routes, { initialEntries: [entry] });
  render(
    <ApiProvider>
      <RouterProvider router={router} />
    </ApiProvider>,
  );
  return router;
}

function signIn(role: string) {
  sessionStorage.setItem(refreshStorageKey, "refresh-1");
  installGateway({ role });
}

it("student_is_sent_home_from_intranet", async () => {
  signIn("student");
  const router = renderAt("/intranet");
  await waitFor(() => {
    expect(router.state.location.pathname).toBe("/pl");
  });
});

it("guest_from_intranet_cv_goes_to_login_with_next", async () => {
  const router = renderAt("/intranet/cv");
  expect(await screen.findByRole("heading", { name: pl["nav.login"] })).toBeTruthy();
  expect(router.state.location.pathname).toBe("/login");
  expect(router.state.location.search).toBe(`?next=${encodeURIComponent("/intranet/cv")}`);
});

it("owner_stays_on_intranet_and_both_inboxes", async () => {
  signIn("owner");
  const home = renderAt("/intranet");
  expect(await screen.findByRole("heading", { name: pl["nav.intranet"] })).toBeTruthy();
  expect(home.state.location.pathname).toBe("/intranet");
  cleanup();
  const students = renderAt("/intranet/contact/students");
  expect(await screen.findByRole("heading", { name: pl["inbox.students.title"] })).toBeTruthy();
  expect(students.state.location.pathname).toBe("/intranet/contact/students");
  cleanup();
  const recruiters = renderAt("/intranet/contact/recruiters");
  expect(await screen.findByRole("heading", { name: pl["inbox.recruiters.title"] })).toBeTruthy();
  expect(recruiters.state.location.pathname).toBe("/intranet/contact/recruiters");
});

it("student_from_nested_intranet_goes_home", async () => {
  signIn("student");
  const notes = renderAt("/intranet/news");
  await waitFor(() => {
    expect(notes.state.location.pathname).toBe("/pl");
  });
  cleanup();
  const recruiters = renderAt("/intranet/contact/recruiters");
  await waitFor(() => {
    expect(recruiters.state.location.pathname).toBe("/pl");
  });
});

it("intranet_routes_sit_under_owner_route", () => {
  const intranet = routes[0]?.children?.find((route) => route.path === "/intranet");
  const children = intranet?.children ?? [];
  expect(children).toHaveLength(1);
  expect(children[0]?.element).toEqual(<OwnerRoute />);
  const screens = children[0]?.children ?? [];
  const paths = screens.map((route) => route.path ?? (route.index === true ? "" : "missing"));
  expect(paths).toContain("cv");
  expect(paths).toContain("news");
  expect(paths).toContain("courses");
  expect(paths).toContain("contact/students");
  expect(paths).toContain("contact/recruiters");
});
