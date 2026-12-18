import { useState } from "react";
import { Link, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useInvalidateKey, useReadQuery } from "@jjdevhub/api-client/query";
import { translate } from "@jjdevhub/i18n/translate";
import { readResult } from "../readResult";
import { usePageLocale } from "../screens/ReadState";
import { MatchField } from "./MatchField";
import { readEtag, requiredText } from "./sectionTag";
import { useSaveWithMatch } from "./useSaveWithMatch";

export function CourseEditor() {
  const locale = usePageLocale();
  const { slug } = useParams();
  const course = slug ?? "";
  const client = useApiClient();
  const saver = useSaveWithMatch();
  const invalidate = useInvalidateKey();
  const [draft, setDraft] = useState<string | null>(null);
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
    return null;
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

  const text = draft ?? titlePl;
  const match = etag;
  const englishTitle = titleEn;

  async function onSave() {
    const response = await saver.save(async () => {
      const result = await client.learning.PUT("/learning/courses/{slug}", {
        params: { path: { slug: course } },
        headers: { "If-Match": match },
        body: { titlePl: text, titleEn: englishTitle },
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
      <ul>
        {lessons.data.map((lesson) => (
          <li key={lesson.slug}>
            <Link to={`/intranet/courses/${course}/${lesson.slug}`}>{lesson.title}</Link>
          </li>
        ))}
      </ul>
    </>
  );
}