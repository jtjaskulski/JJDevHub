import { afterEach, expect, it, vi } from "vitest";
import { discoverEndSession, exchangeAuthorizationCode, refreshAccessToken } from "./token";

afterEach(() => {
  vi.unstubAllGlobals();
});

it("authorization_code_exchange_posts_the_verifier", async () => {
  let body = "";
  let url = "";
  vi.stubGlobal("fetch", async (input: RequestInfo | URL, init?: RequestInit) => {
    url = input instanceof Request ? input.url : input.toString();
    body = init?.body instanceof URLSearchParams ? init.body.toString() : "";
    return new Response(JSON.stringify({ access_token: "access-1", refresh_token: "refresh-1" }), {
      status: 200,
      headers: { "content-type": "application/json" },
    });
  });

  const tokens = await exchangeAuthorizationCode({
    code: "code-1",
    verifier: "verifier-1",
    redirectUri: "http://localhost:5173/callback",
  });

  expect(url).toContain("/connect/token");
  expect(body).toContain("grant_type=authorization_code");
  expect(body).toContain("code_verifier=verifier-1");
  expect(body).toContain("client_id=jjdevhub-web");
  expect(body.includes("secret")).toBe(false);
  expect("accessToken" in tokens ? tokens.accessToken : "").toBe("access-1");
  expect("refreshToken" in tokens ? tokens.refreshToken : "").toBe("refresh-1");
});

it("refresh_posts_the_refresh_token", async () => {
  let body = "";
  vi.stubGlobal("fetch", async (_input: RequestInfo | URL, init?: RequestInit) => {
    body = init?.body instanceof URLSearchParams ? init.body.toString() : "";
    return new Response(JSON.stringify({ access_token: "access-2", refresh_token: "refresh-2" }), {
      status: 200,
      headers: { "content-type": "application/json" },
    });
  });

  const tokens = await refreshAccessToken("old-refresh");

  expect(body).toContain("grant_type=refresh_token");
  expect(body).toContain("refresh_token=old-refresh");
  expect(body.includes("secret")).toBe(false);
  expect("accessToken" in tokens ? tokens.accessToken : "").toBe("access-2");
  expect("refreshToken" in tokens ? tokens.refreshToken : "").toBe("refresh-2");
});

it("end_session_is_absent_when_discovery_has_no_endpoint", async () => {
  vi.stubGlobal(
    "fetch",
    async () =>
      new Response(JSON.stringify({ issuer: "http://127.0.0.1:8080" }), {
        status: 200,
        headers: { "content-type": "application/json" },
      }),
  );

  expect(await discoverEndSession()).toBeNull();
});

it("end_session_returns_the_discovered_url", async () => {
  vi.stubGlobal(
    "fetch",
    async () =>
      new Response(JSON.stringify({ end_session_endpoint: "http://127.0.0.1:8080/connect/logout" }), {
        status: 200,
        headers: { "content-type": "application/json" },
      }),
  );

  expect(await discoverEndSession()).toBe("http://127.0.0.1:8080/connect/logout");
});
