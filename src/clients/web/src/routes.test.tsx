import { ApiProvider } from "@jjdevhub/api-client/ApiProvider";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, expect, it, vi } from "vitest";
import { createMemoryRouter, type RouteObject, RouterProvider } from "react-router";
import en from "@jjdevhub/i18n/en.json" with { type: "json" };
import pl from "@jjdevhub/i18n/pl.json" with { type: "json" };
import { clearSession, refreshStorageKey } from "./auth/session";
import { routes } from "./routes";

afterEach(() => {
  cleanup();
  clearSession();
  sessionStorage.clear();
  localStorage.clear();
  vi.unstubAllGlobals();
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
  ["/pl", "nav.home"],
  ["/en", "nav.home"],
  ["/pl/cv", "nav.cv"],
  ["/en/technologies/csharp", "/:lang/technologies/:slug"],
  ["/pl/courses", "nav.courses"],
  ["/pl/courses/dotnet", "/:lang/courses/:slug"],
  ["/pl/courses/dotnet/intro", "/:lang/courses/:slug/:lesson"],
  ["/pl/notes", "nav.notes"],
  ["/pl/notes/hello", "/:lang/notes/:slug"],
  ["/pl/contact", "contact.recruiter.title"],
  ["/pl/student/contact", "contact.student.title"],
  ["/intranet", "nav.intranet"],
  ["/intranet/cv", "nav.cv"],
  ["/intranet/news", "nav.notes"],
  ["/intranet/courses", "nav.courses"],
  ["/intranet/contact/students", "inbox.students.title"],
  ["/intranet/contact/recruiters", "inbox.recruiters.title"],
];

it("unknown_lang_redirects_to_pl", async () => {
  const router = renderAt("/de/courses");
  expect((await screen.findByRole("heading", { name: "nav.home" })).textContent).toBe("nav.home");
  expect(router.state.location.pathname).toBe("/pl");
});

it("footer_shows_baked_web_version", async () => {
  renderAt("/pl");
  const footer = await screen.findByRole("contentinfo");
  const text = footer.textContent ?? "";
  const labelAt = text.indexOf(pl["footer.versionLabel"]);
  const versionAt = text.indexOf("web-v0.0.0");
  expect(labelAt).toBeGreaterThanOrEqual(0);
  expect(versionAt).toBeGreaterThan(labelAt);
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
  const intranet = renderAt("/intranet");
  await screen.findByRole("heading", { name: "nav.intranet" });
  expect(screen.queryByRole("button")).toBeNull();
  expect(intranet.state.location.pathname).toBe("/intranet");
});

it("login_stays_outside_the_locale", async () => {
  const router = renderAt("/login");
  expect((await screen.findByRole("heading", { name: pl["nav.login"] })).textContent).toBe(pl["nav.login"]);
  expect(screen.queryByLabelText(pl["auth.password"])).toBeNull();
  expect(router.state.location.pathname).toBe("/login");
});

it("register_stays_outside_the_locale", async () => {
  const router = renderAt("/register");
  expect((await screen.findByRole("heading", { name: pl["nav.register"] })).textContent).toBe(pl["nav.register"]);
  expect(router.state.location.pathname).toBe("/register");
});

it("logout_clears_the_session", async () => {
  sessionStorage.setItem(refreshStorageKey, "refresh-1");
  vi.stubGlobal("fetch", async (input: RequestInfo | URL) => {
    const url = input instanceof Request ? input.url : input.toString();
    if (url.includes("openid-configuration")) {
      return new Response(JSON.stringify({ issuer: "http://127.0.0.1:8080" }), {
        status: 200,
        headers: { "content-type": "application/json" },
      });
    }

    return new Response(JSON.stringify({ access_token: "access-1", refresh_token: "refresh-2" }), {
      status: 200,
      headers: { "content-type": "application/json" },
    });
  });
  const router = renderAt("/intranet");
  fireEvent.click(await screen.findByRole("button", { name: pl["nav.logout"] }));
  await waitFor(() => {
    expect(sessionStorage.getItem(refreshStorageKey)).toBeNull();
  });
  expect(screen.queryByRole("button", { name: pl["nav.logout"] })).toBeNull();
  expect(router.state.location.pathname).toBe("/pl");
});

it("intranet_stays_outside_the_locale", async () => {
  const router = renderAt("/intranet");
  expect((await screen.findByRole("heading", { name: "nav.intranet" })).textContent).toBe("nav.intranet");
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
  await screen.findByRole("heading", { name: "nav.home" });
  expect(root.state.location.pathname).toBe("/pl");
  cleanup();
  const unknown = renderAt("/xx");
  await screen.findByRole("heading", { name: "nav.home" });
  expect(unknown.state.location.pathname).toBe("/pl");
});

it("unknown_tail_stays_on_the_locale", async () => {
  const english = renderAt("/en/missing");
  expect((await screen.findByRole("heading", { name: "error.notFound" })).textContent).toBe("error.notFound");
  expect(english.state.location.pathname).toBe("/en/missing");
  cleanup();
  const intranet = renderAt("/intranet/missing");
  expect((await screen.findByRole("heading", { name: "error.notFound" })).textContent).toBe("error.notFound");
  expect(intranet.state.location.pathname).toBe("/intranet/missing");
});

it("dictionary_routes_render_the_shell", async () => {
  for (const [entry, title] of screens) {
    cleanup();
    const router = renderAt(entry);
    const heading = await screen.findByRole("heading", { name: title });
    expect(heading.textContent).toBe(title);
    expect(screen.getByRole("navigation")).toBeTruthy();
    expect(screen.getByRole("contentinfo").textContent).toContain("web-v0.0.0");
    expect(router.state.location.pathname).toBe(entry);
  }
});
