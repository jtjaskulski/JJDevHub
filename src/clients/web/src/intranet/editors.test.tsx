import { ApiProvider, clearQueries } from "@jjdevhub/api-client/ApiProvider";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { createMemoryRouter, RouterProvider } from "react-router";
import pl from "@jjdevhub/i18n/pl.json" with { type: "json" };
import { clearSession, refreshStorageKey } from "../auth/session";
import { routes } from "../routes";
import { calls, installGateway, json } from "../stubGateway";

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

function renderAt(entry: string) {
  const router = createMemoryRouter(routes, { initialEntries: [entry] });
  render(
    <ApiProvider>
      <RouterProvider router={router} />
    </ApiProvider>,
  );
  return router;
}

function signInOwner(routesForRole?: Parameters<typeof installGateway>[0]) {
  sessionStorage.setItem(refreshStorageKey, "refresh-1");
  installGateway({ role: "owner", routes: routesForRole?.routes });
}

function article(bodyPl: string, etag: string) {
  return new Response(
    JSON.stringify({
      slug: "hello",
      title: "Witaj",
      html: "<p>Tresc</p>",
      visibility: "public",
      titlePl: "Witaj",
      titleEn: "Hello",
      bodyPl,
      bodyEn: "Body",
    }),
    { status: 200, headers: { "content-type": "application/json", ETag: etag } },
  );
}

function puts() {
  return calls.filter((call) => call.method === "PUT" && call.url === "/news/articles/hello");
}

it("save_sends_if_match", async () => {
  signInOwner({
    routes: (url, request) => {
      if (url.pathname === "/news/articles/hello" && request.method === "GET") {
        return article("Tresc", "\"v1\"");
      }
      if (url.pathname === "/news/articles/hello" && request.method === "PUT") {
        return new Response(null, { status: 204, headers: { ETag: "\"v2\"" } });
      }
      return null;
    },
  });
  renderAt("/intranet/news/hello");
  fireEvent.click(await screen.findByRole("button", { name: pl["editor.save"] }));
  await waitFor(() => {
    expect(puts()).toHaveLength(1);
  });
  expect(puts()[0]?.ifMatch).toBe("\"v1\"");
});

it("conflict_412_keeps_the_field_and_skips_another_put", async () => {
  signInOwner({
    routes: (url, request) => {
      if (url.pathname === "/news/articles/hello" && request.method === "GET") {
        return article("Tresc", "\"v1\"");
      }
      if (url.pathname === "/news/articles/hello" && request.method === "PUT") {
        return json({ title: "conflict" }, 412);
      }
      return null;
    },
  });
  renderAt("/intranet/news/hello");
  const field = await screen.findByRole("textbox", { name: pl["lang.pl"] });
  fireEvent.change(field, { target: { value: "Nowa tresc" } });
  fireEvent.click(screen.getByRole("button", { name: pl["editor.save"] }));
  expect(await screen.findByText(pl["editor.conflict"])).toBeTruthy();
  expect(screen.getByRole("button", { name: pl["editor.reload"] })).toBeTruthy();
  expect(screen.getByRole("textbox", { name: pl["lang.pl"] })).toHaveProperty("value", "Nowa tresc");
  fireEvent.click(screen.getByRole("button", { name: pl["editor.save"] }));
  expect(puts()).toHaveLength(1);
});

it("conflict_409_keeps_the_note_field", async () => {
  signInOwner({
    routes: (url, request) => {
      if (url.pathname === "/news/articles/hello" && request.method === "GET") {
        return article("Tresc", "\"v1\"");
      }
      if (url.pathname === "/news/articles/hello" && request.method === "PUT") {
        return json({ title: "conflict" }, 409);
      }
      return null;
    },
  });
  renderAt("/intranet/news/hello");
  const field = await screen.findByRole("textbox", { name: pl["lang.pl"] });
  fireEvent.change(field, { target: { value: "Nowa tresc" } });
  fireEvent.click(screen.getByRole("button", { name: pl["editor.save"] }));
  expect(await screen.findByText(pl["editor.conflict"])).toBeTruthy();
  expect(screen.getByRole("textbox", { name: pl["lang.pl"] })).toHaveProperty("value", "Nowa tresc");
});

it("reload_replaces_the_field_and_the_next_save_uses_the_new_etag", async () => {
  let reads = 0;
  signInOwner({
    routes: (url, request) => {
      if (url.pathname === "/news/articles/hello" && request.method === "GET") {
        reads += 1;
        if (reads === 1) {
          return article("Tresc", "\"v1\"");
        }
        return article("Z serwera", "\"v2\"");
      }
      if (url.pathname === "/news/articles/hello" && request.method === "PUT") {
        if (request.headers.get("If-Match") === "\"v1\"") {
          return json({ title: "conflict" }, 412);
        }
        return new Response(null, { status: 204, headers: { ETag: "\"v3\"" } });
      }
      return null;
    },
  });
  renderAt("/intranet/news/hello");
  const field = await screen.findByRole("textbox", { name: pl["lang.pl"] });
  fireEvent.change(field, { target: { value: "Nowa tresc" } });
  fireEvent.click(screen.getByRole("button", { name: pl["editor.save"] }));
  fireEvent.click(await screen.findByRole("button", { name: pl["editor.reload"] }));
  await waitFor(() => {
    expect(screen.getByRole("textbox", { name: pl["lang.pl"] })).toHaveProperty("value", "Z serwera");
  });
  expect(screen.queryByText(pl["editor.conflict"])).toBeNull();
  fireEvent.click(screen.getByRole("button", { name: pl["editor.save"] }));
  await waitFor(() => {
    expect(puts()).toHaveLength(2);
  });
  expect(puts()[1]?.ifMatch).toBe("\"v2\"");
});

