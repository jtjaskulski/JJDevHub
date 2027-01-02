import { Navigate, Outlet, useLocation } from "react-router";
import { returnPath } from "./auth/pkce";
import { useRestoredSession } from "./auth/useRestoredSession";
import { IntranetNav } from "./intranet/IntranetNav";
import { InboxStream } from "./intranet/InboxStreamMount";
import { LoadingState } from "./screens/LoadingState";

export function OwnerRoute() {
  const location = useLocation();
  const session = useRestoredSession();

  if (!session.ready) {
    return <LoadingState />;
  }

  if (session.token === null) {
    const next = returnPath(`${location.pathname}${location.search}`);
    return <Navigate to={`/login?next=${encodeURIComponent(next)}`} replace />;
  }

  if (session.role !== "owner") {
    return <Navigate to="/pl" replace />;
  }

  return (
    <>
      <InboxStream />
      <div className="intranet">
        <IntranetNav />
        <div className="intranet-main">
          <Outlet />
        </div>
      </div>
    </>
  );
}
