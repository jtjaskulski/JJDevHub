import { Link, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { readResult } from "../readResult";
import { ReadState, usePageLocale } from "./ReadState";

export function NotesScreen() {
  const locale = usePageLocale();
  const { lang } = useParams();
  const localePath = lang === "en" ? "/en" : "/pl";
  const client = useApiClient();
  const query = useReadQuery(["notes", locale], async () => readResult(await client.news.GET("/news/articles")));
  return (
    <ReadState query={query} empty={(articles) => articles.length === 0}>
      {(articles) => (
        <ul>
          {articles.map((article) => (
            <li key={article.slug}>
              <Link to={`${localePath}/notes/${article.slug}`}>{article.title}</Link>
            </li>
          ))}
        </ul>
      )}
    </ReadState>
  );
}
