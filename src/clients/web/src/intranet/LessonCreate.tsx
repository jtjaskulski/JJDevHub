import { type FormEvent, useState } from "react";
import { useNavigate, useParams } from "react-router";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";
import { VisibilityField } from "./VisibilityField";
import { created } from "./writeOk";

export function LessonCreate() {
  const locale = usePageLocale();
  const { slug } = useParams();
  const course = slug ?? "";
  const client = useApiClient();
  const navigate = useNavigate();
  const [lessonSlug, setLessonSlug] = useState("");
  const [titlePl, setTitlePl] = useState("");
  const [titleEn, setTitleEn] = useState("");
  const [bodyPl, setBodyPl] = useState("");
  const [bodyEn, setBodyEn] = useState("");
  const [visibility, setVisibility] = useState("private");
  const [order, setOrder] = useState("1");
  const [failed, setFailed] = useState(false);

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFailed(false);
    const result = await client.learning.POST("/learning/courses/{courseSlug}/lessons", {
      params: { path: { courseSlug: course } },
      body: {
        slug: lessonSlug,
        titlePl,
        titleEn,
        bodyPl,
        bodyEn,
        visibility,
        order: Number(order),
      },
    });
    if (!created(result.response)) {
      setFailed(true);
      return;
    }

    navigate(`/intranet/courses/${course}/${lessonSlug}`);
  }

  return (
    <form className="editor-card" method="post" onSubmit={(event) => void onSubmit(event)}>
      <h1>{translate(locale, "editor.new")}</h1>
      <label>
        {translate(locale, "editor.slug")}
        <input value={lessonSlug} onChange={(event) => setLessonSlug(event.target.value)} required />
      </label>
      <div className="editor-grid">
        <label>
          {translate(locale, "editor.titlePl")}
          <input value={titlePl} onChange={(event) => setTitlePl(event.target.value)} required />
        </label>
        <label>
          {translate(locale, "editor.titleEn")}
          <input value={titleEn} onChange={(event) => setTitleEn(event.target.value)} required />
        </label>
      </div>
      <div className="editor-grid">
        <label>
          {translate(locale, "lang.pl")}
          <textarea value={bodyPl} onChange={(event) => setBodyPl(event.target.value)} required />
        </label>
        <label>
          {translate(locale, "editor.bodyEn")}
          <textarea value={bodyEn} onChange={(event) => setBodyEn(event.target.value)} required />
        </label>
      </div>
      <label>
        {translate(locale, "editor.order")}
        <input type="number" value={order} onChange={(event) => setOrder(event.target.value)} required />
      </label>
      <VisibilityField value={visibility} onChange={setVisibility} />
      <button type="submit">{translate(locale, "editor.create")}</button>
      {failed ? <p>{translate(locale, "error.load")}</p> : null}
    </form>
  );
}
