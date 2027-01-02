import { Link, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { ReadState, usePageLocale } from "./ReadState";

export function TechnologyScreen() {
  const locale = usePageLocale();
  const { lang, slug } = useParams();
  const localePath = lang === "en" ? "/en" : "/pl";
  const client = useApiClient();
  const technology = slug ?? "";
  const query = useReadQuery(["technology", technology, locale], async () => {
    const result = await client.learning.GET("/learning/technologies/{slug}", {
      params: { path: { slug: technology } },
    });
    return readResult(result);
  });
  return (
    <ReadState query={query}>
      {(page) => (
        <>
          <h1>{page.name}</h1>
          {page.courses.length === 0 ? <p>{translate(locale, "empty.list")}</p> : (
            <ul className="card-grid">
              {page.courses.map((course) => (
                <li key={course.slug} className="card">
                  <Link className="card-link" to={`${localePath}/courses/${course.slug}`}>{course.title}</Link>
                </li>
              ))}
            </ul>
          )}
        </>
      )}
    </ReadState>
  );
}
