import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";

type VisibilityFieldProps = {
  value: string;
  onChange: (value: string) => void;
};

export function VisibilityField({ value, onChange }: VisibilityFieldProps) {
  const locale = usePageLocale();
  return (
    <label>
      {translate(locale, "editor.visibility")}
      <select value={value} onChange={(event) => onChange(event.target.value)}>
        <option value="public">{translate(locale, "visibility.public")}</option>
        <option value="students">{translate(locale, "visibility.students")}</option>
        <option value="private">{translate(locale, "visibility.private")}</option>
      </select>
    </label>
  );
}
