import { useEffect, useState } from "react";
import { Navigate, Outlet, useLocation } from "react-router";
import { returnPath } from "./auth/pkce";
import { readAccessToken, readRole, restoreSession } from "./auth/session";
import { IntranetNav } from "./intranet/IntranetNav";
import { InboxStream } from "./intranet/InboxStreamMount";
import { LoadingState } from "./screens/LoadingState";

export function OwnerRoute() {
  const location = useLocation();
  const [ready, setReady] = useState(false);

  useEffect(() => {
    let active = true;
    void restoreSession()
      .catch(() => false)
      .then(() => {
        if (active) {
          setReady(true);
        }
      });
    return () => {
      active = false;
    };
  }, []);

  if (!ready) {
    return <LoadingState />;
  }

  if (readAccessToken() === null) {
    const next = returnPath(`${location.pathname}${location.search}`);
    return <Navigate to={`/login?next=${encodeURIComponent(next)}`} replace />;
  }

  if (readRole() !== "owner") {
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
