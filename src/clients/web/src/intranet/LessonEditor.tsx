import { useState } from "react";
import { useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useInvalidateKey, useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { usePageLocale } from "../screens/ReadState";
import { MatchField } from "./MatchField";
import { readEtag, requiredOrder, requiredText } from "./sectionTag";
import { useSaveWithMatch } from "./useSaveWithMatch";

export function LessonEditor() {
  const locale = usePageLocale();
  const { lesson } = useParams();
  const slug = lesson ?? "";
  const client = useApiClient();
  const saver = useSaveWithMatch();
  const invalidate = useInvalidateKey();
  const [draft, setDraft] = useState<string | null>(null);
  const [savedEtag, setSavedEtag] = useState<string | null>(null);
  const query = useReadQuery(["intranet", "lesson", slug], async () => {
    const result = await client.learning.GET("/learning/lessons/{slug}", {
      params: { path: { slug } },
    });
    return { detail: readResult(result), etag: readEtag(result.response) };
  });

  if (query.isPending) {
    return null;
  }

  if (query.isError || query.data === undefined) {
    return <p>{translate(locale, "error.load")}</p>;
  }

  const titlePl = requiredText(query.data.detail.titlePl);
  const titleEn = requiredText(query.data.detail.titleEn);
  const bodyPl = requiredText(query.data.detail.bodyPl);
  const bodyEn = requiredText(query.data.detail.bodyEn);
  const order = requiredOrder(query.data.detail.order);
  const etag = savedEtag ?? query.data.etag;
  if (titlePl === null || titleEn === null || bodyPl === null || bodyEn === null || order === null || etag === null) {
    return <p>{translate(locale, "error.load")}</p>;
  }

  const text = draft ?? bodyPl;
  const visibility = query.data.detail.visibility;
  const match = etag;
  const polishTitle = titlePl;
  const englishTitle = titleEn;
  const englishBody = bodyEn;
  const lessonOrder = order;

  async function onSave() {
    const response = await saver.save(async () => {
      const result = await client.learning.PUT("/learning/lessons/{slug}", {
        params: { path: { slug } },
        headers: { "If-Match": match },
        body: {
          titlePl: polishTitle,
          titleEn: englishTitle,
          bodyPl: text,
          bodyEn: englishBody,
          visibility,
          order: lessonOrder,
        },
      });
      return result.response;
    });
    if (response === null) {
      return;
    }

    const next = readEtag(response);
    if (next !== null) {
      setSavedEtag(next);
    }
  }

  function onReload() {
    setDraft(null);
    setSavedEtag(null);
    saver.clearConflict();
    invalidate(["intranet", "lesson", slug]);
  }

  return (
    <>
      <h1>{query.data.detail.title}</h1>
      <MatchField
        value={text}
        conflict={saver.conflict}
        failed={saver.failed}
        saving={saver.saving}
        onChange={setDraft}
        onSave={() => {
          void onSave();
        }}
        onReload={onReload}
      />
    </>
  );
}