import { type Locale } from "@jjdevhub/i18n/locale";
import { type CvEntry } from "./cvEntry";
import { CvEntryCard } from "./CvEntryCard";

export function CvTimeline({ items, locale }: { items: Array<{ id: string; entry: CvEntry }>; locale: Locale }) {
  return (
    <ol className="timeline">
      {items.map((item) => (
        <li key={item.id}>
          <CvEntryCard entry={item.entry} locale={locale} />
        </li>
      ))}
    </ol>
  );
}
