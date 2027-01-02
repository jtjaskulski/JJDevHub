import { ApiProvider, clearQueries } from "@jjdevhub/api-client/ApiProvider";
import { cleanup, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { createMemoryRouter, RouterProvider } from "react-router";
import en from "@jjdevhub/i18n/en.json" with { type: "json" };
import pl from "@jjdevhub/i18n/pl.json" with { type: "json" };
import { clearSession, readAccessToken, refreshStorageKey } from "./auth/session";
import { routes } from "./routes";
import { calls, emptyCv, installGateway, json, problem, versions } from "./stubGateway";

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

function signIn(role: string, routesForRole?: Parameters<typeof installGateway>[0]) {
  sessionStorage.setItem(refreshStorageKey, "refresh-1");
  installGateway({ role, routes: routesForRole?.routes });
}

async function settledRole() {
  await waitFor(() => {
    expect(readAccessToken()).not.toBeNull();
  });
}

it("home_shows_the_cv_headline_and_a_note_title", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/cv") {
        return json({
          ...emptyCv(),
          profile: { id: "11111111-1111-1111-1111-111111111111", headlinePl: "Nagłówek", headlineEn: "Headline", version: 1 },
        });
      }
      if (url.pathname === "/news/articles") {
        return json([{ slug: "hello", title: "Witaj", visibility: "public" }]);
      }
      return null;
    },
  });
  renderAt("/pl");
  expect(await screen.findByRole("heading", { name: "Nagłówek" })).toBeTruthy();
  expect(screen.getByRole("link", { name: "Witaj" })).toBeTruthy();
});

it("home_shows_projects_skills_and_courses", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/cv") {
        return json({
          ...emptyCv(),
          profile: { id: "11111111-1111-1111-1111-111111111111", headlinePl: "Nagłówek", headlineEn: "Headline", version: 1 },
          projects: [{
            id: "33333333-3333-3333-3333-333333333333",
            textPl: "Platforma kursów",
            textEn: "Course platform",
            technologySlugs: ["dotnet"],
            version: 1,
          }],
          skills: [{
            id: "44444444-4444-4444-4444-444444444444",
            technologySlug: "dotnet",
            level: "solid",
            namePl: "C#",
            nameEn: "C#",
            catalogMissing: false,
            version: 1,
          }],
        });
      }
      if (url.pathname === "/learning/courses") {
        return json([{ slug: "basics", title: "Podstawy", visibility: "public" }]);
      }
      return null;
    },
  });
  renderAt("/pl");
  expect(await screen.findByRole("heading", { name: "Nagłówek" })).toBeTruthy();
  expect(screen.getByText("Platforma kursów")).toBeTruthy();
  expect(screen.getByRole("link", { name: "C#" })).toBeTruthy();
  expect(screen.getByRole("link", { name: "Podstawy" })).toBeTruthy();
});

it("home_empty_page_shows_hero_and_contact_cta", async () => {
  renderAt("/pl");
  expect(await screen.findByRole("heading", { name: pl["home.heroFallback"] })).toBeTruthy();
  expect(screen.getAllByRole("link", { name: pl["home.ctaContact"] }).length).toBeGreaterThan(0);
  expect(screen.queryByText(pl["empty.list"])).toBeNull();
});

it("home_shows_hero_before_cv_arrives", async () => {
  let release: () => void = () => undefined;
  const held = new Promise<void>((resolve) => {
    release = resolve;
  });
  installGateway({
    routes: (url) => {
      if (url.pathname !== "/cv") {
        return null;
      }
      return held.then(() => json(emptyCv()));
    },
  });
  renderAt("/pl");
  expect(await screen.findByRole("heading", { name: pl["home.heroFallback"] })).toBeTruthy();
  expect(screen.getAllByRole("link", { name: pl["home.ctaContact"] }).length).toBeGreaterThan(0);
  release();
});

it("theme_switch_sets_night_on_the_document", async () => {
  document.documentElement.dataset.theme = "day";
  renderAt("/pl");
  fireEvent.click(await screen.findByRole("button", { name: pl["theme.night"] }));
  expect(document.documentElement.dataset.theme).toBe("night");
});

