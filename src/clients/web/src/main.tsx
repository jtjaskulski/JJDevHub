import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { createBrowserRouter, RouterProvider } from "react-router";
import { routes } from "./routes";
import { themeStyle } from "./themeStyle";
import "./styles.css";

const style = document.createElement("style");
style.textContent = themeStyle;
document.head.append(style);

const rootElement = document.getElementById("root");
if (rootElement === null) {
  throw new Error("Brak elementu root");
}

createRoot(rootElement).render(
  <StrictMode>
    <RouterProvider router={createBrowserRouter(routes)} />
  </StrictMode>,
);
