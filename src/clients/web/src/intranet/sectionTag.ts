export function sectionTag(version: number | string): string | null {
  const parsed = typeof version === "number" ? version : Number(version);
  if (!Number.isInteger(parsed) || parsed < 1) {
    return null;
  }

  return `"v${parsed}"`;
}

export function readEtag(response: Response): string | null {
  const etag = response.headers.get("ETag");
  if (etag === null || etag.length === 0) {
    return null;
  }

  return etag;
}

export function requiredText(value: string | null | undefined): string | null {
  if (typeof value !== "string") {
    return null;
  }

  return value;
}

export function requiredOrder(value: number | string): number | null {
  const parsed = typeof value === "number" ? value : Number(value);
  if (!Number.isInteger(parsed)) {
    return null;
  }

  return parsed;
}