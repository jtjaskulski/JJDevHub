import { vi } from "vitest";

export type Captured = {
  url: string;
  search: string;
  method: string;
  authorization: string | null;
  idempotencyKey: string | null;
  ifMatch: string | null;
  language: string | null;
  body: string;
};

export const calls: Captured[] = [];

type RouteHandler = (url: URL, request: Request) => Response | Promise<Response> | null;

export function unsignedToken(role: string): string {
  const header = btoa(JSON.stringify({ alg: "none" })).replaceAll("=", "");
  const payload = btoa(JSON.stringify({ role })).replaceAll("+", "-").replaceAll("/", "_").replaceAll("=", "");
  return `${header}.${payload}.sig`;
}

export function installGateway(options?: { role?: string | null; routes?: RouteHandler }): void {
  calls.length = 0;
  const role = options?.role ?? null;
  vi.stubGlobal("fetch", async (input: RequestInfo | URL, init?: RequestInit) => {
    const request = input instanceof Request ? input : new Request(input, init);
    const url = new URL(request.url);
    const body = request.method === "GET" || request.method === "HEAD" ? "" : await request.clone().text();
    calls.push({
      url: url.pathname,
      search: url.search,
      method: request.method,
      authorization: request.headers.get("Authorization"),
      idempotencyKey: request.headers.get("Idempotency-Key"),
      ifMatch: request.headers.get("If-Match"),
      language: request.headers.get("Accept-Language"),
      body,
    });
    if (url.pathname === "/connect/token") {
      if (role === null) {
        return json({ error: "token" }, 400);
      }

      return json({ access_token: unsignedToken(role), refresh_token: "refresh-2" });
    }

    if (url.pathname.endsWith("/.well-known/openid-configuration")) {
      return json({ issuer: "http://127.0.0.1:8080" });
    }

    const custom = options?.routes?.(url, request) ?? null;
    if (custom !== null) {
      return custom;
    }

    return defaultResponse(url);
  });
}

export function emptyCv() {
  return {
    profile: null,
    positions: [],
    projects: [],
    educations: [],
    activities: [],
    languages: [],
    skills: [],
  };
}

export function versions(overrides: Partial<Record<string, string>> = {}) {
  return {
    identity: "identity-v0.1.0",
    news: "news-v0.1.0",
    learning: "learning-v0.1.0",
    cv: "cv-v0.1.0",
    contact: "contact-v0.1.0",
    gateway: "gateway-v0.1.0",
    ...overrides,
  };
}

export function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "content-type": "application/json" },
  });
}

export function problem(status: number): Response {
  return json({ type: "about:blank", title: "", status }, status);
}

function defaultResponse(url: URL): Response {
  if (url.pathname === "/versions") {
    return json(versions());
  }

  if (url.pathname === "/cv") {
    return json(emptyCv());
  }

  if (url.pathname === "/cv/manage") {
    return json(emptyCv());
  }

  if (url.pathname === "/news/articles") {
    return json([]);
  }

  if (url.pathname === "/learning/courses") {
    return json([]);
  }

  return problem(404);
}
