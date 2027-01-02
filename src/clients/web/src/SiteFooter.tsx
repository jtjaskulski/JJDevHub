import { Link } from "react-router";
import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { Logo } from "./Logo";

type SiteFooterProps = {
  locale: Locale;
  localePath: string;
  signedIn: boolean;
};

export function SiteFooter({ locale, localePath, signedIn }: SiteFooterProps) {
  const pages = [
    { key: "nav.cv", to: `${localePath}/cv` },
    { key: "nav.courses", to: `${localePath}/courses` },
    { key: "nav.notes", to: `${localePath}/notes` },
    { key: "nav.contact", to: `${localePath}/contact` },
  ];
  const account = signedIn ? [] : [{ key: "nav.login", to: "/login" }];
  const links = [...pages, ...account, { key: "nav.intranet", to: "/intranet" }];

  return (
    <footer className="site-footer">
      <Logo name={translate(locale, "brand.name")} />
      <nav aria-label={translate(locale, "footer.links")}>
        {links.map((link) => (
          <Link key={link.key} to={link.to}>
            {translate(locale, link.key)}
          </Link>
        ))}
      </nav>
    </footer>
  );
}
