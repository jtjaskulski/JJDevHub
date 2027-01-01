import { translate } from "@jjdevhub/i18n/translate";
import { usePageLocale } from "../screens/ReadState";
import { CategoryForm } from "./CategoryForm";
import { TechnologyForm } from "./TechnologyForm";

export function CatalogScreen() {
  const locale = usePageLocale();
  return (
    <>
      <h1>{translate(locale, "intranet.catalog")}</h1>
      <CategoryForm />
      <TechnologyForm />
    </>
  );
}
