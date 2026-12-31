import { tokens } from "@jjdevhub/theme";

export type ThemeName = "day" | "night";
export type ThemePreference = ThemeName | "system";

const storageKey = "jj-theme";
const listeners = new Set<() => void>();

export function readPreference(): ThemePreference {
  const stored = window.localStorage.getItem(storageKey);
  if (stored === "day" || stored === "night" || stored === "system") {
    return stored;
  }

  return "system";
}

export function resolveTheme(preference: ThemePreference): ThemeName {
  if (preference === "day" || preference === "night") {
    return preference;
  }

  if (typeof window.matchMedia === "function" && window.matchMedia("(prefers-color-scheme: dark)").matches) {
    return "night";
  }

  return "day";
}

export function currentTheme(): ThemeName {
  const marked = document.documentElement.dataset.theme;
  if (marked === "day" || marked === "night") {
    return marked;
  }

  return resolveTheme(readPreference());
}

export function applyTheme(theme: ThemeName): void {
  document.documentElement.dataset.theme = theme;
  document.documentElement.style.colorScheme = theme === "night" ? "dark" : "light";
  const palette = theme === "night" ? tokens.color.night : tokens.color.day;
  setMetaColor(palette.canvas);
}

export function setPreference(preference: ThemePreference): void {
  window.localStorage.setItem(storageKey, preference);
  applyTheme(resolveTheme(preference));
  for (const listener of listeners) {
    listener();
  }
}

export function subscribeTheme(listener: () => void): () => void {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

export function bootTheme(): void {
  applyTheme(resolveTheme(readPreference()));
  if (typeof window.matchMedia !== "function") {
    return;
  }

  const media = window.matchMedia("(prefers-color-scheme: dark)");
  media.addEventListener("change", () => {
    if (readPreference() !== "system") {
      return;
    }

    applyTheme(resolveTheme("system"));
    for (const listener of listeners) {
      listener();
    }
  });
}

function setMetaColor(canvas: string): void {
  let meta = document.querySelector("meta[name=\"theme-color\"]");
  if (meta === null) {
    meta = document.createElement("meta");
    meta.setAttribute("name", "theme-color");
    document.head.append(meta);
  }

  meta.setAttribute("content", canvas);
}
