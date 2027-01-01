import { useState } from "react";
import { Link, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useInvalidateKey, useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { LoadingState } from "../screens/LoadingState";
import { usePageLocale } from "../screens/ReadState";
import { EditorStatus } from "./EditorStatus";
import { readEtag, requiredText } from "./sectionTag";
import { useSaveWithMatch } from "./useSaveWithMatch";

type CourseDraft = {
  titlePl: string;
  titleEn: string;
};

export function CourseEditor() {
  const locale = usePageLocale();
  const { slug } = useParams();
  const course = slug ?? "";
  const client = useApiClient();
  const saver = useSaveWithMatch();
  const invalidate = useInvalidateKey();
  const [draft, setDraft] = useState<CourseDraft | null>(null);
  const [savedEtag, setSavedEtag] = useState<string | null>(null);
  const query = useReadQuery(["intranet", "course", course], async () => {
    const result = await client.learning.GET("/learning/courses/{slug}", {
      params: { path: { slug: course } },
    });
    return { detail: readResult(result), etag: readEtag(result.response) };
  });
  const lessons = useReadQuery(["intranet", "course", course, "lessons"], async () => {
    const result = await client.learning.GET("/learning/courses/{slug}/lessons", {
      params: { path: { slug: course } },
    });
    return readResult(result);
  });

  if (query.isPending || lessons.isPending) {
    return <LoadingState />;
  }

  if (query.isError || lessons.isError || query.data === undefined || lessons.data === undefined) {
    return <p>{translate(locale, "error.load")}</p>;
  }

  const titlePl = requiredText(query.data.detail.titlePl);
  const titleEn = requiredText(query.data.detail.titleEn);
  const etag = savedEtag ?? query.data.etag;
  if (titlePl === null || titleEn === null || etag === null) {
    return <p>{translate(locale, "error.load")}</p>;
  }

  const value = draft ?? { titlePl, titleEn };
  const match = etag;

  async function onSave() {
    const response = await saver.save(async () => {
      const result = await client.learning.PUT("/learning/courses/{slug}", {
        params: { path: { slug: course } },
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
    invalidate(["intranet", "course", course]);
  }

  return (
    <>
      <section className="editor-card">
        <h1>{query.data.detail.title}</h1>
        <div className="editor-grid">
          <label>
            {translate(locale, "editor.titlePl")}
            <input value={value.titlePl} onChange={(event) => setDraft({ ...value, titlePl: event.target.value })} />
          </label>
          <label>
            {translate(locale, "editor.titleEn")}
            <input value={value.titleEn} onChange={(event) => setDraft({ ...value, titleEn: event.target.value })} />
          </label>
        </div>
        <button type="button" onClick={() => void onSave()} disabled={saver.saving || saver.conflict}>
          {translate(locale, "editor.save")}
        </button>
        <EditorStatus conflict={saver.conflict} failed={saver.failed} onReload={onReload} />
      </section>
      <div className="page-toolbar">
        <h2>{translate(locale, "nav.courses")}</h2>
        <Link className="button" to={`/intranet/courses/${course}/new`}>
          {translate(locale, "editor.new")}
        </Link>
      </div>
      <ul className="card-grid">
        {lessons.data.map((lesson) => (
          <li key={lesson.slug} className="card">
            <Link to={`/intranet/courses/${course}/${lesson.slug}`}>{lesson.title}</Link>
          </li>
        ))}
      </ul>
    </>
  );
}
