import { Link, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { localized } from "../localized";
import { readResult } from "../readResult";
import { cvIsEmpty } from "./cvPage";
import { usePageLocale } from "./ReadState";

const homeNoteCount = 3;

export function HomeScreen() {
  const locale = usePageLocale();
  const { lang } = useParams();
  const localePath = lang === "en" ? "/en" : "/pl";
  const client = useApiClient();
  const cv = useReadQuery(["home", "cv", locale], async () => readResult(await client.cv.GET("/cv")));
  const notes = useReadQuery(["home", "notes", locale], async () => readResult(await client.news.GET("/news/articles")));
  if (cv.isPending || notes.isPending) {
    return null;
  }

  if (cv.isError || notes.isError || cv.data === undefined || notes.data === undefined) {
    return <p>{translate(locale, "error.load")}</p>;
  }

  const articles = notes.data.slice(0, homeNoteCount);
  const headline = cv.data.profile === null
    ? ""
    : localized(locale, cv.data.profile.headlinePl, cv.data.profile.headlineEn);
  if (cvIsEmpty(cv.data) && articles.length === 0) {
    return <p>{translate(locale, "empty.list")}</p>;
  }

  const title = headline.length === 0 ? null : <h1>{headline}</h1>;
  return (
    <>
      {title}
      <ul>
        {articles.map((article) => (
          <li key={article.slug}>
            <Link to={`${localePath}/notes/${article.slug}`}>{article.title}</Link>
          </li>
        ))}
      </ul>
    </>
  );
}
