import { type FormEvent, useState } from "react";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";
import { created } from "./writeOk";

type TextCreateProps = {
  path: "/cv/positions" | "/cv/educations" | "/cv/activities" | "/cv/languages";
  titleKey: string;
  onCreated: () => Promise<void>;
};

export function TextCreate({ path, titleKey, onCreated }: TextCreateProps) {
  const locale = usePageLocale();
  const client = useApiClient();
  const [textPl, setTextPl] = useState("");
  const [textEn, setTextEn] = useState("");
  const [failed, setFailed] = useState(false);

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFailed(false);
    const result = await client.cv.POST(path, {
      body: { textPl, textEn, hidden: false },
    });
    if (!created(result.response)) {
      setFailed(true);
      return;
    }

    setTextPl("");
    setTextEn("");
    await onCreated();
  }

  return (
    <form className="editor-card" method="post" onSubmit={(event) => void onSubmit(event)}>
      <h2>{translate(locale, titleKey)}</h2>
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
      <button type="submit">{translate(locale, "editor.create")}</button>
      {failed ? <p>{translate(locale, "error.load")}</p> : null}
    </form>
  );
}
