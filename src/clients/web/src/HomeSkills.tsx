import { Link } from "react-router";
import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";

export function HomeSkills({
  locale,
  localePath,
  items,
}: {
  locale: Locale;
  localePath: string;
  items: Array<{ id: string; slug: string; label: string }>;
}) {
  if (items.length === 0) {
    return null;
  }

  return (
    <section className="home-section">
      <h2>{translate(locale, "home.skills")}</h2>
      <div className="chip-row">
        {items.map((item) => (
          <Link key={item.id} className="chip" to={`${localePath}/technologies/${item.slug}`}>
            {item.label}
          </Link>
        ))}
      </div>
    </section>
  );
}
