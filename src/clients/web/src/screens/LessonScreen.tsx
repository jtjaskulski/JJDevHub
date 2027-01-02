import { useSyncExternalStore } from "react";
import { useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { problemFromBody } from "@jjdevhub/api-client/client";
import { useCommandMutation, useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readRole, subscribeSession } from "../auth/session";
import { readResult } from "../readResult";
import { Rise } from "../Rise";
import { TrustedHtml } from "../TrustedHtml";
import { ReadState, usePageLocale } from "./ReadState";

export function LessonScreen() {
  const locale = usePageLocale();
  const { lesson } = useParams();
  const slug = lesson ?? "";
  const role = useSyncExternalStore(subscribeSession, readRole, readRole);
  const client = useApiClient();
  const query = useReadQuery(["lesson", slug, locale], async () => {
    const result = await client.learning.GET("/learning/lessons/{slug}", {
      params: { path: { slug } },
    });
    return readResult(result);
  });
  const completion = useCommandMutation(["lesson", slug, "completion"], async () => {
    const result = await client.learning.POST("/learning/lessons/{slug}/completion", {
      params: { path: { slug } },
    });
    if (result.response.status !== 200 && result.response.status !== 201) {
      throw problemFromBody(result.error, result.response.status);
    }
  });
  const complete = role === "student" ? (
    <button
      type="button"
      aria-pressed={completion.isSuccess}
      disabled={completion.isSuccess || completion.isPending}
      onClick={() => {
        void completion.mutate(undefined);
      }}
    >
      {translate(locale, "lesson.complete")}
    </button>
  ) : null;
  const failure = completion.isError ? <p>{translate(locale, "error.load")}</p> : null;
  return (
    <ReadState query={query}>
      {(page) => (
        <Rise when="mount">
          <article>
            <h1>{page.title}</h1>
            <TrustedHtml html={page.html} />
            {complete}
            {failure}
          </article>
        </Rise>
      )}
    </ReadState>
  );
}
