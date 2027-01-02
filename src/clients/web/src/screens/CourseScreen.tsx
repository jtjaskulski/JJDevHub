import { Link, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { isApiProblem } from "@jjdevhub/api-client/client";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { Rise } from "../Rise";
import { LoadingState } from "./LoadingState";
import { usePageLocale } from "./ReadState";

export function CourseScreen() {
  const locale = usePageLocale();
  const { lang, slug } = useParams();
  const localePath = lang === "en" ? "/en" : "/pl";
  const courseSlug = slug ?? "";
  const client = useApiClient();
  const course = useReadQuery(["course", courseSlug, locale], async () => {
    const result = await client.learning.GET("/learning/courses/{slug}", {
      params: { path: { slug: courseSlug } },
    });
    return readResult(result);
  });
  const lessons = useReadQuery(["course", courseSlug, "lessons", locale], async () => {
    const result = await client.learning.GET("/learning/courses/{slug}/lessons", {
      params: { path: { slug: courseSlug } },
    });
    return readResult(result);
  });
  if (course.isPending || lessons.isPending) {
    return <LoadingState />;
  }

  if (isNotFound(course.error) || isNotFound(lessons.error)) {
    return <p>{translate(locale, "error.notFound")}</p>;
  }

  if (course.isError || lessons.isError || course.data === undefined || lessons.data === undefined) {
    return <p>{translate(locale, "error.load")}</p>;
  }

  return (
    <>
      <Rise when="mount">
        <h1>{course.data.title}</h1>
      </Rise>
      {lessons.data.length === 0 ? <p>{translate(locale, "empty.list")}</p> : (
        <ul className="card-grid public-cards">
          {lessons.data.map((lesson) => (
            <li key={lesson.slug} className="card">
              <Link className="card-link" to={`${localePath}/courses/${courseSlug}/${lesson.slug}`}>{lesson.title}</Link>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}

function isNotFound(error: unknown): boolean {
  return isApiProblem(error) && error.status === 404;
}
