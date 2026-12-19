import { useState } from "react";
import { MatchField } from "./MatchField";
import { sectionTag } from "./sectionTag";
import { useSaveWithMatch } from "./useSaveWithMatch";

type CvSectionProps = {
  label: string;
  text: string;
  version: number | string;
  onSave: (text: string, etag: string) => Promise<Response>;
  onReload: () => Promise<void>;
};

export function CvSection({ label, text, version, onSave, onReload }: CvSectionProps) {
  const saver = useSaveWithMatch();
  const [draft, setDraft] = useState<string | null>(null);
  const [savedTag, setSavedTag] = useState<string | null>(null);
  const value = draft ?? text;
  const etag = savedTag ?? sectionTag(version);

  async function save() {
    if (etag === null) {
      return;
    }

    const response = await saver.save(() => onSave(value, etag));
    if (response === null) {
      return;
    }

    const next = response.headers.get("ETag");
    if (next !== null && next.length > 0) {
      setSavedTag(next);
    }
  }

  async function reload() {
    await onReload();
    setDraft(null);
    setSavedTag(null);
    saver.clearConflict();
  }

  return (
    <section>
      <h2>{label}</h2>
      <MatchField
        value={value}
        conflict={saver.conflict}
        failed={saver.failed || etag === null}
        saving={saver.saving}
        onChange={setDraft}
        onSave={() => {
          void save();
        }}
        onReload={() => {
          void reload();
        }}
      />
    </section>
  );
}