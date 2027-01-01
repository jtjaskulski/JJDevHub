import { Link, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { localized } from "../localized";
import { readResult } from "../readResult";
import { cvIsEmpty } from "./cvPage";
import { ReadState, usePageLocale } from "./ReadState";

export function CvScreen() {
  const locale = usePageLocale();
  const { lang } = useParams();
  const localePath = lang === "en" ? "/en" : "/pl";
  const client = useApiClient();
  const query = useReadQuery(["cv", locale], async () => readResult(await client.cv.GET("/cv")));
  return (
    <ReadState query={query} empty={cvIsEmpty}>
      {(page) => {
        const headline = page.profile === null
          ? ""
          : localized(locale, page.profile.headlinePl, page.profile.headlineEn);
        return (
          <>
            {headline.length === 0 ? null : <h1>{headline}</h1>}
            <Texts items={page.positions.map((item) => ({ id: item.id, text: localized(locale, item.textPl, item.textEn) }))} />
            <Texts items={page.projects.map((item) => ({ id: item.id, text: localized(locale, item.textPl, item.textEn) }))} />
            <Texts items={page.educations.map((item) => ({ id: item.id, text: localized(locale, item.textPl, item.textEn) }))} />
            <Texts items={page.activities.map((item) => ({ id: item.id, text: localized(locale, item.textPl, item.textEn) }))} />
            <Texts items={page.languages.map((item) => ({ id: item.id, text: localized(locale, item.textPl, item.textEn) }))} />
            <ul className="card-grid">
              {page.skills.map((skill) => {
                const name = localized(locale, skill.namePl, skill.nameEn);
                const label = skill.catalogMissing || name.length === 0 ? skill.technologySlug : name;
                return (
                  <li key={skill.id} className="card">
                    <Link to={`${localePath}/technologies/${skill.technologySlug}`}>{label}</Link>
                  </li>
                );
              })}
            </ul>
          </>
        );
      }}
    </ReadState>
  );
}

function Texts({ items }: { items: Array<{ id: string; text: string }> }) {
  if (items.length === 0) {
    return null;
  }

  return (
    <ul className="card-grid">
      {items.map((item) => (
        <li key={item.id} className="card">
          {item.text}
        </li>
      ))}
    </ul>
  );
}
