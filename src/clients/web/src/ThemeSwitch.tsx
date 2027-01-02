import { useSyncExternalStore } from "react";
import { translate } from "@jjdevhub/i18n/translate";
import { type Locale } from "@jjdevhub/i18n/locale";
import { currentTheme, setPreference, subscribeTheme } from "./theme";

const sun = "M12 7.5a4.5 4.5 0 1 0 0 9 4.5 4.5 0 0 0 0-9ZM12 2v2.5M12 19.5V22M2 12h2.5M19.5 12H22M4.9 4.9l1.8 1.8M17.3 17.3l1.8 1.8M4.9 19.1l1.8-1.8M17.3 6.7l1.8-1.8";
const moon = "M20 14.5A8.5 8.5 0 0 1 9.5 4 8.5 8.5 0 1 0 20 14.5Z";

export function ThemeSwitch({ locale }: { locale: Locale }) {
  const theme = useSyncExternalStore(subscribeTheme, currentTheme, currentTheme);
  const next = theme === "day" ? "night" : "day";
  const label = next === "day" ? translate(locale, "theme.day") : translate(locale, "theme.night");

  return (
    <button
      type="button"
      className="theme-switch"
      aria-label={label}
      title={label}
      onClick={() => setPreference(next)}
    >
      <svg viewBox="0 0 24 24" aria-hidden="true">
        <path d={next === "day" ? sun : moon} />
      </svg>
    </button>
  );
}
