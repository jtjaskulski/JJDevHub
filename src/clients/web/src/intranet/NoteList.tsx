import { Link } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { LoadingState } from "../screens/LoadingState";
import { usePageLocale } from "../screens/ReadState";

export function NoteList() {
  const locale = usePageLocale();
  const client = useApiClient();
  const query = useReadQuery(["intranet", "notes"], async () => readResult(await client.news.GET("/news/articles")));
  if (query.isPending) {
    return <LoadingState />;
  }

  if (query.isError || query.data === undefined) {
    return (
      <>
        <h1>{translate(locale, "nav.notes")}</h1>
        <p>{translate(locale, "error.load")}</p>
      </>
    );
  }

  const empty = query.data.length === 0 ? <p>{translate(locale, "empty.list")}</p> : null;
  return (
    <>
      <div className="page-toolbar">
        <h1>{translate(locale, "nav.notes")}</h1>
        <Link className="button" to="/intranet/news/new">
          {translate(locale, "editor.new")}
        </Link>
      </div>
      {empty}
      <ul className="card-grid">
        {query.data.map((article) => (
          <li key={article.slug} className="card">
            <Link to={`/intranet/news/${article.slug}`}>{article.title}</Link>
            <p className="muted">{translate(locale, visibilityKey(article.visibility))}</p>
          </li>
        ))}
      </ul>
    </>
  );
}

function visibilityKey(visibility: string): "visibility.public" | "visibility.students" | "visibility.private" {
  if (visibility === "students") {
    return "visibility.students";
  }

  if (visibility === "private") {
    return "visibility.private";
  }

  return "visibility.public";
}
