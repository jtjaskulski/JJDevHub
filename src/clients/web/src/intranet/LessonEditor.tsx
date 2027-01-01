import { useState } from "react";
import { useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useInvalidateKey, useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { LoadingState } from "../screens/LoadingState";
import { usePageLocale } from "../screens/ReadState";
import { EditorStatus } from "./EditorStatus";
import { readEtag, requiredOrder, requiredText } from "./sectionTag";
import { useSaveWithMatch } from "./useSaveWithMatch";
import { VisibilityField } from "./VisibilityField";

type LessonDraft = {
  titlePl: string;
  titleEn: string;
  bodyPl: string;
  bodyEn: string;
  visibility: string;
  order: number;
};

export function LessonEditor() {
  const locale = usePageLocale();
  const { lesson } = useParams();
  const slug = lesson ?? "";
  const client = useApiClient();
  const saver = useSaveWithMatch();
  const invalidate = useInvalidateKey();
  const [draft, setDraft] = useState<LessonDraft | null>(null);
  const [savedEtag, setSavedEtag] = useState<string | null>(null);
  const query = useReadQuery(["intranet", "lesson", slug], async () => {
    const result = await client.learning.GET("/learning/lessons/{slug}", {
      params: { path: { slug } },
    });
    return { detail: readResult(result), etag: readEtag(result.response) };
  });

  if (query.isPending) {
    return <LoadingState />;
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

  const loaded: LessonDraft = {
    titlePl,
    titleEn,
    bodyPl,
    bodyEn,
    visibility: query.data.detail.visibility,
    order,
  };
  const value = draft ?? loaded;
  const match = etag;

  function patch(next: Partial<LessonDraft>) {
    setDraft({ ...value, ...next });
  }

  async function onSave() {
    const response = await saver.save(async () => {
      const result = await client.learning.PUT("/learning/lessons/{slug}", {
        params: { path: { slug } },
        headers: { "If-Match": match },
        body: value,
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
    <section className="editor-card">
      <h1>{query.data.detail.title}</h1>
      <div className="editor-grid">
        <label>
          {translate(locale, "editor.titlePl")}
          <input value={value.titlePl} onChange={(event) => patch({ titlePl: event.target.value })} />
        </label>
        <label>
          {translate(locale, "editor.titleEn")}
          <input value={value.titleEn} onChange={(event) => patch({ titleEn: event.target.value })} />
        </label>
      </div>
      <div className="editor-grid">
        <label>
          {translate(locale, "lang.pl")}
          <textarea value={value.bodyPl} onChange={(event) => patch({ bodyPl: event.target.value })} />
        </label>
        <label>
          {translate(locale, "editor.bodyEn")}
          <textarea value={value.bodyEn} onChange={(event) => patch({ bodyEn: event.target.value })} />
        </label>
      </div>
      <label>
        {translate(locale, "editor.order")}
        <input
          type="number"
          value={value.order}
          onChange={(event) => patch({ order: Number(event.target.value) })}
        />
      </label>
      <VisibilityField value={value.visibility} onChange={(visibility) => patch({ visibility })} />
      <button type="button" onClick={() => void onSave()} disabled={saver.saving || saver.conflict}>
        {translate(locale, "editor.save")}
      </button>
      <EditorStatus conflict={saver.conflict} failed={saver.failed} onReload={onReload} />
    </section>
  );
}
