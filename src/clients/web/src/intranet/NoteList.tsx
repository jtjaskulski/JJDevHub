import { Link } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { usePageLocale } from "../screens/ReadState";

export function NoteList() {
  const locale = usePageLocale();
  const client = useApiClient();
  const query = useReadQuery(["intranet", "notes"], async () => readResult(await client.news.GET("/news/articles")));
  if (query.isPending) {
    return <h1>{translate(locale, "nav.notes")}</h1>;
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
      <h1>{translate(locale, "nav.notes")}</h1>
      {empty}
      <ul>
        {query.data.map((article) => (
          <li key={article.slug}>
            <Link to={`/intranet/news/${article.slug}`}>{article.title}</Link>
          </li>
        ))}
      </ul>
    </>
  );
}