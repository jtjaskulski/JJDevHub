import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";

export function HomeProjects({
  locale,
  items,
}: {
  locale: Locale;
  items: Array<{ id: string; text: string; slugs: string[] }>;
}) {
  if (items.length === 0) {
    return null;
  }

  return (
    <section className="home-section">
      <h2>{translate(locale, "home.projects")}</h2>
      <div className="card-grid">
        {items.map((item) => (
          <article key={item.id} className="card">
            <p className="quote">{item.text}</p>
            <div className="chip-row">
              {item.slugs.map((slug) => (
                <span key={slug} className="chip">
                  {slug}
                </span>
              ))}
            </div>
          </article>
        ))}
      </div>
    </section>
  );
}
