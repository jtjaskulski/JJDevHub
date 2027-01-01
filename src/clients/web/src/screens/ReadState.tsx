import { type ReactNode } from "react";
import { useParams } from "react-router";
import { isApiProblem } from "@jjdevhub/api-client/client";
import { type Locale, resolveLocale } from "@jjdevhub/i18n/locale";
import { translate } from "@jjdevhub/i18n/translate";
import { LoadingState } from "./LoadingState";

type ReadQuery<T> = {
  isPending: boolean;
  isError: boolean;
  error: unknown;
  data: T | undefined;
};

export function usePageLocale(): Locale {
  const { lang } = useParams();
  return resolveLocale(lang);
}

export function ReadState<T>({
  query,
  empty,
  children,
}: {
  query: ReadQuery<T>;
  empty?: (data: T) => boolean;
  children: (data: T) => ReactNode;
}) {
  const locale = usePageLocale();
  if (query.isPending) {
    return <LoadingState />;
  }

  if (query.isError || query.data === undefined) {
    return <p>{translate(locale, statusKey(query.error))}</p>;
  }

  if (empty !== undefined && empty(query.data)) {
    return <p>{translate(locale, "empty.list")}</p>;
  }

  return children(query.data);
}

function statusKey(error: unknown): "error.notFound" | "error.load" {
  if (isApiProblem(error) && error.status === 404) {
    return "error.notFound";
  }

  return "error.load";
}
