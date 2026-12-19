import { gatewayBase } from "@jjdevhub/api-client/client";

export function inboxStreamUrl(token: string): string {
  const url = new URL("/contact/inquiries/stream", `${gatewayBase()}/`);
  url.searchParams.set("access_token", token);
  return url.toString();
}

export function inquiryKind(data: string): "student" | "recruiter" | null {
  try {
    const parsed: unknown = JSON.parse(data);
    if (!isRecord(parsed)) {
      return null;
    }

    if (parsed.kind === "student" || parsed.kind === "recruiter") {
      return parsed.kind;
    }

    return null;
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