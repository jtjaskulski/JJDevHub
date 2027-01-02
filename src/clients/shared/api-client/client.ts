import { resolveLocale } from "@jjdevhub/i18n/locale";
import createOpenApiClient from "openapi-fetch";
import type { Middleware } from "openapi-fetch";
import type * as contact from "./generated/contact";
import type * as cv from "./generated/cv";
import type * as gateway from "./generated/gateway";
import type * as identity from "./generated/identity";
import type * as learning from "./generated/learning";
import type * as news from "./generated/news";

const developmentBase = "http://127.0.0.1:8080";

export type ApiProblem = {
  type: string;
  title: string;
  status: number;
};

export function gatewayBase(): string {
  const configured = readBase();
  if (configured.length > 0) {
    return configured.replace(/\/$/, "");
  }

  if (typeof import.meta.env !== "undefined" && import.meta.env.DEV) {
    return developmentBase;
  }

  if (typeof import.meta.env === "undefined") {
    return developmentBase;
  }

  return "";
}

export function gatewayHref(path: string, baseUrl = gatewayBase()): string {
  const origin = gatewayOrigin(baseUrl);
  if (origin.length === 0) {
    return path;
  }

  return new URL(path, `${origin}/`).toString();
}

let readAccessToken: () => string | null = () => null;

let handleUnauthorized: () => void = () => undefined;

let refreshAccess: () => Promise<boolean> = async () => false;

let readLocale: (() => string) | null = null;

export function bindAccessToken(read: () => string | null): void {
  readAccessToken = read;
}

export function bindUnauthorized(handle: () => void): void {
  handleUnauthorized = handle;
}

export function bindRefresh(refresh: () => Promise<boolean>): void {
  refreshAccess = refresh;
}

export function bindLocale(read: () => string): void {
  readLocale = read;
}

export function resetSessionBinds(): void {
  readAccessToken = () => null;
  handleUnauthorized = () => undefined;
  refreshAccess = async () => false;
  readLocale = null;
}

export function createClient(baseUrl: string, locale: string) {
  const resolvedBase = gatewayOrigin(baseUrl);
  const headers = { "Accept-Language": resolveLocale(locale) };
  const fetchRequest: typeof globalThis.fetch = (input, init) => sendWithRefresh(input, init);
  const clients = {
    gateway: createOpenApiClient<gateway.paths>({ baseUrl: resolvedBase, headers, fetch: fetchRequest }),
    learning: createOpenApiClient<learning.paths>({ baseUrl: resolvedBase, headers, fetch: fetchRequest }),
    news: createOpenApiClient<news.paths>({ baseUrl: resolvedBase, headers, fetch: fetchRequest }),
    cv: createOpenApiClient<cv.paths>({ baseUrl: resolvedBase, headers, fetch: fetchRequest }),
    contact: createOpenApiClient<contact.paths>({ baseUrl: resolvedBase, headers, fetch: fetchRequest }),
    identity: createOpenApiClient<identity.paths>({ baseUrl: resolvedBase, headers, fetch: fetchRequest }),
  };
  for (const client of Object.values(clients)) {
    attachAuth(client);
  }

  return clients;
}

export function problemFromBody(body: unknown, status: number): ApiProblem {
  const record = isRecord(body) ? body : {};
  const type = record.type;
  const title = record.title;
  return {
    type: typeof type === "string" && type.length > 0 ? type : "about:blank",
    title: typeof title === "string" ? title : "",
    status,
  };
}

export async function problemFrom(response: Response): Promise<ApiProblem> {
  return problemFromBody(await readJson(response), response.status);
}

export function isApiProblem(error: unknown): error is ApiProblem {
  if (!isRecord(error)) {
    return false;
  }

  return typeof error.type === "string" && typeof error.title === "string" && typeof error.status === "number";
}

function attachAuth(client: { use: (...middleware: Middleware[]) => void }): void {
  client.use({
    onRequest({ request }) {
      const headers = new Headers(request.headers);
      if (readLocale !== null) {
        headers.set("Accept-Language", resolveLocale(readLocale()));
      }

      const token = readAccessToken();
      if (!isRecruiterInquiry(request) && token !== null && token.length > 0) {
        headers.set("Authorization", `Bearer ${token}`);
      }

      if (request.method === "POST" && headers.get("Idempotency-Key") === null) {
        headers.set("Idempotency-Key", crypto.randomUUID());
      }

      return new Request(request, { headers });
    },
  });
}

async function sendWithRefresh(input: RequestInfo | URL, init?: RequestInit): Promise<Response> {
  const prepared = await authorizeRequest(new Request(input, init));
  const retrySource = prepared.clone();
  const response = await globalThis.fetch(prepared);
  if (response.status !== 401) {
    return response;
  }

  const refreshed = await refreshAccess();
  if (!refreshed) {
    handleUnauthorized();
    return response;
  }

  const retried = await globalThis.fetch(withBearer(retrySource));
  if (retried.status === 401) {
    handleUnauthorized();
  }

  return retried;
}

async function authorizeRequest(request: Request): Promise<Request> {
  if (isRecruiterInquiry(request)) {
    return request;
  }

  if (readAccessToken() === null) {
    await refreshAccess();
  }

  return withBearer(request);
}

function withBearer(request: Request): Request {
  if (isRecruiterInquiry(request)) {
    return request;
  }

  const token = readAccessToken();
  if (token === null || token.length === 0) {
    return request;
  }

  const headers = new Headers(request.headers);
  headers.set("Authorization", `Bearer ${token}`);
  return new Request(request, { headers });
}

function isRecruiterInquiry(request: Request): boolean {
  if (request.method !== "POST") {
    return false;
  }

  return new URL(request.url, "http://local.invalid").pathname === "/contact/inquiries/recruiter";
}

function gatewayOrigin(baseUrl: string): string {
  if (baseUrl.length > 0) {
    return baseUrl.replace(/\/$/, "");
  }

  return pageOrigin();
}

function pageOrigin(): string {
  const location = globalThis.location;
  if (location === undefined) {
    return "";
  }

  const origin = location.origin;
  if (typeof origin !== "string" || origin.length === 0 || origin === "null") {
    return "";
  }

  return origin;
}

function readBase(): string {
  if (typeof import.meta.env === "undefined") {
    return "";
  }

  const configured = import.meta.env.VITE_API_BASE;
  if (typeof configured !== "string") {
    return "";
  }

  return configured.trim();
}

async function readJson(response: Response): Promise<unknown> {
  try {
    return await response.json();
  } catch (error) {
    if (error instanceof SyntaxError) {
      return null;
    }

    throw error;
  }
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}
