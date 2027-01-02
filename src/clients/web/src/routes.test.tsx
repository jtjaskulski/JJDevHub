import { ApiProvider, clearQueries } from "@jjdevhub/api-client/ApiProvider";
import { cleanup, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { createMemoryRouter, type RouteObject, RouterProvider } from "react-router";
import en from "@jjdevhub/i18n/en.json" with { type: "json" };
import pl from "@jjdevhub/i18n/pl.json" with { type: "json" };
import { clearSession, refreshStorageKey } from "./auth/session";
import { routes } from "./routes";
import { installGateway } from "./stubGateway";
import { webVersion } from "./webVersion";

afterEach(() => {
  cleanup();
  clearSession();
  sessionStorage.clear();
  localStorage.clear();
  vi.unstubAllGlobals();
});

beforeEach(() => {
  clearQueries();
  installGateway();
});

function declaredPaths(): Array<string | undefined> {
  const children: RouteObject[] = routes[0]?.children ?? [];
  return children.map((route) => route.path);
}

function renderAt(entry: string) {
  const router = createMemoryRouter(routes, { initialEntries: [entry] });
  render(
    <ApiProvider>
      <RouterProvider router={router} />
    </ApiProvider>,
  );
  return router;
}

const screens: Array<[string, string]> = [
  ["/intranet", pl["nav.intranet"]],
  ["/intranet/cv", pl["nav.cv"]],
  ["/intranet/news", pl["nav.notes"]],
  ["/intranet/courses", pl["nav.courses"]],
  ["/intranet/contact/students", pl["inbox.students.title"]],
  ["/intranet/contact/recruiters", pl["inbox.recruiters.title"]],
];

function signInOwner() {
  sessionStorage.setItem(refreshStorageKey, "refresh-1");
  installGateway({ role: "owner" });
}

it("unknown_lang_redirects_to_pl", async () => {
  const router = renderAt("/de/courses");
  expect(await screen.findByRole("heading", { name: pl["home.heroFallback"] })).toBeTruthy();
  expect(router.state.location.pathname).toBe("/pl");
});

it("footer_shows_baked_web_version", async () => {
  renderAt("/login");
  const footer = await screen.findByRole("contentinfo");
  const text = footer.textContent ?? "";
  const labelAt = text.indexOf(pl["footer.versionLabel"]);
  const versionAt = text.indexOf(webVersion());
  expect(labelAt).toBeGreaterThanOrEqual(0);
  expect(versionAt).toBeGreaterThan(labelAt);
});

it("menu_marks_the_current_page_and_closes_on_escape", async () => {
  renderAt("/pl/courses");
  const toggle = await screen.findByRole("button", { name: pl["nav.menu"] });
  const menu = within(screen.getByRole("navigation", { name: pl["nav.menu"] }));
  expect(menu.getByRole("link", { name: pl["nav.courses"] }).getAttribute("aria-current")).toBe("page");
  expect(menu.getByRole("link", { name: pl["nav.cv"] }).getAttribute("aria-current")).toBeNull();
  fireEvent.click(toggle);
  expect(toggle.getAttribute("aria-expanded")).toBe("true");
  fireEvent.keyDown(toggle, { key: "Escape" });
  expect(toggle.getAttribute("aria-expanded")).toBe("false");
});

it("menu_closes_after_changing_the_page", async () => {
  renderAt("/pl/courses");
  const toggle = await screen.findByRole("button", { name: pl["nav.menu"] });
  fireEvent.click(toggle);
  fireEvent.click(within(screen.getByRole("navigation", { name: pl["nav.menu"] })).getByRole("link", { name: pl["nav.notes"] }));
  await waitFor(() => {
    expect(toggle.getAttribute("aria-expanded")).toBe("false");
  });
});

it("lang_switch_replaces_only_the_first_segment", async () => {
  const router = renderAt("/pl/courses");
  fireEvent.click(await screen.findByRole("button", { name: en["lang.en"] }));
  await waitFor(() => {
    expect(router.state.location.pathname).toBe("/en/courses");
  });
});

it("lang_switch_keeps_the_nested_path", async () => {
  const router = renderAt("/pl/courses/dotnet/intro");
  fireEvent.click(await screen.findByRole("button", { name: en["lang.en"] }));
  await waitFor(() => {
    expect(router.state.location.pathname).toBe("/en/courses/dotnet/intro");
  });
});

it("lang_switch_is_absent_off_the_public_page", async () => {
  const login = renderAt("/login");
  await screen.findByRole("heading", { name: pl["nav.login"] });
  expect(screen.queryByRole("button", { name: en["lang.en"] })).toBeNull();
  expect(screen.queryByRole("button", { name: pl["lang.pl"] })).toBeNull();
  expect(login.state.location.pathname).toBe("/login");
  cleanup();
  signInOwner();
  const intranet = renderAt("/intranet");
  await screen.findByRole("heading", { name: pl["nav.intranet"] });
  expect(screen.queryByRole("button", { name: en["lang.en"] })).toBeNull();
  expect(screen.queryByRole("button", { name: pl["lang.pl"] })).toBeNull();
  expect(intranet.state.location.pathname).toBe("/intranet");
});

it("login_stays_outside_the_locale", async () => {
  const router = renderAt("/login");
  expect((await screen.findByRole("heading", { name: pl["nav.login"] })).textContent).toBe(pl["nav.login"]);
  expect(screen.getByLabelText(pl["auth.password"])).toBeTruthy();
  expect(router.state.location.pathname).toBe("/login");
});

it("register_stays_outside_the_locale", async () => {
  const router = renderAt("/register");
  expect((await screen.findByRole("heading", { name: pl["nav.register"] })).textContent).toBe(pl["nav.register"]);
  expect(router.state.location.pathname).toBe("/register");
});

it("logout_clears_the_session", async () => {
  sessionStorage.setItem(refreshStorageKey, "refresh-1");
  installGateway({ role: "owner" });
  const router = renderAt("/intranet");
  fireEvent.click(await screen.findByRole("button", { name: pl["nav.logout"] }));
  await waitFor(() => {
    expect(sessionStorage.getItem(refreshStorageKey)).toBeNull();
  });
  expect(screen.queryByRole("button", { name: pl["nav.logout"] })).toBeNull();
  expect(router.state.location.pathname).toBe("/pl");
});

it("intranet_stays_outside_the_locale", async () => {
  signInOwner();
  const router = renderAt("/intranet");
  expect((await screen.findByRole("heading", { name: pl["nav.intranet"] })).textContent).toBe(pl["nav.intranet"]);
  expect(router.state.location.pathname).toBe("/intranet");
});

it("locale_routes_are_declared_after_the_fixed_ones", () => {
  const paths = declaredPaths();
  const lang = paths.indexOf("/:lang");
  expect(paths.indexOf("/login")).toBeLessThan(lang);
  expect(paths.indexOf("/register")).toBeLessThan(lang);
  expect(paths.indexOf("/callback")).toBeLessThan(lang);
  expect(paths.indexOf("/intranet")).toBeLessThan(lang);
  expect(paths.indexOf("/")).toBeGreaterThan(lang);
  expect(paths.indexOf("*")).toBeGreaterThan(lang);
});

it("root_and_unknown_segment_land_on_pl", async () => {
  const root = renderAt("/");
  await screen.findByRole("heading", { name: pl["home.heroFallback"] });
  expect(root.state.location.pathname).toBe("/pl");
  cleanup();
  const unknown = renderAt("/xx");
  await screen.findByRole("heading", { name: pl["home.heroFallback"] });
  expect(unknown.state.location.pathname).toBe("/pl");
});

it("unknown_tail_stays_on_the_locale", async () => {
  const english = renderAt("/en/missing");
  expect((await screen.findByRole("heading", { name: en["error.notFound"] })).textContent).toBe(en["error.notFound"]);
  expect(english.state.location.pathname).toBe("/en/missing");
  cleanup();
  signInOwner();
  const intranet = renderAt("/intranet/missing");
  expect((await screen.findByRole("heading", { name: pl["error.notFound"] })).textContent).toBe(pl["error.notFound"]);
  expect(intranet.state.location.pathname).toBe("/intranet/missing");
});

it("dictionary_routes_render_the_shell", async () => {
  signInOwner();
  for (const [entry, title] of screens) {
    cleanup();
    const router = renderAt(entry);
    const heading = await screen.findByRole("heading", { name: title });
    expect(heading.textContent).toBe(title);
    expect(screen.getAllByRole("navigation").length).toBeGreaterThan(0);
    expect(screen.getByRole("contentinfo").textContent).toContain(webVersion());
    expect(router.state.location.pathname).toBe(entry);
  }
});
