import { readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vitest/config";
import { faviconPlugin } from "./faviconPlugin.ts";

const webDir = path.dirname(fileURLToPath(import.meta.url));

if (!process.env.VITE_WEB_VERSION) {
  const versionFile = path.resolve(webDir, "../../../versions/web.json");
  const version = JSON.parse(readFileSync(versionFile, "utf8")) as { version: string };
  process.env.VITE_WEB_VERSION = `web-v${version.version}`;
}

export default defineConfig({
  envDir: webDir,
  plugins: [tailwindcss(), react(), faviconPlugin()],
  server: {
    port: 5173,
    strictPort: true,
  },
  test: {
    name: "web",
    environment: "jsdom",
    include: ["src/**/*.test.ts", "src/**/*.test.tsx", "../shared/i18n/**/*.test.ts"],
  },
});
