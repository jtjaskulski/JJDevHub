import { Link } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { LoadingState } from "../screens/LoadingState";
import { usePageLocale } from "../screens/ReadState";

export function CourseList() {
  const locale = usePageLocale();
  const client = useApiClient();
  const query = useReadQuery(["intranet", "courses"], async () => readResult(await client.learning.GET("/learning/courses")));
  if (query.isPending) {
    return <LoadingState />;
  }

  if (query.isError || query.data === undefined) {
    return (
      <>
        <h1>{translate(locale, "nav.courses")}</h1>
        <p>{translate(locale, "error.load")}</p>
      </>
    );
  }

  const empty = query.data.length === 0 ? <p>{translate(locale, "empty.list")}</p> : null;
  return (
    <>
      <div className="page-toolbar">
        <h1>{translate(locale, "nav.courses")}</h1>
        <Link className="button" to="/intranet/courses/new">
          {translate(locale, "editor.new")}
        </Link>
      </div>
      {empty}
      <ul className="card-grid">
        {query.data.map((course) => (
          <li key={course.slug} className="card">
            <Link to={`/intranet/courses/${course.slug}`}>{course.title}</Link>
          </li>
        ))}
      </ul>
    </>
  );
}
