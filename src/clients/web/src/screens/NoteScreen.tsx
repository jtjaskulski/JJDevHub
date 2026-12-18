import { useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { readResult } from "../readResult";
import { TrustedHtml } from "../TrustedHtml";
import { ReadState, usePageLocale } from "./ReadState";

export function NoteScreen() {
  const locale = usePageLocale();
  const { slug } = useParams();
  const note = slug ?? "";
  const client = useApiClient();
  const query = useReadQuery(["note", note, locale], async () => {
    const result = await client.news.GET("/news/articles/{slug}", {
      params: { path: { slug: note } },
    });
    return readResult(result);
  });
  return (
    <ReadState query={query}>
      {(article) => (
        <>
          <h1>{article.title}</h1>
          <TrustedHtml html={article.html} />
        </>
      )}
    </ReadState>
  );
}
