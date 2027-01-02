import { readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { afterEach, expect, it, vi } from "vitest";
import { bindAccessToken, bindRefresh, bindUnauthorized, createClient, gatewayBase, problemFrom, problemFromBody, resetSessionBinds } from "./client";

const baseUrl = "http://127.0.0.1:8080";
const here = path.dirname(fileURLToPath(import.meta.url));

afterEach(() => {
  vi.unstubAllGlobals();
  vi.unstubAllEnvs();
  resetSessionBinds();
});

it("client_sends_accept_language_from_locale", async () => {
  const calls: { url: string; language: string | null }[] = [];
  vi.stubGlobal("fetch", async (input: Request) => {
    calls.push({ url: input.url, language: input.headers.get("Accept-Language") });
    return new Response(JSON.stringify(lesson()), { status: 200, headers: { "content-type": "application/json" } });
  });

  const client = createClient(baseUrl, "en");
  await client.learning.GET("/learning/lessons/{slug}", { params: { path: { slug: "intro" } } });

  expect(calls).toHaveLength(1);
  const call = calls[0];
  expect(call?.language).toBe("en");
  const url = new URL(call?.url ?? "");
  expect(url.origin).toBe(baseUrl);
  expect(url.pathname).toContain("/learning/");
  expect(url.port).toBe("8080");
  expect(call?.url).not.toContain(":5432");
  expect(call?.url).not.toContain(":8081");
  expect(call?.url).not.toContain(":8084");
  expect(call?.url).not.toContain(":15000");
});

it("client_maps_unknown_locale_through_resolve_locale", async () => {
  let language: string | null = null;
  vi.stubGlobal("fetch", async (input: Request) => {
    language = input.headers.get("Accept-Language");
    return new Response(JSON.stringify(lesson()), { status: 200, headers: { "content-type": "application/json" } });
  });

  const client = createClient(baseUrl, "de");
  await client.learning.GET("/learning/lessons/{slug}", { params: { path: { slug: "intro" } } });

  expect(language).toBe("pl");
});

it("problem_type_is_stable_across_titles", async () => {
  const response = new Response(
    JSON.stringify({
      type: "learning.lesson.not_found",
      title: "Nie znaleziono",
      status: 404,
      correlationId: "abc",
    }),
    { status: 404, headers: { "content-type": "application/problem+json" } },
  );
  const problem = await problemFrom(response);

  expect(problem.type).toBe("learning.lesson.not_found");
  expect(problem.title).toBe("Nie znaleziono");
  expect(problem.status).toBe(404);
});

it("problem_without_type_uses_about_blank", async () => {
  const response = new Response(JSON.stringify({ title: "Nie znaleziono", status: 404 }), {
    status: 404,
    headers: { "content-type": "application/problem+json" },
  });
  const problem = await problemFrom(response);

  expect(problem.type).toBe("about:blank");
  expect(problem.title).toBe("Nie znaleziono");
  expect(problem.status).toBe(404);
  expect(problemFromBody({ title: "Lesson does not exist." }, 404).type).toBe("about:blank");
});

it("client_source_has_no_service_host_or_secret", () => {
  const clientText = readFileSync(path.join(here, "client.ts"), "utf8");
  const queryText = readFileSync(path.join(here, "query.ts"), "utf8");
  const forbidden = ["localhost:8080", ":5432", "Host=", "Password="];
  for (const needle of forbidden) {
    expect(clientText.includes(needle), needle).toBe(false);
    expect(queryText.includes(needle), needle).toBe(false);
  }

  expect(clientText.includes("react")).toBe(false);
  expect(gatewayBase()).toBe(baseUrl);
});

it("production_gateway_base_is_not_localhost", () => {
  vi.stubEnv("DEV", false);
  vi.stubEnv("PROD", true);
  vi.stubEnv("VITE_API_BASE", "");

  expect(gatewayBase()).toBe("");
  expect(gatewayBase()).not.toBe(baseUrl);
});

it("configured_api_base_wins_in_production", () => {
  vi.stubEnv("DEV", false);
  vi.stubEnv("PROD", true);
  vi.stubEnv("VITE_API_BASE", "https://jjdevhub.com/");

  expect(gatewayBase()).toBe("https://jjdevhub.com");
});

it("authorization_header_comes_from_memory", async () => {
  let authorization: string | null = null;
  vi.stubGlobal("fetch", async (input: Request) => {
    authorization = input.headers.get("Authorization");
    return new Response(JSON.stringify(lesson()), { status: 200, headers: { "content-type": "application/json" } });
  });
  bindAccessToken(() => "memory-token");
  const client = createClient(baseUrl, "pl");
  await client.learning.GET("/learning/lessons/{slug}", { params: { path: { slug: "intro" } } });

  expect(authorization).toBe("Bearer memory-token");
});

it("missing_access_token_is_refreshed_before_the_request", async () => {
  let authorization: string | null = null;
  let token: string | null = null;
  vi.stubGlobal("fetch", async (input: Request) => {
    authorization = input.headers.get("Authorization");
    return new Response(JSON.stringify(lesson()), { status: 200, headers: { "content-type": "application/json" } });
  });
  bindAccessToken(() => token);
  bindRefresh(async () => {
    token = "restored-token";
    return true;
  });
  const client = createClient(baseUrl, "pl");
  await client.learning.GET("/learning/lessons/{slug}", { params: { path: { slug: "intro" } } });

  expect(authorization).toBe("Bearer restored-token");
});

it("authorization_header_is_absent_without_a_token", async () => {
  let authorization: string | null = "stale";
  vi.stubGlobal("fetch", async (input: Request) => {
    authorization = input.headers.get("Authorization");
    return new Response(JSON.stringify(lesson()), { status: 200, headers: { "content-type": "application/json" } });
  });
  const client = createClient(baseUrl, "pl");
  await client.learning.GET("/learning/lessons/{slug}", { params: { path: { slug: "intro" } } });

  expect(authorization).toBeNull();
});

it("unauthorized_response_invokes_the_handler", async () => {
  let calls = 0;
  vi.stubGlobal("fetch", async () => new Response(null, { status: 401 }));
  bindUnauthorized(() => {
    calls += 1;
  });
  const client = createClient(baseUrl, "pl");
  await client.learning.GET("/learning/lessons/{slug}", { params: { path: { slug: "intro" } } });

  expect(calls).toBe(1);
});

it("unauthorized_retries_once_after_refresh", async () => {
  let unauthorized = 0;
  let lessons = 0;
  let token = "stale-token";
  vi.stubGlobal("fetch", async (input: Request) => {
    lessons += 1;
    if (lessons === 1) {
      return new Response(null, { status: 401 });
    }

    expect(input.headers.get("Authorization")).toBe("Bearer fresh-token");
    return new Response(JSON.stringify(lesson()), { status: 200, headers: { "content-type": "application/json" } });
  });
  bindAccessToken(() => token);
  bindRefresh(async () => {
    token = "fresh-token";
    return true;
  });
  bindUnauthorized(() => {
    unauthorized += 1;
  });
  const client = createClient(baseUrl, "pl");
  const result = await client.learning.GET("/learning/lessons/{slug}", { params: { path: { slug: "intro" } } });

  expect(result.response.status).toBe(200);
  expect(lessons).toBe(2);
  expect(unauthorized).toBe(0);
});

it("recruiter_post_omits_authorization", async () => {
  let authorization: string | null = "stale";
  let path = "";
  vi.stubGlobal("fetch", async (input: Request) => {
    authorization = input.headers.get("Authorization");
    path = new URL(input.url).pathname;
    return new Response("{}", { status: 200, headers: { "content-type": "application/json" } });
  });
  bindAccessToken(() => "owner-token");
  const client = createClient(baseUrl, "pl");
  await client.contact.POST("/contact/inquiries/recruiter", {
    params: { header: { "Idempotency-Key": "key-1" } },
    body: { name: "Ada", email: "ada@example.com", message: "Czesc" },
  });

  expect(path).toBe("/contact/inquiries/recruiter");
  expect(authorization).toBeNull();
});

it("recruiter_inbox_keeps_authorization", async () => {
  let authorization: string | null = null;
  vi.stubGlobal("fetch", async (input: Request) => {
    authorization = input.headers.get("Authorization");
    return new Response("[]", { status: 200, headers: { "content-type": "application/json" } });
  });
  bindAccessToken(() => "owner-token");
  const client = createClient(baseUrl, "pl");
  await client.contact.GET("/contact/inquiries/recruiters");

  expect(authorization).toBe("Bearer owner-token");
});

function lesson() {
  return {
    slug: "intro",
    courseSlug: "dotnet",
    title: "Wstęp",
    html: "<p>Lekcja</p>",
    order: 1,
    visibility: "public",
    level: null,
  };
}
