import { useEffect } from "react";
import { useLocation } from "react-router";
import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";

export function DocumentTitle({ locale }: { locale: Locale }) {
  const location = useLocation();
  const title = titleForPath(location.pathname, locale);

  useEffect(() => {
    document.title = title;
    setDescription(translate(locale, "meta.description"));
  }, [title, locale]);

  return null;
}

function titleForPath(pathname: string, locale: Locale): string {
  const brand = translate(locale, "meta.title");
  const leaf = leafTitle(pathname, locale);
  if (leaf === null) {
    return brand;
  }

  return `${leaf} · ${brand}`;
}

function leafTitle(pathname: string, locale: Locale): string | null {
  if (pathname === "/login") {
    return translate(locale, "nav.login");
  }

  if (pathname === "/register") {
    return translate(locale, "nav.register");
  }

  if (pathname === "/intranet" || pathname.startsWith("/intranet/")) {
    return translate(locale, "nav.intranet");
  }

  if (pathname === "/pl" || pathname === "/en") {
    return translate(locale, "nav.home");
  }

  if (pathname.endsWith("/cv")) {
    return translate(locale, "nav.cv");
  }

  if (pathname.includes("/courses")) {
    return translate(locale, "nav.courses");
  }

  if (pathname.includes("/notes")) {
    return translate(locale, "nav.notes");
  }

  if (pathname.includes("/contact")) {
    return translate(locale, "nav.contact");
  }

  if (pathname.includes("/technologies/")) {
    return translate(locale, "nav.cv");
  }

  return null;
}

function setDescription(description: string): void {
  let meta = document.querySelector("meta[name=\"description\"]");
  if (meta === null) {
    meta = document.createElement("meta");
    meta.setAttribute("name", "description");
    document.head.append(meta);
  }

  meta.setAttribute("content", description);
}
