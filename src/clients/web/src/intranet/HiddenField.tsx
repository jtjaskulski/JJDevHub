import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";

type HiddenFieldProps = {
  checked: boolean;
  onChange: (value: boolean) => void;
};

export function HiddenField({ checked, onChange }: HiddenFieldProps) {
  const locale = usePageLocale();
  return (
    <label className="check-row">
      <input type="checkbox" checked={checked} onChange={(event) => onChange(event.target.checked)} />
      {translate(locale, "editor.hidden")}
    </label>
  );
}
