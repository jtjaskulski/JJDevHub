import { Link } from "react-router";
import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { type CvEntry } from "./cvEntry";
import { CvTimeline } from "./CvTimeline";
import { PageSection } from "./PageSection";

type HomeExperienceProps = {
  locale: Locale;
  localePath: string;
  items: Array<{ id: string; entry: CvEntry }>;
};

export function HomeExperience({ locale, localePath, items }: HomeExperienceProps) {
  if (items.length === 0) {
    return null;
  }

  return (
    <PageSection title={translate(locale, "home.experience")}>
      <CvTimeline items={items} locale={locale} />
      <Link className="button button-secondary" to={`${localePath}/cv`}>
        {translate(locale, "home.moreExperience")}
      </Link>
    </PageSection>
  );
}