it("cv_shows_the_section_text", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname !== "/cv") {
        return null;
      }
      return json({
        ...emptyCv(),
        positions: [{ id: "22222222-2222-2222-2222-222222222222", textPl: "Stanowisko", textEn: "Position", version: 1 }],
      });
    },
  });
  renderAt("/pl/cv");
  expect(await screen.findByText("Stanowisko")).toBeTruthy();
});

it("cv_orders_positions_and_names_only_filled_sections", async () => {
  const position = (id: string, text: string) => ({ id, textPl: text, textEn: text, version: 1 });
  installGateway({
    routes: (url) => {
      if (url.pathname !== "/cv") {
        return null;
      }
      return json({
        ...emptyCv(),
        profile: { id: "11111111-1111-1111-1111-111111111111", headlinePl: "Ada\nDeveloper", headlineEn: "Ada", version: 1 },
        positions: [
          position("22222222-2222-2222-2222-222222222222", "Starsze | A | 2016-05 – 2019-11"),
          position("33333333-3333-3333-3333-333333333333", "Nowsze | B | 2020-01 – 2025-10\n- Punkt"),
        ],
      });
    },
  });
  renderAt("/pl/cv");
  expect(await screen.findByRole("heading", { level: 1, name: "Ada" })).toBeTruthy();
  expect(screen.getByText("Developer")).toBeTruthy();
  expect(screen.getAllByRole("heading", { level: 3 }).map((item) => item.textContent)).toEqual(["Nowsze", "Starsze"]);
  expect(screen.getAllByRole("heading", { level: 2 }).map((item) => item.textContent)).toEqual([pl["cv.positions"]]);
  expect(screen.getByText("Punkt")).toBeTruthy();
});

it("technology_shows_the_name", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/learning/technologies/dotnet") {
        return json({ slug: "dotnet", name: "C#", courses: [{ slug: "basics", technologySlug: "dotnet", title: "Podstawy", visibility: "public", lessonCount: 1 }] });
      }
      return null;
    },
  });
  renderAt("/pl/technologies/dotnet");
  expect(await screen.findByRole("heading", { name: "C#" })).toBeTruthy();
  expect(screen.getByRole("link", { name: "Podstawy" })).toBeTruthy();
});

it("technology_without_courses_shows_empty_list", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/learning/technologies/dotnet") {
        return json({ slug: "dotnet", name: "C#", courses: [] });
      }
      return null;
    },
  });
  renderAt("/pl/technologies/dotnet");
  expect(await screen.findByRole("heading", { name: "C#" })).toBeTruthy();
  expect(screen.getByText(pl["empty.list"])).toBeTruthy();
});

it("courses_show_the_title", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/learning/courses") {
        return json([{ slug: "basics", title: "Podstawy", visibility: "public" }]);
      }
      return null;
    },
  });
  renderAt("/pl/courses");
  expect(await screen.findByRole("link", { name: "Podstawy" })).toBeTruthy();
});

it("empty_course_list_shows_empty_list", async () => {
  renderAt("/pl/courses");
  expect(await screen.findByText(pl["empty.list"])).toBeTruthy();
});

it("course_shows_the_lesson_title", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/learning/courses/basics") {
        return json({ slug: "basics", technologySlug: "dotnet", title: "Podstawy", visibility: "public" });
      }
      if (url.pathname === "/learning/courses/basics/lessons") {
        return json([{ slug: "intro", title: "Wstęp", order: 1 }]);
      }
      return null;
    },
  });
  renderAt("/pl/courses/basics");
  expect(await screen.findByRole("heading", { name: "Podstawy" })).toBeTruthy();
  expect(screen.getByRole("link", { name: "Wstęp" })).toBeTruthy();
});

it("course_without_lessons_shows_empty_list", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/learning/courses/basics") {
        return json({ slug: "basics", technologySlug: "dotnet", title: "Podstawy", visibility: "public" });
      }
      if (url.pathname === "/learning/courses/basics/lessons") {
        return json([]);
      }
      return null;
    },
  });
  renderAt("/pl/courses/basics");
  expect(await screen.findByRole("heading", { name: "Podstawy" })).toBeTruthy();
  expect(screen.getByText(pl["empty.list"])).toBeTruthy();
});

it("lesson_shows_the_title", async () => {
  installGateway({ routes: lessonRoute("Wstęp", "<p>Akapit</p>") });
  renderAt("/pl/courses/basics/intro");
  expect(await screen.findByRole("heading", { name: "Wstęp" })).toBeTruthy();
  expect(screen.getByText("Akapit")).toBeTruthy();
});

