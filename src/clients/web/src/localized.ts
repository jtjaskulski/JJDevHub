import { type Locale } from "@jjdevhub/i18n/locale";

export function localized(locale: Locale, polish: string, english: string): string {
  if (locale === "en") {
    return english;
  }

  return polish;
}
