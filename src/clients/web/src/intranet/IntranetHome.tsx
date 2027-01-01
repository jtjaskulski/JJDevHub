import { Link } from "react-router";
import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";

type HomeLink = {
  to: string;
  key: string;
};

const links: HomeLink[] = [
  { to: "/intranet/cv", key: "nav.cv" },
  { to: "/intranet/news", key: "nav.notes" },
  { to: "/intranet/courses", key: "nav.courses" },
  { to: "/intranet/catalog", key: "intranet.catalog" },
  { to: "/intranet/contact/students", key: "inbox.students.title" },
  { to: "/intranet/contact/recruiters", key: "inbox.recruiters.title" },
  { to: "/intranet/invites", key: "intranet.invites" },
];

export function IntranetHome() {
  const locale = usePageLocale();
  return (
    <>
      <h1>{translate(locale, "nav.intranet")}</h1>
      <ul className="card-grid">
        {links.map((link) => (
          <li key={link.to} className="card">
            <Link to={link.to}>{translate(locale, link.key)}</Link>
          </li>
        ))}
      </ul>
    </>
  );
}
