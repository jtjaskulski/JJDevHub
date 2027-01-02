import { Link, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { readResult } from "../readResult";
import { Rise } from "../Rise";
import { ReadState, usePageLocale } from "./ReadState";
import { translate } from "@jjdevhub/i18n/translate";

export function NotesScreen() {
  const locale = usePageLocale();
  const { lang } = useParams();
  const localePath = lang === "en" ? "/en" : "/pl";
  const client = useApiClient();
  const query = useReadQuery(["notes", locale], async () => readResult(await client.news.GET("/news/articles")));
  return (
    <ReadState query={query} empty={(articles) => articles.length === 0}>
      {(articles) => (
        <>
          <Rise when="mount">
            <h1>{translate(locale, "nav.notes")}</h1>
          </Rise>
          <ul className="card-grid public-cards">
            {articles.map((article) => (
              <li key={article.slug} className="card">
                <Link className="card-link" to={`${localePath}/notes/${article.slug}`}>{article.title}</Link>
              </li>
            ))}
          </ul>
        </>
      )}
    </ReadState>
  );
}
