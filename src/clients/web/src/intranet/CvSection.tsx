import { useState } from "react";
import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";
import { EditorStatus } from "./EditorStatus";
import { HiddenField } from "./HiddenField";
import { sectionTag } from "./sectionTag";
import { useSaveWithMatch } from "./useSaveWithMatch";

type CvSectionProps = {
  label: string;
  textPl: string;
  textEn: string;
  hidden: boolean;
  version: number | string;
  onSave: (textPl: string, textEn: string, hidden: boolean, etag: string) => Promise<Response>;
  onReload: () => Promise<void>;
  onRemove?: (etag: string) => Promise<Response>;
};

type CvDraft = {
  textPl: string;
  textEn: string;
  hidden: boolean;
};

export function CvSection({
  label,
  textPl,
  textEn,
  hidden,
  version,
  onSave,
  onReload,
  onRemove,
}: CvSectionProps) {
  const locale = usePageLocale();
  const saver = useSaveWithMatch();
  const remover = useSaveWithMatch();
  const [draft, setDraft] = useState<CvDraft | null>(null);
  const [savedTag, setSavedTag] = useState<string | null>(null);
  const value = draft ?? { textPl, textEn, hidden };
  const etag = savedTag ?? sectionTag(version);

  async function save() {
    if (etag === null) {
      return;
    }

    const response = await saver.save(() => onSave(value.textPl, value.textEn, value.hidden, etag));
    if (response === null) {
      return;
    }

    const next = response.headers.get("ETag");
    if (next !== null && next.length > 0) {
      setSavedTag(next);
    }
  }

  async function remove() {
    if (etag === null || onRemove === undefined) {
      return;
    }

    const response = await remover.save(() => onRemove(etag));
    if (response === null) {
      return;
    }

    await onReload();
  }

  async function reload() {
    await onReload();
    setDraft(null);
    setSavedTag(null);
    saver.clearConflict();
    remover.clearConflict();
  }

  const removeButton =
    onRemove === undefined ? null : (
      <button type="button" className="button-secondary" onClick={() => void remove()} disabled={remover.saving}>
        {translate(locale, "editor.remove")}
      </button>
    );

  return (
    <section className="editor-card">
      <h2>{label}</h2>
      <div className="editor-grid">
        <label>
          {translate(locale, "lang.pl")}
          <textarea
            value={value.textPl}
            onChange={(event) => setDraft({ ...value, textPl: event.target.value })}
          />
        </label>
        <label>
          {translate(locale, "editor.textEn")}
          <textarea
            value={value.textEn}
            onChange={(event) => setDraft({ ...value, textEn: event.target.value })}
          />
        </label>
      </div>
      <HiddenField checked={value.hidden} onChange={(next) => setDraft({ ...value, hidden: next })} />
      <div className="editor-actions">
        <button type="button" onClick={() => void save()} disabled={saver.saving || saver.conflict}>
          {translate(locale, "editor.save")}
        </button>
        {removeButton}
      </div>
      <EditorStatus
        conflict={saver.conflict || remover.conflict}
        failed={saver.failed || remover.failed || etag === null}
        onReload={() => {
          void reload();
        }}
      />
    </section>
  );
}
