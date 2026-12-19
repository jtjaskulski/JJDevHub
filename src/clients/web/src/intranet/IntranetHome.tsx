import { Link } from "react-router";
import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";

export function IntranetHome() {
  const locale = usePageLocale();
  return (
    <>
      <h1>{translate(locale, "nav.intranet")}</h1>
      <ul>
        <li>
          <Link to="/intranet/cv">{translate(locale, "nav.cv")}</Link>
        </li>
        <li>
          <Link to="/intranet/news">{translate(locale, "nav.notes")}</Link>
        </li>
        <li>
          <Link to="/intranet/courses">{translate(locale, "nav.courses")}</Link>
        </li>
        <li>
          <Link to="/intranet/contact/students">{translate(locale, "inbox.students.title")}</Link>
        </li>
        <li>
          <Link to="/intranet/contact/recruiters">{translate(locale, "inbox.recruiters.title")}</Link>
        </li>
      </ul>
    </>
  );
}