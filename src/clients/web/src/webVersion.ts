const developmentVersion = "web-v0.0.0";

export function webVersionFrom(value: string | undefined): string {
  if (typeof value === "string" && value.length > 0) {
    return value;
  }

  return developmentVersion;
}

export function webVersion(): string {
  return webVersionFrom(import.meta.env.VITE_WEB_VERSION);
}
