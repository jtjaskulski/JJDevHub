import { useSyncExternalStore } from "react";
import { translate } from "@jjdevhub/i18n/translate";
import { type Locale } from "@jjdevhub/i18n/locale";
import { currentTheme, setPreference, subscribeTheme } from "./theme";

export function ThemeSwitch({ locale }: { locale: Locale }) {
  const theme = useSyncExternalStore(subscribeTheme, currentTheme, currentTheme);
  const next = theme === "day" ? "night" : "day";
  const label = next === "day" ? translate(locale, "theme.day") : translate(locale, "theme.night");

  return (
    <button
      type="button"
      className="theme-switch"
      onClick={() => {
        setPreference(next);
      }}
    >
      {label}
    </button>
  );
}
