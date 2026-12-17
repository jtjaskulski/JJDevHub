import { Navigate, Outlet, useParams } from "react-router";

export function LangGate() {
  const { lang } = useParams();
  if (lang !== "pl" && lang !== "en") {
    return <Navigate to="/pl" replace />;
  }

  return <Outlet />;
}
