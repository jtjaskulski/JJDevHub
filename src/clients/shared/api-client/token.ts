import { gatewayBase } from "./client";

export const webClientId = "jjdevhub-web";

export type TokenPair = {
  accessToken: string;
  refreshToken: string;
};

export type TokenFailure = {
  error: string;
};

export type AuthorizationCode = {
  code: string;
  verifier: string;
  redirectUri: string;
};

export function isTokenPair(value: TokenPair | TokenFailure): value is TokenPair {
  return "accessToken" in value;
}

export async function exchangeAuthorizationCode(input: AuthorizationCode): Promise<TokenPair | TokenFailure> {
  return postToken({
    grant_type: "authorization_code",
    code: input.code,
    redirect_uri: input.redirectUri,
    client_id: webClientId,
    code_verifier: input.verifier,
  });
}

export async function refreshAccessToken(refreshToken: string): Promise<TokenPair | TokenFailure> {
  return postToken({
    grant_type: "refresh_token",
    refresh_token: refreshToken,
    client_id: webClientId,
  });
}

export async function discoverEndSession(): Promise<string | null> {
  try {
    const response = await fetch(gatewayUrl("/.well-known/openid-configuration"));
    if (!response.ok) {
      return null;
    }

    const payload = await readBody(response);
    if (!isRecord(payload)) {
      return null;
    }

    const endpoint = payload.end_session_endpoint;
    if (typeof endpoint !== "string") {
      return null;
    }

    if (!endpoint.startsWith("https://") && !endpoint.startsWith("http://")) {
      return null;
    }

    return endpoint;
  } catch (error) {
    if (error instanceof TypeError || error instanceof SyntaxError) {
      return null;
    }

    throw error;
  }
}

async function postToken(fields: Record<string, string>): Promise<TokenPair | TokenFailure> {
  try {
    const response = await fetch(gatewayUrl("/connect/token"), {
      method: "POST",
      headers: { "Content-Type": "application/x-www-form-urlencoded" },
      body: new URLSearchParams(fields),
    });
    const payload = await readBody(response);
    if (!response.ok) {
      return { error: readError(payload) };
    }

    const pair = readPair(payload);
    if (pair === null) {
      return { error: "token" };
    }

    return pair;
  } catch (error) {
    if (error instanceof TypeError) {
      return { error: "network" };
    }

    throw error;
  }
}

function gatewayUrl(path: string): string {
  return new URL(path, `${gatewayBase()}/`).toString();
}

async function readBody(response: Response): Promise<unknown> {
  try {
    return await response.json();
  } catch (error) {
    if (error instanceof SyntaxError && !response.ok) {
      return null;
    }

    throw error;
  }
}

function readPair(value: unknown): TokenPair | null {
  if (!isRecord(value)) {
    return null;
  }

  const accessToken = value.access_token;
  const refreshToken = value.refresh_token;
  if (typeof accessToken !== "string" || accessToken.length === 0) {
    return null;
  }

  if (typeof refreshToken !== "string" || refreshToken.length === 0) {
    return null;
  }

  return { accessToken, refreshToken };
}

function readError(value: unknown): string {
  if (!isRecord(value)) {
    return "token";
  }

  const error = value.error;
  if (typeof error === "string" && error.length > 0) {
    return error;
  }

  return "token";
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}
