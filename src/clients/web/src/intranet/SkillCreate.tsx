import { type FormEvent, useState } from "react";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";
import { created } from "./writeOk";

type SkillCreateProps = {
  onCreated: () => Promise<void>;
};

export function SkillCreate({ onCreated }: SkillCreateProps) {
  const locale = usePageLocale();
  const client = useApiClient();
  const [technologySlug, setTechnologySlug] = useState("");
  const [level, setLevel] = useState("");
  const [failed, setFailed] = useState(false);

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFailed(false);
    const result = await client.cv.POST("/cv/skills", {
      body: { technologySlug, level, hidden: false },
    });
    if (!created(result.response)) {
      setFailed(true);
      return;
    }

    setTechnologySlug("");
    setLevel("");
    await onCreated();
  }

  return (
    <form className="editor-card" method="post" onSubmit={(event) => void onSubmit(event)}>
      <h2>{translate(locale, "cv.skills")}</h2>
      <label>
        {translate(locale, "editor.technology")}
        <input value={technologySlug} onChange={(event) => setTechnologySlug(event.target.value)} required />
      </label>
      <label>
        {translate(locale, "editor.level")}
        <input value={level} onChange={(event) => setLevel(event.target.value)} required />
      </label>
      <button type="submit">{translate(locale, "editor.create")}</button>
      {failed ? <p>{translate(locale, "error.load")}</p> : null}
    </form>
  );
}
