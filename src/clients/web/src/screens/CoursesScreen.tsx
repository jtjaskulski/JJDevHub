import { Link, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { Rise } from "../Rise";
import { ReadState, usePageLocale } from "./ReadState";

export function CoursesScreen() {
  const { lang } = useParams();
  const localePath = lang === "en" ? "/en" : "/pl";
  const locale = usePageLocale();
  const client = useApiClient();
  const query = useReadQuery(["courses", locale], async () => readResult(await client.learning.GET("/learning/courses")));
  return (
    <ReadState query={query} empty={(courses) => courses.length === 0}>
      {(courses) => (
        <>
          <Rise when="mount">
            <h1>{translate(locale, "nav.courses")}</h1>
          </Rise>
          <ul className="card-grid public-cards">
            {courses.map((course) => (
              <li key={course.slug} className="card">
                <Link className="card-link" to={`${localePath}/courses/${course.slug}`}>{course.title}</Link>
              </li>
            ))}
          </ul>
        </>
      )}
    </ReadState>
  );
}
