import { type KeyboardEvent, useRef, useState } from "react";
import { NavLink, useLocation } from "react-router";
import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { LanguageSwitch } from "./LanguageSwitch";
import { ThemeSwitch } from "./ThemeSwitch";

type SiteNavProps = {
  locale: Locale;
  localePath: string;
  signedIn: boolean;
  onLogout: () => void;
};

const menuId = "site-menu";

const pages = [
  { key: "nav.cv", path: "/cv" },
  { key: "nav.courses", path: "/courses" },
  { key: "nav.notes", path: "/notes" },
];

export function SiteNav({ locale, localePath, signedIn, onLogout }: SiteNavProps) {
  const { pathname } = useLocation();
  const [openedAt, setOpenedAt] = useState<string | null>(null);
  const toggle = useRef<HTMLButtonElement>(null);
  const open = openedAt === pathname;
  const close = () => setOpenedAt(null);

  function onKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    if (event.key !== "Escape" || !open) {
      return;
    }

    close();
    toggle.current?.focus();
  }

  const links = pages.map((page) => (
    <NavLink key={page.key} to={`${localePath}${page.path}`} onClick={close}>
      {translate(locale, page.key)}
    </NavLink>
  ));
  const account = signedIn ? (
    <>
      <NavLink to="/intranet" onClick={close}>
        {translate(locale, "nav.intranet")}
      </NavLink>
      <button type="button" className="tool-button" onClick={onLogout}>
        {translate(locale, "nav.logout")}
      </button>
    </>
  ) : null;

  return (
    <div className="site-nav" onKeyDown={onKeyDown}>
      <nav id={menuId} className="site-menu" data-open={open} aria-label={translate(locale, "nav.menu")}>
        {links}
        {account}
        <NavLink className="button" to={`${localePath}/contact`} onClick={close}>
          {translate(locale, "nav.contact")}
        </NavLink>
      </nav>
      <div className="shell-tools">
        <LanguageSwitch />
        <ThemeSwitch locale={locale} />
        <button
          ref={toggle}
          type="button"
          className="tool-button menu-toggle"
          aria-expanded={open}
          aria-controls={menuId}
          onClick={() => setOpenedAt(open ? null : pathname)}
        >
          {translate(locale, "nav.menu")}
        </button>
      </div>
    </div>
  );
}
