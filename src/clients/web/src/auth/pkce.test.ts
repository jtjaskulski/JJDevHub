import { afterEach, expect, it, vi } from "vitest";
import { authorizeUrl, codeChallenge, developmentRedirect, productionRedirect, redirectUri, returnPath } from "./pkce";
import {
  beginLogin,
  clearSession,
  completeLogin,
  loginPathAfterUnauthorized,
  pkceNextKey,
  pkceStateKey,
  pkceVerifierKey,
  readAccessToken,
  refreshStorageKey,
  restoreSession,
} from "./session";

afterEach(() => {
  clearSession();
  sessionStorage.clear();
  localStorage.clear();
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

it("external_next_is_rejected", () => {
  expect(returnPath("https://evil.example")).toBe("/pl");
  expect(returnPath(null)).toBe("/pl");
});

it("relative_next_is_kept", () => {
  expect(returnPath("/pl/courses")).toBe("/pl/courses");
});

it("owner_login_without_intranet_next_goes_to_intranet", async () => {
  await beginLogin(null);
  const state = sessionStorage.getItem(pkceStateKey);
  expect(state).not.toBeNull();
  if (state === null) {
    return;
  }

  vi.stubGlobal("fetch", async () => tokenResponse(roleToken("owner"), "refresh-owner"));
  const result = await completeLogin("auth-code", state);

  expect(result).toEqual({ ok: true, next: "/intranet" });
});

it("owner_login_keeps_intranet_deep_link", async () => {
  await beginLogin("/intranet/cv");
  const state = sessionStorage.getItem(pkceStateKey);
  expect(state).not.toBeNull();
  if (state === null) {
    return;
  }

  vi.stubGlobal("fetch", async () => tokenResponse(roleToken("owner"), "refresh-owner"));
  const result = await completeLogin("auth-code", state);

  expect(result).toEqual({ ok: true, next: "/intranet/cv" });
});

it("student_login_without_next_goes_home", async () => {
  await beginLogin(null);
  const state = sessionStorage.getItem(pkceStateKey);
  expect(state).not.toBeNull();
  if (state === null) {
    return;
  }

  vi.stubGlobal("fetch", async () => tokenResponse(roleToken("student"), "refresh-student"));
  const result = await completeLogin("auth-code", state);

  expect(result).toEqual({ ok: true, next: "/pl" });
});

it("protocol_relative_next_is_rejected", () => {
  expect(returnPath("//evil.example")).toBe("/pl");
});

it("backslash_next_is_rejected", () => {
  expect(returnPath("/\\evil")).toBe("/pl");
});

it("rfc7636_s256_vector", async () => {
  const challenge = await codeChallenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk");
  expect(challenge).toBe("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM");
});

it("authorize_url_has_s256_and_no_client_secret", () => {
  const url = new URL(
    authorizeUrl({
      baseUrl: "http://127.0.0.1:8080",
      redirect: developmentRedirect,
      challenge: "abc",
      state: "state-1",
    }),
  );

  expect(url.pathname).toBe("/connect/authorize");
  expect(url.searchParams.get("client_id")).toBe("jjdevhub-web");
  expect(url.searchParams.get("code_challenge_method")).toBe("S256");
  expect(url.searchParams.get("code_challenge")).toBe("abc");
  expect(url.searchParams.get("redirect_uri")).toBe(developmentRedirect);
  expect(url.searchParams.get("response_type")).toBe("code");
  expect(url.searchParams.get("scope")).toContain("offline_access");
  expect(url.searchParams.get("state")).toBe("state-1");
  expect(url.search.includes("secret")).toBe(false);
  expect(url.search.includes("password")).toBe(false);
});

it("redirect_uri_follows_the_build", () => {
  expect(redirectUri(true)).toBe(developmentRedirect);
  expect(redirectUri(false)).toBe(productionRedirect);
  expect(productionRedirect).toBe("https://jjdevhub.com/callback");
});

it("authorize_url_uses_the_page_origin_when_the_base_is_empty", () => {
  const url = new URL(
    authorizeUrl({
      baseUrl: "",
      redirect: productionRedirect,
      challenge: "abc",
      state: "state-1",
    }),
  );

  expect(url.origin).toBe(window.location.origin);
  expect(url.pathname).toBe("/connect/authorize");
  expect(url.searchParams.get("redirect_uri")).toBe(productionRedirect);
});

it("login_keeps_next_out_of_the_authorize_url", async () => {
  const url = new URL(await beginLogin("/pl/courses"));

  expect(url.searchParams.get("redirect_uri")).toBe(developmentRedirect);
  expect(url.search.includes("pl/courses")).toBe(false);
  expect(sessionStorage.getItem(pkceNextKey)).toBe("/pl/courses");
});

it("access_token_is_not_written_to_local_storage", async () => {
  const access = "access-token-value";
  const refresh = "refresh-token-value";
  const writes: string[] = [];
  const original = Storage.prototype.setItem;
  const spy = vi.spyOn(Storage.prototype, "setItem").mockImplementation(function (this: Storage, key: string, value: string) {
    writes.push(`${key}:${value}`);
    original.call(this, key, value);
  });

  try {
    await beginLogin("/pl/courses");
    const state = sessionStorage.getItem(pkceStateKey);
    expect(state).not.toBeNull();
    if (state === null) {
      return;
    }

    vi.stubGlobal("fetch", async () => tokenResponse(access, refresh));
    const result = await completeLogin("auth-code", state);

    expect(result).toEqual({ ok: true, next: "/pl/courses" });
    expect(writes.filter((item) => item.includes(access))).toHaveLength(0);
    expect(localStorage.getItem(refreshStorageKey)).toBeNull();
    expect(sessionStorage.getItem(refreshStorageKey)).toBe(refresh);
    expect(sessionStorage.getItem(pkceVerifierKey)).toBeNull();
    expect(readAccessToken()).toBe(access);
  } finally {
    spy.mockRestore();
  }
});

it("verifier_is_removed_after_exchange", async () => {
  await beginLogin("/pl");
  const state = sessionStorage.getItem(pkceStateKey);
  expect(state).not.toBeNull();
  if (state === null) {
    return;
  }

  vi.stubGlobal(
    "fetch",
    async () =>
      new Response(JSON.stringify({ error: "invalid_grant" }), {
        status: 400,
        headers: { "content-type": "application/json" },
      }),
  );
  const result = await completeLogin("auth-code", state);

  expect(result).toEqual({ ok: false });
  expect(sessionStorage.getItem(pkceVerifierKey)).toBeNull();
  expect(readAccessToken()).toBeNull();
});

it("second_exchange_of_the_same_code_is_not_repeated", async () => {
  await beginLogin("/pl");
  const state = sessionStorage.getItem(pkceStateKey);
  expect(state).not.toBeNull();
  if (state === null) {
    return;
  }

  let calls = 0;
  vi.stubGlobal("fetch", async () => {
    calls += 1;
    return tokenResponse("access-2", "refresh-2");
  });
  const first = completeLogin("same-code", state);
  const second = completeLogin("same-code", state);
  const results = await Promise.all([first, second]);

  expect(calls).toBe(1);
  expect(results[0]).toEqual(results[1]);
  expect(sessionStorage.getItem(pkceVerifierKey)).toBeNull();
});

it("state_mismatch_does_not_exchange", async () => {
  sessionStorage.setItem(pkceVerifierKey, "verifier-1");
  sessionStorage.setItem(pkceStateKey, "expected");
  let calls = 0;
  vi.stubGlobal("fetch", async () => {
    calls += 1;
    return tokenResponse("access", "refresh");
  });

  const result = await completeLogin("code-1", "other");

  expect(result).toEqual({ ok: false });
  expect(calls).toBe(0);
  expect(sessionStorage.getItem(pkceVerifierKey)).toBeNull();
});

it("refresh_replaces_the_stored_refresh_token", async () => {
  sessionStorage.setItem(refreshStorageKey, "old-refresh");
  vi.stubGlobal("fetch", async (_input: RequestInfo | URL, init?: RequestInit) => {
    const body = init?.body instanceof URLSearchParams ? init.body.toString() : "";
    expect(body).toContain("grant_type=refresh_token");
    expect(body).toContain("old-refresh");
    expect(body.includes("secret")).toBe(false);
    return tokenResponse("new-access", "new-refresh");
  });

  expect(await restoreSession()).toBe(true);
  expect(sessionStorage.getItem(refreshStorageKey)).toBe("new-refresh");
  expect(readAccessToken()).toBe("new-access");
  expect(localStorage.getItem(refreshStorageKey)).toBeNull();
});

it("refresh_without_a_new_token_clears_the_session", async () => {
  sessionStorage.setItem(refreshStorageKey, "old-refresh");
  vi.stubGlobal(
    "fetch",
    async () =>
      new Response(JSON.stringify({ access_token: "only-access" }), {
        status: 200,
        headers: { "content-type": "application/json" },
      }),
  );

  expect(await restoreSession()).toBe(false);
  expect(sessionStorage.getItem(refreshStorageKey)).toBeNull();
  expect(readAccessToken()).toBeNull();
});

it("unauthorized_clears_the_session", async () => {
  sessionStorage.setItem(refreshStorageKey, "old-refresh");
  vi.stubGlobal("fetch", async () => tokenResponse("access-token-value", "refresh-token-value"));
  expect(await restoreSession()).toBe(true);

  const path = loginPathAfterUnauthorized("/pl/courses");

  expect(path).toBe("/login?next=%2Fpl%2Fcourses");
  expect(readAccessToken()).toBeNull();
  expect(sessionStorage.getItem(refreshStorageKey)).toBeNull();
  expect(loginPathAfterUnauthorized("https://evil.example")).toBe("/login?next=%2Fpl");
  expect(loginPathAfterUnauthorized("/login")).toBe("/login?next=%2Fpl");
});

function tokenResponse(access: string, refresh: string): Response {
  return new Response(JSON.stringify({ access_token: access, refresh_token: refresh }), {
    status: 200,
    headers: { "content-type": "application/json" },
  });
}

function roleToken(role: string): string {
  const header = btoa(JSON.stringify({ alg: "none" })).replaceAll("=", "");
  const payload = btoa(JSON.stringify({ role })).replaceAll("+", "-").replaceAll("/", "_").replaceAll("=", "");
  return `${header}.${payload}.sig`;
}
