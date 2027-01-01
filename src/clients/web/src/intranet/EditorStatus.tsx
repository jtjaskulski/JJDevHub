import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";

type EditorStatusProps = {
  conflict: boolean;
  failed: boolean;
  onReload: () => void;
};

export function EditorStatus({ conflict, failed, onReload }: EditorStatusProps) {
  const locale = usePageLocale();
  const conflictText = conflict ? <p>{translate(locale, "editor.conflict")}</p> : null;
  const reload = conflict ? (
    <button type="button" className="button-secondary" onClick={onReload}>
      {translate(locale, "editor.reload")}
    </button>
  ) : null;
  const failure = failed ? <p>{translate(locale, "error.load")}</p> : null;
  return (
    <>
      {conflictText}
      {reload}
      {failure}
    </>
  );
}