it("missing_if_match_shows_load_and_keeps_the_field", async () => {
  signInOwner({
    routes: (url, request) => {
      if (url.pathname === "/news/articles/hello" && request.method === "GET") {
        return article("Tresc", "\"v1\"");
      }
      if (url.pathname === "/news/articles/hello" && request.method === "PUT") {
        return json({ title: "required" }, 428);
      }
      return null;
    },
  });
  renderAt("/intranet/news/hello");
  const field = await screen.findByRole("textbox", { name: pl["lang.pl"] });
  fireEvent.change(field, { target: { value: "Nowa tresc" } });
  fireEvent.click(screen.getByRole("button", { name: pl["editor.save"] }));
  expect(await screen.findByText(pl["error.load"])).toBeTruthy();
  expect(screen.getByRole("textbox", { name: pl["lang.pl"] })).toHaveProperty("value", "Nowa tresc");
  expect(screen.queryByText(pl["editor.conflict"])).toBeNull();
});

it("cv_save_puts_one_section_with_its_version", async () => {
  signInOwner({
    routes: (url, request) => {
      if (url.pathname === "/cv/manage" && request.method === "GET") {
        return json({
          profile: null,
          positions: [
            { id: "11111111-1111-1111-1111-111111111111", textPl: "Pierwsze", textEn: "First", version: 3, hidden: false },
            { id: "22222222-2222-2222-2222-222222222222", textPl: "Drugie", textEn: "Second", version: 4, hidden: false },
          ],
          projects: [],
          educations: [],
          activities: [],
          languages: [],
          skills: [],
        });
      }
      if (request.method === "PUT" && url.pathname.startsWith("/cv/positions/")) {
        return new Response(null, { status: 204, headers: { ETag: "\"v4\"" } });
      }
      return null;
    },
  });
  renderAt("/intranet/cv");
  const saves = await screen.findAllByRole("button", { name: pl["editor.save"] });
  const first = saves[0];
  if (first === undefined) {
    throw new Error("brak przycisku zapisu");
  }

  fireEvent.click(first);
  await waitFor(() => {
    expect(calls.filter((call) => call.method === "PUT")).toHaveLength(1);
  });
  const saved = calls.find((call) => call.method === "PUT");
  expect(saved?.url).toBe("/cv/positions/11111111-1111-1111-1111-111111111111");
  expect(saved?.ifMatch).toBe("\"v3\"");
});

it("skill_put_keeps_the_technology_slug", async () => {
  signInOwner({
    routes: (url, request) => {
      if (url.pathname === "/cv/manage" && request.method === "GET") {
        return json({
          profile: null,
          positions: [],
          projects: [],
          educations: [],
          activities: [],
          languages: [],
          skills: [
            {
              id: "33333333-3333-3333-3333-333333333333",
              technologySlug: "dotnet",
              level: "core",
              namePl: "C#",
              nameEn: "C#",
              catalogMissing: false,
              version: 2,
              hidden: false,
            },
          ],
        });
      }
      if (url.pathname === "/cv/skills/33333333-3333-3333-3333-333333333333" && request.method === "PUT") {
        return new Response(null, { status: 204, headers: { ETag: "\"v3\"" } });
      }
      return null;
    },
  });
  renderAt("/intranet/cv");
  fireEvent.click(await screen.findByRole("button", { name: pl["editor.save"] }));
  await waitFor(() => {
    expect(calls.some((call) => call.method === "PUT")).toBe(true);
  });
  const saved = calls.find((call) => call.method === "PUT");
  expect(saved?.body).toContain("dotnet");
  expect(saved?.ifMatch).toBe("\"v2\"");
});

it("empty_inbox_shows_inbox_empty", async () => {
  signInOwner({
    routes: (url) => {
      if (url.pathname === "/contact/inquiries/students") {
        return json([]);
      }
      return null;
    },
  });
  renderAt("/intranet/contact/students");
  expect(await screen.findByText(pl["inbox.empty"])).toBeTruthy();
});

it("inbox_does_not_post_an_inquiry", async () => {
  signInOwner({
    routes: (url) => {
      if (url.pathname === "/contact/inquiries/students") {
        return json([]);
      }
      return null;
    },
  });
  renderAt("/intranet/contact/students");
  await screen.findByRole("heading", { name: pl["inbox.students.title"] });
  expect(calls.filter((call) => call.method === "POST" && call.url.startsWith("/contact/"))).toHaveLength(0);
});
