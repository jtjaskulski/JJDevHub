import { type Locale } from "./locale";
import en from "./en.json" with { type: "json" };
import pl from "./pl.json" with { type: "json" };

const catalogs = { pl, en };

export function translate(locale: Locale, key: string): string {
  const catalog = catalogs[locale];
  if (!Object.hasOwn(catalog, key)) {
    return key;
  }

  return catalog[key as keyof typeof catalog];
}
