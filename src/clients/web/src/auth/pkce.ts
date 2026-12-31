import { gatewayHref } from "@jjdevhub/api-client/client";
import { webClientId } from "@jjdevhub/api-client/token";

export const developmentRedirect = "http://localhost:5173/callback";

export const productionRedirect = "https://jjdevhub.com/callback";

export const homePath = "/pl";

const scope = "openid profile email roles offline_access";

const blockedPaths = ["/login", "/register", "/callback"];

export function redirectUri(development: boolean): string {
  if (development) {
    return developmentRedirect;
  }

  return productionRedirect;
}

export function createVerifier(): string {
  const bytes = new Uint8Array(32);
  crypto.getRandomValues(bytes);
  return base64Url(bytes);
}

export async function codeChallenge(verifier: string): Promise<string> {
  const digest = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(verifier));
  return base64Url(new Uint8Array(digest));
}

export function returnPath(value: string | null): string {
  if (value === null || value.length === 0) {
    return homePath;
  }

  if (!value.startsWith("/") || value.startsWith("//") || value.includes("\\") || value.includes(":")) {
    return homePath;
  }

  const path = value.split("?")[0] ?? value;
  if (blockedPaths.includes(path)) {
    return homePath;
  }

  return value;
}

export function authorizeUrl(input: {
  baseUrl: string;
  redirect: string;
  challenge: string;
  state: string;
}): string {
  const url = new URL(gatewayHref("/connect/authorize", input.baseUrl));
  url.searchParams.set("client_id", webClientId);
  url.searchParams.set("redirect_uri", input.redirect);
  url.searchParams.set("response_type", "code");
  url.searchParams.set("scope", scope);
  url.searchParams.set("code_challenge", input.challenge);
  url.searchParams.set("code_challenge_method", "S256");
  url.searchParams.set("state", input.state);
  return url.toString();
}

function base64Url(bytes: Uint8Array): string {
  let binary = "";
  for (const byte of bytes) {
    binary += String.fromCharCode(byte);
  }

  return btoa(binary).replaceAll("+", "-").replaceAll("/", "_").replaceAll("=", "");
}
