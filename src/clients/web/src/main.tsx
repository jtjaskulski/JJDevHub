import { ApiProvider } from "@jjdevhub/api-client/ApiProvider";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { createBrowserRouter, RouterProvider } from "react-router";
import { installSessionReader } from "./auth/session";
import { routes } from "./routes";
import { bootTheme } from "./theme";
import { themeStyle } from "./themeStyle";
import "./styles.css";

installSessionReader();

const style = document.createElement("style");
style.textContent = themeStyle;
document.head.append(style);
bootTheme();

const rootElement = document.getElementById("root");
if (rootElement === null) {
  throw new Error("Brak elementu root");
}

createRoot(rootElement).render(
  <StrictMode>
    <ApiProvider>
      <RouterProvider router={createBrowserRouter(routes)} />
    </ApiProvider>
  </StrictMode>,
);
