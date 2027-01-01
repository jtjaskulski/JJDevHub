import { NavLink } from "react-router";
import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";

type NavItem = {
  to: string;
  key: string;
};

const items: NavItem[] = [
  { to: "/intranet", key: "nav.intranet" },
  { to: "/intranet/cv", key: "nav.cv" },
  { to: "/intranet/news", key: "nav.notes" },
  { to: "/intranet/courses", key: "nav.courses" },
  { to: "/intranet/catalog", key: "intranet.catalog" },
  { to: "/intranet/contact/students", key: "inbox.students.title" },
  { to: "/intranet/contact/recruiters", key: "inbox.recruiters.title" },
  { to: "/intranet/invites", key: "intranet.invites" },
];

export function IntranetNav() {
  const locale = usePageLocale();
  return (
    <nav className="intranet-nav" aria-label={translate(locale, "nav.intranet")}>
      {items.map((item) => (
        <NavLink key={item.to} to={item.to} end={item.to === "/intranet"}>
          {translate(locale, item.key)}
        </NavLink>
      ))}
    </nav>
  );
}
