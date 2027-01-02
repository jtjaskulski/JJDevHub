import { type FormEvent, useState } from "react";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";
import { created } from "./writeOk";

type ProjectCreateProps = {
  onCreated: () => Promise<void>;
};

export function ProjectCreate({ onCreated }: ProjectCreateProps) {
  const locale = usePageLocale();
  const client = useApiClient();
  const [textPl, setTextPl] = useState("");
  const [textEn, setTextEn] = useState("");
  const [technologySlugs, setTechnologySlugs] = useState("");
  const [failed, setFailed] = useState(false);

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFailed(false);
    const slugs = technologySlugs
      .split(",")
      .map((item) => item.trim())
      .filter((item) => item.length > 0);
    const result = await client.cv.POST("/cv/projects", {
      body: { textPl, textEn, technologySlugs: slugs, hidden: false },
    });
    if (!created(result.response)) {
      setFailed(true);
      return;
    }

    setTextPl("");
    setTextEn("");
    setTechnologySlugs("");
    await onCreated();
  }

  return (
    <form className="editor-card" method="post" onSubmit={(event) => void onSubmit(event)}>
      <h2>{translate(locale, "cv.projects")}</h2>
      <p className="muted">{translate(locale, "cv.entryHint")}</p>
      <div className="editor-grid">
        <label>
          {translate(locale, "lang.pl")}
          <textarea value={textPl} onChange={(event) => setTextPl(event.target.value)} required />
        </label>
        <label>
          {translate(locale, "editor.textEn")}
          <textarea value={textEn} onChange={(event) => setTextEn(event.target.value)} required />
        </label>
      </div>
      <label>
        {translate(locale, "editor.technology")}
        <input value={technologySlugs} onChange={(event) => setTechnologySlugs(event.target.value)} />
      </label>
      <button type="submit">{translate(locale, "editor.create")}</button>
      {failed ? <p>{translate(locale, "error.load")}</p> : null}
    </form>
  );
}
