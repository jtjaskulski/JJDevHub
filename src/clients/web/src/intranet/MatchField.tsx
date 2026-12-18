import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";

type MatchFieldProps = {
  value: string;
  conflict: boolean;
  failed: boolean;
  saving: boolean;
  onChange: (value: string) => void;
  onSave: () => void;
  onReload: () => void;
};

export function MatchField({
  value,
  conflict,
  failed,
  saving,
  onChange,
  onSave,
  onReload,
}: MatchFieldProps) {
  const locale = usePageLocale();
  const conflictText = conflict ? <p>{translate(locale, "editor.conflict")}</p> : null;
  const reload = conflict ? (
    <button type="button" onClick={onReload}>
      {translate(locale, "editor.reload")}
    </button>
  ) : null;
  const failure = failed ? <p>{translate(locale, "error.load")}</p> : null;

  return (
    <>
      <label>
        {translate(locale, "lang.pl")}
        <textarea value={value} onChange={(event) => onChange(event.target.value)} />
      </label>
      <button type="button" onClick={onSave} disabled={saving || conflict}>
        {translate(locale, "editor.save")}
      </button>
      {conflictText}
      {reload}
      {failure}
    </>
  );
}