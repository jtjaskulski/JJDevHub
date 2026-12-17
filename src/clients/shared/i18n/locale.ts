const locales = ["pl", "en"] as const;

export type Locale = (typeof locales)[number];

export function resolveLocale(code: string | undefined): Locale {
  if (code === "pl" || code === "en") {
    return code;
  }

  return "pl";
}
