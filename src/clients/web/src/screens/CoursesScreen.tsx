import { Link, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { readResult } from "../readResult";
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
        <ul>
          {courses.map((course) => (
            <li key={course.slug}>
              <Link to={`${localePath}/courses/${course.slug}`}>{course.title}</Link>
            </li>
          ))}
        </ul>
      )}
    </ReadState>
  );
}
