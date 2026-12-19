import { useEffect } from "react";
import { Outlet, useLocation, useNavigate } from "react-router";
import { bindUnauthorized } from "@jjdevhub/api-client/client";
import { installSessionReader, loginPathAfterUnauthorized, restoreSession } from "./session";

export function SessionGate() {
  const navigate = useNavigate();
  const location = useLocation();
  const path = location.pathname;

  useEffect(() => {
    installSessionReader();
    bindUnauthorized(() => {
      navigate(loginPathAfterUnauthorized(path));
    });
  }, [navigate, path]);

  useEffect(() => {
    void restoreSession().catch(() => undefined);
  }, []);

  return <Outlet />;
}
