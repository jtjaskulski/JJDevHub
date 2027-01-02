import { type FormEvent, useState } from "react";
import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";
import { created } from "./writeOk";

type ProfileCreateProps = {
  onCreated: () => Promise<void>;
};

export function ProfileCreate({ onCreated }: ProfileCreateProps) {
  const locale = usePageLocale();
  const client = useApiClient();
  const [headlinePl, setHeadlinePl] = useState("");
  const [headlineEn, setHeadlineEn] = useState("");
  const [failed, setFailed] = useState(false);

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFailed(false);
    const result = await client.cv.POST("/cv/profiles", {
      body: { headlinePl, headlineEn, hidden: false },
    });
    if (!created(result.response)) {
      setFailed(true);
      return;
    }

    await onCreated();
  }

  return (
    <form className="editor-card" method="post" onSubmit={(event) => void onSubmit(event)}>
      <h2>{translate(locale, "cv.profile")}</h2>
      <p className="muted">{translate(locale, "cv.profileHint")}</p>
      <div className="editor-grid">
        <label>
          {translate(locale, "editor.headlinePl")}
          <textarea value={headlinePl} onChange={(event) => setHeadlinePl(event.target.value)} required />
        </label>
        <label>
          {translate(locale, "editor.headlineEn")}
          <textarea value={headlineEn} onChange={(event) => setHeadlineEn(event.target.value)} required />
        </label>
      </div>
      <button type="submit">{translate(locale, "editor.create")}</button>
      {failed ? <p>{translate(locale, "error.load")}</p> : null}
    </form>
  );
}
