import { useEffect, useSyncExternalStore } from "react";
import { Link, Outlet, useLocation, useNavigate, useParams } from "react-router";
import { resolveLocale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { homePath } from "./auth/pkce";
import { hasSession, logout, subscribeSession } from "./auth/session";
import { DocumentTitle } from "./DocumentTitle";
import { Footer } from "./Footer";
import { Logo } from "./Logo";
import { SiteFooter } from "./SiteFooter";
import { SiteNav } from "./SiteNav";

export function Shell() {
  const { lang } = useParams();
  const location = useLocation();
  const navigate = useNavigate();
  const signedIn = useSyncExternalStore(subscribeSession, hasSession, hasSession);
  const locale = resolveLocale(lang);
  const localePath = lang === "pl" || lang === "en" ? `/${lang}` : "/pl";

  useEffect(() => {
    document.documentElement.lang = locale;
  }, [locale]);

  async function onLogout() {
    const end = await logout();
    if (end !== null) {
      window.location.assign(end);
      return;
    }

    navigate(homePath);
  }

  const footer = showsVersions(location.pathname) ? (
    <Footer locale={locale} />
  ) : (
    <SiteFooter locale={locale} localePath={localePath} signedIn={signedIn} />
  );

  return (
    <div className="shell bg-canvas font-sans text-ink">
      <DocumentTitle locale={locale} />
      <a className="skip-link button" href="#content">
        {translate(locale, "skip.content")}
      </a>
      <header className="shell-header">
        <Link className="brand" to={localePath}>
          <Logo name={translate(locale, "brand.name")} />
        </Link>
        <SiteNav locale={locale} localePath={localePath} signedIn={signedIn} onLogout={() => void onLogout()} />
      </header>
      <main id="content" className="shell-main">
        <Outlet />
      </main>
      {footer}
    </div>
  );
}

function showsVersions(pathname: string): boolean {
  if (pathname === "/login" || pathname === "/callback") {
    return true;
  }

  return pathname === "/intranet" || pathname.startsWith("/intranet/");
}
