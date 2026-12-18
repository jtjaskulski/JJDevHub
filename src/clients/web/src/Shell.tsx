import { useEffect } from "react";
import { Link, Outlet, useParams } from "react-router";
import { resolveLocale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { Footer } from "./Footer";
import { LanguageSwitch } from "./LanguageSwitch";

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

export function Shell() {
  const { lang } = useParams();
  const locale = resolveLocale(lang);
  const localePath = lang === "pl" || lang === "en" ? `/${lang}` : "/pl";

  useEffect(() => {
    document.documentElement.lang = locale;
  }, [locale]);

  return (
    <div className="flex min-h-svh flex-col bg-canvas font-sans text-ink">
      <div className="h-xs bg-accent" />
      <header className="flex flex-wrap items-center gap-lg px-lg py-md">
        <nav className="flex flex-wrap gap-lg">
          {links.map((link) => (
            <Link key={link.key} to={link.href(localePath)}>
              {translate(locale, link.key)}
            </Link>
          ))}
        </nav>
        <LanguageSwitch />
      </header>
      <main className="flex-1 px-lg py-md">
        <Outlet />
      </main>
      <Footer locale={locale} />
    </div>
  );
}
