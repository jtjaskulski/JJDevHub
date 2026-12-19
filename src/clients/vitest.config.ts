import path from "node:path";
import { fileURLToPath } from "node:url";
import { defineConfig } from "vitest/config";

const clientsDir = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(clientsDir, "../..");

export default defineConfig({
  root: repoRoot,
  test: {
    projects: [
      {
        test: {
          name: "theme",
          root: clientsDir,
          environment: "node",
          include: ["shared/theme/**/*.test.ts"],
        },
      },
      {
        test: {
          name: "api-client",
          root: clientsDir,
          environment: "node",
          include: ["shared/api-client/**/*.test.ts"],
        },
      },
      path.join(clientsDir, "web/vite.config.ts"),
    ],
    coverage: {
      provider: "v8",
      reporter: ["lcovonly"],
      reportsDirectory: path.join(repoRoot, "artifacts/coverage"),
      clean: false,
      include: ["**/*.{ts,tsx}"],
      exclude: [
        "**/node_modules/**",
        "**/.git/**",
        "**/dist/**",
        "**/*.test.ts",
        "**/*.test.tsx",
        "**/*.d.ts",
        "**/*.config.ts",
        "**/api-client/generated/**",
        "**/*.spec.ts",
        "**/e2e/**",
        "**/playwright.config.ts",
      ],
    },
  },
});