it("lesson_html_sits_in_article", async () => {
  installGateway({ routes: lessonRoute("Wstęp", "<script>alert(1)</script><p>Akapit</p>") });
  renderAt("/pl/courses/basics/intro");
  expect(await screen.findByRole("heading", { name: "Wstęp" })).toBeTruthy();
  const article = document.querySelector("article");
  expect(article).not.toBeNull();
  expect(article?.querySelector("script")).toBeNull();
  expect(article?.textContent).toContain("Akapit");
});

it("notes_show_the_title", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/news/articles") {
        return json([{ slug: "hello", title: "Witaj", visibility: "public" }]);
      }
      return null;
    },
  });
  renderAt("/pl/notes");
  expect(await screen.findByRole("link", { name: "Witaj" })).toBeTruthy();
});

it("empty_note_list_shows_empty_list", async () => {
  renderAt("/pl/notes");
  expect(await screen.findByText(pl["empty.list"])).toBeTruthy();
});

it("note_shows_the_title", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/news/articles/hello") {
        return json({ slug: "hello", title: "Witaj", html: "<p>Tresc</p>", visibility: "public" });
      }
      return null;
    },
  });
  renderAt("/pl/notes/hello");
  expect(await screen.findByRole("heading", { name: "Witaj" })).toBeTruthy();
  expect(screen.getByText("Tresc")).toBeTruthy();
});

it("unknown_lesson_stays_on_the_locale_and_shows_not_found", async () => {
  const router = renderAt("/en/courses/basics/missing");
  expect(await screen.findByText(en["error.notFound"])).toBeTruthy();
  expect(screen.queryByText(en["error.load"])).toBeNull();
  expect(router.state.location.pathname).toBe("/en/courses/basics/missing");
});

it("course_list_failure_shows_load_not_not_found", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/learning/courses") {
        return problem(500);
      }
      return null;
    },
  });
  renderAt("/pl/courses");
  expect(await screen.findByText(pl["error.load"])).toBeTruthy();
  expect(screen.queryByText(pl["error.notFound"])).toBeNull();
});

it("public_contact_posts_recruiter_inquiry", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/contact/inquiries/recruiter") {
        return json({});
      }
      return null;
    },
  });
  renderAt("/pl/contact");
  fireEvent.change(await screen.findByLabelText(pl["contact.name"]), { target: { value: "Ada" } });
  fireEvent.change(screen.getByLabelText(pl["contact.email"]), { target: { value: "ada@example.com" } });
  fireEvent.change(screen.getByLabelText(pl["contact.message"]), { target: { value: "Dzień dobry" } });
  fireEvent.click(screen.getByRole("button", { name: pl["contact.submit"] }));
  expect(await screen.findByText(pl["contact.recruiter.success"])).toBeTruthy();
  const posted = calls.filter((call) => call.method === "POST" && call.url === "/contact/inquiries/recruiter");
  expect(posted).toHaveLength(1);
  expect(posted[0]?.body).toContain("Ada");
  expect(posted[0]?.idempotencyKey).toBeTruthy();
  expect(posted[0]?.url).not.toContain("student");
});

it("public_contact_omits_authorization_when_owner_is_signed_in", async () => {
  signIn("owner", {
    routes: (url) => {
      if (url.pathname === "/contact/inquiries/recruiter") {
        return json({});
      }
      return null;
    },
  });
  renderAt("/pl/contact");
  await settledRole();
  fireEvent.change(await screen.findByLabelText(pl["contact.name"]), { target: { value: "Ada" } });
  fireEvent.change(screen.getByLabelText(pl["contact.email"]), { target: { value: "ada@example.com" } });
  fireEvent.change(screen.getByLabelText(pl["contact.message"]), { target: { value: "Dzień dobry" } });
  fireEvent.click(screen.getByRole("button", { name: pl["contact.submit"] }));
  await screen.findByText(pl["contact.recruiter.success"]);
  const posted = calls.filter((call) => call.method === "POST" && call.url === "/contact/inquiries/recruiter");
  expect(posted).toHaveLength(1);
  expect(posted[0]?.authorization).toBeNull();
});

