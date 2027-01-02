import { type ReactNode } from "react";
import { Link, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { latestFirst, parseEntry } from "../cvEntry";
import { CvEntryCard } from "../CvEntryCard";
import { CvHeader } from "../CvHeader";
import { CvTimeline } from "../CvTimeline";
import { localized } from "../localized";
import { PageSection } from "../PageSection";
import { readResult } from "../readResult";
import { skillLabel, technologyLabels } from "../skillLabel";
import { cvIsEmpty } from "./cvPage";
import { ReadState, usePageLocale } from "./ReadState";

type TextItem = { id: string; textPl: string; textEn: string };

export function CvScreen() {
  const locale = usePageLocale();
  const { lang } = useParams();
  const localePath = lang === "en" ? "/en" : "/pl";
  const client = useApiClient();
  const query = useReadQuery(["cv", locale], async () => readResult(await client.cv.GET("/cv")));

  const entries = (items: TextItem[]) =>
    latestFirst(items.map((item) => ({ id: item.id, entry: parseEntry(localized(locale, item.textPl, item.textEn)) })));
  const section = (titleKey: string, count: number, children: ReactNode) =>
    count === 0 ? null : <PageSection title={translate(locale, titleKey)}>{children}</PageSection>;
  const cards = (items: TextItem[]) => (
    <div className="card-grid">
      {entries(items).map((item) => (
        <CvEntryCard key={item.id} entry={item.entry} locale={locale} />
      ))}
    </div>
  );

  return (
    <ReadState query={query} empty={cvIsEmpty}>
      {(page) => (
        <div className="cv-page">
          {page.profile === null ? null : (
            <CvHeader locale={locale} text={localized(locale, page.profile.headlinePl, page.profile.headlineEn)} />
          )}
          {section("cv.positions", page.positions.length, <CvTimeline items={entries(page.positions)} locale={locale} />)}
          {section("cv.projects", page.projects.length, (
            <div className="card-grid">
              {page.projects.map((project) => (
                <CvEntryCard
                  key={project.id}
                  entry={parseEntry(localized(locale, project.textPl, project.textEn))}
                  locale={locale}
                  technologies={technologyLabels(locale, page.skills, project.technologySlugs)}
                />
              ))}
            </div>
          ))}
          {section("cv.skills", page.skills.length, (
            <div className="chip-row">
              {page.skills.map((skill) => (
                <Link key={skill.id} className="chip" to={`${localePath}/technologies/${skill.technologySlug}`}>
                  {skillLabel(locale, skill)}
                </Link>
              ))}
            </div>
          ))}
          {section("cv.educations", page.educations.length, cards(page.educations))}
          {section("cv.languages", page.languages.length, cards(page.languages))}
          {section("cv.activities", page.activities.length, cards(page.activities))}
        </div>
      )}
    </ReadState>
  );
}
