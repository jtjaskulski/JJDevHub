import { resolveLocale } from "@jjdevhub/i18n/locale";
import createOpenApiClient from "openapi-fetch";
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

  return developmentBase;
}

export function createClient(baseUrl: string, locale: string) {
  const headers = { "Accept-Language": resolveLocale(locale) };
  return {
    gateway: createOpenApiClient<gateway.paths>({ baseUrl, headers }),
    learning: createOpenApiClient<learning.paths>({ baseUrl, headers }),
    news: createOpenApiClient<news.paths>({ baseUrl, headers }),
    cv: createOpenApiClient<cv.paths>({ baseUrl, headers }),
    contact: createOpenApiClient<contact.paths>({ baseUrl, headers }),
    identity: createOpenApiClient<identity.paths>({ baseUrl, headers }),
  };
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