it("recruiter_attempt_uses_a_new_idempotency_key", async () => {
  let attempts = 0;
  installGateway({
    routes: (url) => {
      if (url.pathname !== "/contact/inquiries/recruiter") {
        return null;
      }
      attempts += 1;
      if (attempts === 1) {
        return problem(500);
      }
      return json({});
    },
  });
  renderAt("/pl/contact");
  fireEvent.change(await screen.findByLabelText(pl["contact.name"]), { target: { value: "Ada" } });
  fireEvent.change(screen.getByLabelText(pl["contact.email"]), { target: { value: "ada@example.com" } });
  fireEvent.change(screen.getByLabelText(pl["contact.message"]), { target: { value: "Dzień dobry" } });
  fireEvent.click(screen.getByRole("button", { name: pl["contact.submit"] }));
  expect((await screen.findByRole("alert")).textContent).toBe(pl["contact.failed"]);
  expect(screen.getByDisplayValue("Dzień dobry")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: pl["contact.submit"] }));
  await screen.findByText(pl["contact.recruiter.success"]);
  const keys = calls
    .filter((call) => call.method === "POST" && call.url === "/contact/inquiries/recruiter")
    .map((call) => call.idempotencyKey);
  expect(keys).toHaveLength(2);
  expect(keys[0]).toBeTruthy();
  expect(keys[0]).not.toBe(keys[1]);
});

it("student_route_recovers_when_restore_rejects", async () => {
  sessionStorage.setItem(refreshStorageKey, "refresh-1");
  vi.stubGlobal("fetch", async () => new Response("not-json", {
    status: 200,
    headers: { "content-type": "application/json" },
  }));
  const router = renderAt("/pl/student/contact");
  expect(await screen.findByRole("heading", { name: pl["nav.login"] })).toBeTruthy();
  expect(router.state.location.pathname).toBe("/login");
});

it("guest_student_contact_goes_to_login", async () => {
  const router = renderAt("/pl/student/contact");
  expect(await screen.findByRole("heading", { name: pl["nav.login"] })).toBeTruthy();
  expect(router.state.location.pathname).toBe("/login");
  expect(router.state.location.search).toBe(`?next=${encodeURIComponent("/pl/student/contact")}`);
});

it("owner_student_contact_goes_home", async () => {
  signIn("owner");
  const router = renderAt("/pl/student/contact");
  await waitFor(() => {
    expect(router.state.location.pathname).toBe("/pl");
  });
});

it("student_contact_posts_student_inquiry", async () => {
  signIn("student", {
    routes: (url) => {
      if (url.pathname === "/contact/inquiries/student") {
        return json({});
      }
      return null;
    },
  });
  renderAt("/pl/student/contact");
  await settledRole();
  fireEvent.change(await screen.findByLabelText(pl["contact.message"]), { target: { value: "Nie rozumiem zadania" } });
  fireEvent.click(screen.getByRole("button", { name: pl["contact.submit"] }));
  expect(await screen.findByText(pl["contact.student.success"])).toBeTruthy();
  const posted = calls.filter((call) => call.method === "POST" && call.url === "/contact/inquiries/student");
  expect(posted).toHaveLength(1);
  expect(posted[0]?.authorization).toContain("Bearer ");
  expect(posted[0]?.body).toContain("Nie rozumiem zadania");
});

it("guest_does_not_see_lesson_complete", async () => {
  installGateway({ routes: lessonRoute("Wstęp", "<p>Akapit</p>") });
  renderAt("/pl/courses/basics/intro");
  expect(await screen.findByRole("heading", { name: "Wstęp" })).toBeTruthy();
  expect(screen.queryByRole("button", { name: pl["lesson.complete"] })).toBeNull();
});

it("lesson_complete_stays_pressed_after_created", async () => {
  signIn("student", { routes: lessonRoute("Wstęp", "<p>Akapit</p>", 201) });
  renderAt("/pl/courses/basics/intro");
  await settledRole();
  fireEvent.click(await screen.findByRole("button", { name: pl["lesson.complete"] }));
  await waitFor(() => {
    expect(screen.getByRole("button", { name: pl["lesson.complete"] }).getAttribute("aria-pressed")).toBe("true");
  });
  expect(screen.queryByText(pl["error.load"])).toBeNull();
});

