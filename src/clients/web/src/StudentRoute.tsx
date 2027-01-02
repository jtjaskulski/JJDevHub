import { Navigate, Outlet, useLocation } from "react-router";
import { returnPath } from "./auth/pkce";
import { useRestoredSession } from "./auth/useRestoredSession";
import { LoadingState } from "./screens/LoadingState";

export function StudentRoute() {
  const location = useLocation();
  const session = useRestoredSession();

  if (!session.ready) {
    return <LoadingState />;
  }

  if (session.token === null) {
    const next = returnPath(`${location.pathname}${location.search}`);
    return <Navigate to={`/login?next=${encodeURIComponent(next)}`} replace />;
  }

  if (session.role !== "student") {
    return <Navigate to="/pl" replace />;
  }

  return <Outlet />;
}
