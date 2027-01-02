import { bindAccessToken, bindRefresh, gatewayBase, gatewayHref } from "@jjdevhub/api-client/client";
import {
  discoverEndSession,
  exchangeAuthorizationCode,
  isTokenPair,
  refreshAccessToken,
  type TokenPair,
} from "@jjdevhub/api-client/token";
import { authorizeUrl, codeChallenge, createVerifier, redirectUri, returnPath } from "./pkce";

export const pkceVerifierKey = "jjdevhub.pkce.verifier";

export const pkceStateKey = "jjdevhub.pkce.state";

export const pkceNextKey = "jjdevhub.pkce.next";

export const refreshStorageKey = "jjdevhub.refresh";

export type LoginResult =
  | {
      ok: true;
      next: string;
    }
  | {
      ok: false;
    };

const listeners = new Set<() => void>();

const exchanges = new Map<string, Promise<LoginResult>>();

let accessToken: string | null = null;

let generation = 0;

let refreshTask: Promise<boolean> | null = null;

export function subscribeSession(listener: () => void): () => void {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

export function hasSession(): boolean {
  return accessToken !== null || readRefresh() !== null;
}

export function readAccessToken(): string | null {
  return accessToken;
}

export function readRole(): string | null {
  if (accessToken === null) {
    return null;
  }

  return roleClaim(accessToken);
}

export function loginPathAfterUnauthorized(pathname: string): string {
  clearSession();
  const next = returnPath(pathname);
  return `/login?next=${encodeURIComponent(next)}`;
}

export async function beginLogin(next: string | null): Promise<string> {
  const verifier = createVerifier();
  const state = createVerifier();
  const challenge = await codeChallenge(verifier);
  sessionStorage.setItem(pkceVerifierKey, verifier);
  sessionStorage.setItem(pkceStateKey, state);
  sessionStorage.setItem(pkceNextKey, returnPath(next));
  return authorizeUrl({
    baseUrl: gatewayBase(),
    redirect: redirectUri(import.meta.env.DEV),
    challenge,
    state,
  });
}

export function authorizeReturnUrl(authorize: string): string {
  const url = new URL(authorize, "http://127.0.0.1");
  return url.pathname + url.search;
}

export function localAuthorizeReturn(value: string | null): string | null {
  if (value === null || !value.startsWith("/connect/authorize")) {
    return null;
  }

  if (value.startsWith("//") || value.includes("\\") || value.includes("://")) {
    return null;
  }

  return value;
}

export function postAccountLogin(email: string, password: string, returnUrl: string): void {
  const form = document.createElement("form");
  form.method = "post";
  form.action = gatewayHref("/identity/account/login");
  form.acceptCharset = "utf-8";
  appendHidden(form, "email", email);
  appendHidden(form, "password", password);
  appendHidden(form, "returnUrl", returnUrl);
  document.body.append(form);
  form.submit();
}

function appendHidden(form: HTMLFormElement, name: string, value: string): void {
  const input = document.createElement("input");
  input.type = "hidden";
  input.name = name;
  input.value = value;
  form.append(input);
}

export function completeLogin(code: string, state: string): Promise<LoginResult> {
  const existing = exchanges.get(code);
  if (existing !== undefined) {
    return existing;
  }

  const task = exchangeOnce(code, state);
  exchanges.set(code, task);
  return task;
}

export function restoreSession(): Promise<boolean> {
  if (accessToken !== null) {
    return Promise.resolve(true);
  }

  return refreshSession();
}

export function refreshSession(): Promise<boolean> {
  const refresh = readRefresh();
  if (refresh === null) {
    return Promise.resolve(false);
  }

  if (refreshTask !== null) {
    return refreshTask;
  }

  const stamp = generation;
  const task = refreshOnce(refresh, stamp);
  refreshTask = task;
  return task.finally(() => {
    if (refreshTask === task) {
      refreshTask = null;
    }
  });
}

export async function logout(): Promise<string | null> {
  clearSession();
  return discoverEndSession();
}

export function clearSession(): void {
  generation += 1;
  accessToken = null;
  refreshTask = null;
  exchanges.clear();
  sessionStorage.removeItem(refreshStorageKey);
  sessionStorage.removeItem(pkceVerifierKey);
  sessionStorage.removeItem(pkceStateKey);
  sessionStorage.removeItem(pkceNextKey);
  emit();
}

export function installSessionReader(): void {
  bindAccessToken(readAccessToken);
  bindRefresh(refreshSession);
}

async function exchangeOnce(code: string, state: string): Promise<LoginResult> {
  const stamp = generation;
  const expected = sessionStorage.getItem(pkceStateKey);
  const verifier = sessionStorage.getItem(pkceVerifierKey);
  const next = returnPath(sessionStorage.getItem(pkceNextKey));
  sessionStorage.removeItem(pkceVerifierKey);
  sessionStorage.removeItem(pkceStateKey);
  sessionStorage.removeItem(pkceNextKey);
  if (verifier === null || expected === null || expected !== state) {
    return { ok: false };
  }

  const tokens = await exchangeAuthorizationCode({
    code,
    verifier,
    redirectUri: redirectUri(import.meta.env.DEV),
  });
  if (stamp !== generation || !isTokenPair(tokens)) {
    return { ok: false };
  }

  storeTokens(tokens);
  return { ok: true, next: destinationAfterLogin(next) };
}

function destinationAfterLogin(next: string): string {
  if (readRole() !== "owner") {
    return next;
  }

  const path = next.split("?")[0] ?? next;
  if (path === "/intranet" || path.startsWith("/intranet/")) {
    return next;
  }

  return "/intranet";
}

async function refreshOnce(refresh: string, stamp: number): Promise<boolean> {
  const tokens = await refreshAccessToken(refresh);
  if (stamp !== generation || !isTokenPair(tokens)) {
    if (stamp === generation) {
      clearSession();
    }

    return false;
  }

  storeTokens(tokens);
  return true;
}

function storeTokens(tokens: TokenPair): void {
  accessToken = tokens.accessToken;
  sessionStorage.setItem(refreshStorageKey, tokens.refreshToken);
  emit();
}

function readRefresh(): string | null {
  const refresh = sessionStorage.getItem(refreshStorageKey);
  if (refresh === null || refresh.length === 0) {
    return null;
  }

  return refresh;
}

function emit(): void {
  for (const listener of listeners) {
    listener();
  }
}

function roleClaim(token: string): string | null {
  const payload = token.split(".")[1];
  if (payload === undefined || payload.length === 0) {
    return null;
  }

  try {
    const parsed: unknown = JSON.parse(decodeBase64Url(payload));
    if (!isRecord(parsed)) {
      return null;
    }

    const role = parsed.role;
    if (role !== "student" && role !== "owner") {
      return null;
    }

    return role;
  } catch (error) {
    if (error instanceof SyntaxError || error instanceof DOMException) {
      return null;
    }

    throw error;
  }
}

function decodeBase64Url(value: string): string {
  const base64 = value.replaceAll("-", "+").replaceAll("_", "/");
  const padding = (4 - (base64.length % 4)) % 4;
  const binary = atob(`${base64}${"=".repeat(padding)}`);
  const bytes = new Uint8Array(binary.length);
  for (let index = 0; index < binary.length; index += 1) {
    bytes[index] = binary.charCodeAt(index);
  }

  return new TextDecoder().decode(bytes);
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}