it("lesson_complete_stays_pressed_after_replay", async () => {
  signIn("student", { routes: lessonRoute("Wstęp", "<p>Akapit</p>", 200) });
  renderAt("/pl/courses/basics/intro");
  await settledRole();
  fireEvent.click(await screen.findByRole("button", { name: pl["lesson.complete"] }));
  await waitFor(() => {
    expect(screen.getByRole("button", { name: pl["lesson.complete"] }).getAttribute("aria-pressed")).toBe("true");
  });
  expect(screen.queryByText(pl["error.load"])).toBeNull();
});

it("public_home_hides_the_version_footer", async () => {
  renderAt("/pl");
  expect(await screen.findByRole("heading", { name: pl["home.heroFallback"] })).toBeTruthy();
  expect(within(screen.getByRole("contentinfo")).getByRole("link", { name: pl["nav.login"] })).toBeTruthy();
  expect(screen.queryByText(pl["footer.versionLabel"])).toBeNull();
});

it("footer_draws_six_version_rows", async () => {
  renderAt("/login");
  await screen.findByText("identity-v0.1.0");
  const items = screen.getAllByRole("listitem");
  const labels = [
    pl["version.identity"],
    pl["version.news"],
    pl["version.learning"],
    pl["version.cv"],
    pl["version.contact"],
    pl["version.gateway"],
  ];
  const values = ["identity-v0.1.0", "news-v0.1.0", "learning-v0.1.0", "cv-v0.1.0", "contact-v0.1.0", "gateway-v0.1.0"];
  expect(items).toHaveLength(6);
  items.forEach((item, index) => {
    expect(item.textContent).toContain(labels[index]);
    expect(item.textContent).toContain(values[index]);
  });
  const footer = screen.getByRole("contentinfo").textContent ?? "";
  let cursor = 0;
  for (const label of labels) {
    const at = footer.indexOf(label, cursor);
    expect(at).toBeGreaterThanOrEqual(cursor);
    cursor = at + label.length;
  }
});

it("footer_pending_does_not_claim_missing_deploy", async () => {
  let release: () => void = () => undefined;
  const held = new Promise<void>((resolve) => {
    release = resolve;
  });
  installGateway({
    routes: (url) => {
      if (url.pathname !== "/versions") {
        return null;
      }
      return held.then(() => json(versions()));
    },
  });
  renderAt("/login");
  await screen.findByRole("heading", { name: pl["nav.login"] });
  const footer = screen.getByRole("contentinfo");
  expect(footer.querySelector("ul")?.getAttribute("aria-busy")).toBe("true");
  expect(footer.textContent).not.toContain(pl["version.missing"]);
  release();
  expect(await screen.findByText("identity-v0.1.0")).toBeTruthy();
  expect(footer.querySelector("ul")?.getAttribute("aria-busy")).toBe("false");
});

it("footer_missing_field_uses_version_missing", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname !== "/versions") {
        return null;
      }
      const report: Record<string, string> = versions({ cv: "" });
      delete report.gateway;
      return json(report);
    },
  });
  renderAt("/login");
  await screen.findByText("identity-v0.1.0");
  const items = screen.getAllByRole("listitem");
  expect(items).toHaveLength(6);
  expect(items[3]?.textContent).toContain(pl["version.missing"]);
  expect(items[5]?.textContent).toContain(pl["version.missing"]);
  expect(items[0]?.textContent).toContain("identity-v0.1.0");
});

it("english_course_list_sends_accept_language", async () => {
  installGateway({
    routes: (url) => {
      if (url.pathname === "/learning/courses") {
        return json([{ slug: "basics", title: "Basics", visibility: "public" }]);
      }
      return null;
    },
  });
  renderAt("/en/courses");
  expect(await screen.findByRole("link", { name: "Basics" })).toBeTruthy();
  const read = calls.find((call) => call.url === "/learning/courses");
  expect(read?.language).toBe("en");
});

function lessonRoute(title: string, html: string, completionStatus?: number) {
  return (url: URL, request: Request) => {
    if (url.pathname === "/learning/lessons/intro" && request.method === "GET") {
      return json({
        slug: "intro",
        courseSlug: "basics",
        title,
        html,
        order: 1,
        visibility: "public",
        level: null,
      });
    }
    if (url.pathname === "/learning/lessons/intro/completion" && request.method === "POST") {
      return new Response(null, { status: completionStatus ?? 200 });
    }
    return null;
  };
}
