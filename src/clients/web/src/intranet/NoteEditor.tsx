import { useState } from "react";
import { useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useInvalidateKey, useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { usePageLocale } from "../screens/ReadState";
import { MatchField } from "./MatchField";
import { readEtag, requiredText } from "./sectionTag";
import { useSaveWithMatch } from "./useSaveWithMatch";

export function NoteEditor() {
  const locale = usePageLocale();
  const { slug } = useParams();
  const note = slug ?? "";
  const client = useApiClient();
  const saver = useSaveWithMatch();
  const invalidate = useInvalidateKey();
  const [draft, setDraft] = useState<string | null>(null);
  const [savedEtag, setSavedEtag] = useState<string | null>(null);
  const query = useReadQuery(["intranet", "note", note], async () => {
    const result = await client.news.GET("/news/articles/{slug}", {
      params: { path: { slug: note } },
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
  const etag = savedEtag ?? query.data.etag;
  if (titlePl === null || titleEn === null || bodyPl === null || bodyEn === null || etag === null) {
    return <p>{translate(locale, "error.load")}</p>;
  }

  const text = draft ?? bodyPl;
  const visibility = query.data.detail.visibility;
  const match = etag;
  const polishTitle = titlePl;
  const englishTitle = titleEn;
  const englishBody = bodyEn;

  async function onSave() {
    const response = await saver.save(async () => {
      const result = await client.news.PUT("/news/articles/{slug}", {
        params: { path: { slug: note } },
        headers: { "If-Match": match },
        body: { titlePl: polishTitle, titleEn: englishTitle, bodyPl: text, bodyEn: englishBody, visibility },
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
    invalidate(["intranet", "note", note]);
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