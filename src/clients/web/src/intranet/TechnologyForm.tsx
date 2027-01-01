import { type FormEvent, useState } from "react";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";
import { created } from "./writeOk";

export function TechnologyForm() {
  const locale = usePageLocale();
  const client = useApiClient();
  const [slug, setSlug] = useState("");
  const [categorySlug, setCategorySlug] = useState("");
  const [titlePl, setTitlePl] = useState("");
  const [titleEn, setTitleEn] = useState("");
  const [failed, setFailed] = useState(false);
  const [saved, setSaved] = useState(false);

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFailed(false);
    setSaved(false);
    const result = await client.learning.POST("/learning/technologies", {
      body: { slug, categorySlug, titlePl, titleEn },
    });
    if (!created(result.response)) {
      setFailed(true);
      return;
    }

    setSaved(true);
  }

  return (
    <form className="editor-card" method="post" onSubmit={(event) => void onSubmit(event)}>
      <h2>{translate(locale, "editor.technology")}</h2>
      <label>
        {translate(locale, "editor.slug")}
        <input value={slug} onChange={(event) => setSlug(event.target.value)} required />
      </label>
      <label>
        {translate(locale, "editor.category")}
        <input value={categorySlug} onChange={(event) => setCategorySlug(event.target.value)} required />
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
      <button type="submit">{translate(locale, "editor.create")}</button>
      {saved ? <p>{translate(locale, "editor.saved")}</p> : null}
      {failed ? <p>{translate(locale, "error.load")}</p> : null}
    </form>
  );
}
