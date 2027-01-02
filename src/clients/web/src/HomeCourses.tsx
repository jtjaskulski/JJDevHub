import { Link } from "react-router";
import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { Rise } from "./Rise";

export function HomeCourses({
  locale,
  localePath,
  items,
}: {
  locale: Locale;
  localePath: string;
  items: Array<{ slug: string; title: string }>;
}) {
  if (items.length === 0) {
    return null;
  }

  return (
    <section className="home-section">
      <Rise>
        <h2>{translate(locale, "home.courses")}</h2>
      </Rise>
      <div className="card-grid">
        {items.map((item) => (
          <article key={item.slug} className="card">
            <Link className="card-link" to={`${localePath}/courses/${item.slug}`}>{item.title}</Link>
          </article>
        ))}
      </div>
      <Link className="button button-secondary" to={`${localePath}/courses`}>
        {translate(locale, "home.moreCourses")}
      </Link>
    </section>
  );
}
