import { type Locale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { type CvEntry, periodText } from "./cvEntry";

type CvEntryCardProps = {
  entry: CvEntry;
  locale: Locale;
  technologies?: string[];
};

export function CvEntryCard({ entry, locale, technologies = [] }: CvEntryCardProps) {
  const period = entry.period === null ? "" : periodText(entry.period, locale, translate(locale, "cv.now"));
  const meta = [entry.place, period].filter((item) => item.length > 0).join(" · ");
  const summary = entry.summary.map((line) => <p key={line}>{line}</p>);
  const points = entry.points.map((point) => <li key={point}>{point}</li>);
  const chips = technologies.map((name) => (
    <span key={name} className="chip">
      {name}
    </span>
  ));
  const links = entry.links.map((link) => (
    <a key={link} href={link} rel="noreferrer">
      {link.replace("https://", "")}
    </a>
  ));

  return (
    <article className="card entry">
      <h3>{entry.title}</h3>
      {meta.length === 0 ? null : <p className="entry-meta">{meta}</p>}
      {summary}
      {points.length === 0 ? null : <ul className="entry-points">{points}</ul>}
      {chips.length === 0 ? null : <div className="chip-row">{chips}</div>}
      {links}
    </article>
  );
}
