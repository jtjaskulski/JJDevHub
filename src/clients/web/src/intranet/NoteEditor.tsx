import { useState } from "react";
import { useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useInvalidateKey, useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { LoadingState } from "../screens/LoadingState";
import { usePageLocale } from "../screens/ReadState";
import { EditorStatus } from "./EditorStatus";
import { readEtag, requiredText } from "./sectionTag";
import { useSaveWithMatch } from "./useSaveWithMatch";
import { VisibilityField } from "./VisibilityField";

type NoteDraft = {
  titlePl: string;
  titleEn: string;
  bodyPl: string;
  bodyEn: string;
  visibility: string;
};

export function NoteEditor() {
  const locale = usePageLocale();
  const { slug } = useParams();
  const note = slug ?? "";
  const client = useApiClient();
  const saver = useSaveWithMatch();
  const publisher = useSaveWithMatch();
  const invalidate = useInvalidateKey();
  const [draft, setDraft] = useState<NoteDraft | null>(null);
  const [savedEtag, setSavedEtag] = useState<string | null>(null);
  const query = useReadQuery(["intranet", "note", note], async () => {
    const result = await client.news.GET("/news/articles/{slug}", {
      params: { path: { slug: note } },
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
  const etag = savedEtag ?? query.data.etag;
  if (titlePl === null || titleEn === null || bodyPl === null || bodyEn === null || etag === null) {
    return <p>{translate(locale, "error.load")}</p>;
  }

  const loaded: NoteDraft = {
    titlePl,
    titleEn,
    bodyPl,
    bodyEn,
    visibility: query.data.detail.visibility,
  };
  const value = draft ?? loaded;
  const match = etag;

  function patch(next: Partial<NoteDraft>) {
    setDraft({ ...value, ...next });
  }

  async function onSave() {
    const response = await saver.save(async () => {
      const result = await client.news.PUT("/news/articles/{slug}", {
        params: { path: { slug: note } },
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

  async function onPublish() {
    const response = await publisher.save(async () => {
      const result = await client.news.POST("/news/articles/{slug}/publication", {
        params: { path: { slug: note } },
        headers: { "If-Match": match },
        body: {},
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
    publisher.clearConflict();
    invalidate(["intranet", "note", note]);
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
      <VisibilityField value={value.visibility} onChange={(visibility) => patch({ visibility })} />
      <div className="editor-actions">
        <button type="button" onClick={() => void onSave()} disabled={saver.saving || saver.conflict}>
          {translate(locale, "editor.save")}
        </button>
        <button
          type="button"
          className="button-secondary"
          onClick={() => void onPublish()}
          disabled={publisher.saving || publisher.conflict}
        >
          {translate(locale, "editor.publish")}
        </button>
      </div>
      <EditorStatus conflict={saver.conflict || publisher.conflict} failed={saver.failed || publisher.failed} onReload={onReload} />
    </section>
  );
}
