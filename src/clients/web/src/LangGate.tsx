import { Navigate, Outlet, useParams } from "react-router";
import { bindLocale } from "@jjdevhub/api-client/client";

export function LangGate() {
  const { lang } = useParams();
  if (lang !== "pl" && lang !== "en") {
    return <Navigate to="/pl" replace />;
  }

  bindLocale(() => lang);
  return <Outlet />;
}
