import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { type CvEntry } from "./cvEntry";
import { CvEntryCard } from "./CvEntryCard";
import { PageSection } from "./PageSection";

type HomeProjectsProps = {
  locale: Locale;
  items: Array<{ id: string; entry: CvEntry; technologies: string[] }>;
};

export function HomeProjects({ locale, items }: HomeProjectsProps) {
  if (items.length === 0) {
    return null;
  }

  return (
    <PageSection title={translate(locale, "home.projects")}>
      <div className="card-grid">
        {items.map((item) => (
          <CvEntryCard key={item.id} entry={item.entry} locale={locale} technologies={item.technologies} />
        ))}
      </div>
    </PageSection>
  );
}
