import { useEffect, useSyncExternalStore } from "react";
import { Link, Outlet, useLocation, useNavigate, useParams } from "react-router";
import { resolveLocale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { homePath } from "./auth/pkce";
import { hasSession, logout, subscribeSession } from "./auth/session";
import { DocumentTitle } from "./DocumentTitle";
import { Footer } from "./Footer";
import { LanguageSwitch } from "./LanguageSwitch";
import { ThemeSwitch } from "./ThemeSwitch";

type ShellLink = {
  key: string;
  href: (localePath: string) => string;
};

const links: ShellLink[] = [
  { key: "nav.home", href: (localePath) => localePath },
  { key: "nav.cv", href: (localePath) => `${localePath}/cv` },
  { key: "nav.courses", href: (localePath) => `${localePath}/courses` },
  { key: "nav.notes", href: (localePath) => `${localePath}/notes` },
  { key: "nav.contact", href: (localePath) => `${localePath}/contact` },
  { key: "nav.login", href: () => "/login" },
  { key: "nav.register", href: () => "/register" },
  { key: "nav.intranet", href: () => "/intranet" },
];

const guestOnly = new Set(["nav.login", "nav.register"]);

export function Shell() {
  const { lang } = useParams();
  const location = useLocation();
  const navigate = useNavigate();
  const signedIn = useSyncExternalStore(subscribeSession, hasSession, hasSession);
  const locale = resolveLocale(lang);
  const localePath = lang === "pl" || lang === "en" ? `/${lang}` : "/pl";
  const versionsVisible = showsVersions(location.pathname);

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

  const visibleLinks = links.filter((link) => !(signedIn && guestOnly.has(link.key)));
  const logoutButton = signedIn ? (
    <button type="button" className="tool-button" onClick={() => void onLogout()}>
      {translate(locale, "nav.logout")}
    </button>
  ) : null;

  return (
    <div className="shell bg-canvas font-sans text-ink">
      <DocumentTitle locale={locale} />
      <a className="skip-link button" href="#content">
        {translate(locale, "skip.content")}
      </a>
      <header className="shell-header">
        <Link className="brand" to={localePath}>
          {translate(locale, "brand.name")}
        </Link>
        <nav className="shell-nav" aria-label={translate(locale, "brand.name")}>
          {visibleLinks.map((link) => (
            <Link key={link.key} to={link.href(localePath)}>
              {translate(locale, link.key)}
            </Link>
          ))}
        </nav>
        <div className="shell-tools">
          <LanguageSwitch />
          <ThemeSwitch locale={locale} />
          {logoutButton}
        </div>
      </header>
      <main id="content" className="shell-main">
        <Outlet />
      </main>
      {versionsVisible ? <Footer locale={locale} /> : null}
    </div>
  );
}

function showsVersions(pathname: string): boolean {
  if (pathname === "/login" || pathname === "/callback") {
    return true;
  }

  return pathname === "/intranet" || pathname.startsWith("/intranet/");
}
