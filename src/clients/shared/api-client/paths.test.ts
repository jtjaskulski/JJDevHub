import { readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { expect, it } from "vitest";
import { gatewayPath, prefixDocument } from "../../scripts/openapi.mjs";

const here = path.dirname(fileURLToPath(import.meta.url));
const repoRoot = path.resolve(here, "../../../..");

it("gateway_paths_are_prefixed_from_the_document", () => {
  expect(gatewayPath("learning", "/lessons/{slug}")).toBe("/learning/lessons/{slug}");
  expect(gatewayPath("identity", "/connect/authorize")).toBe("/connect/authorize");
  expect(gatewayPath("identity", "/.well-known/openid-configuration")).toBe("/.well-known/openid-configuration");
  expect(gatewayPath("identity", "/register")).toBe("/identity/register");
  expect(gatewayPath("cv", "/")).toBe("/cv");
  expect(gatewayPath("gateway", "/versions")).toBe("/versions");

  const prefixed = prefixDocument(
    {
      servers: [{ url: "http://127.0.0.1:8081" }],
      paths: { "/lessons/{slug}": { get: {} }, "/connect/authorize": { get: {} } },
    },
    "identity",
  );
  expect(prefixed.paths?.["/identity/lessons/{slug}"]).toBeDefined();
  expect(prefixed.paths?.["/connect/authorize"]).toBeDefined();
  expect(prefixed).not.toHaveProperty("servers");

  const gatewayPaths = readPaths(path.join(repoRoot, "deploy/openapi/gateway.json"));
  const learningPaths = readPaths(path.join(repoRoot, "deploy/openapi/learning.json"));
  expect(Object.keys(gatewayPaths)).toContain("/versions");
  expect(Object.keys(learningPaths).some((item) => item.toLowerCase().includes("lesson"))).toBe(true);

  const learningClient = readFileSync(path.join(here, "generated/learning.ts"), "utf8");
  const identityClient = readFileSync(path.join(here, "generated/identity.ts"), "utf8");
  expect(learningClient).toContain('"/learning/lessons/{slug}"');
  expect(identityClient).toContain('"/connect/authorize"');
  expect(identityClient).toContain('"/identity/register"');
  expect(identityClient).not.toContain('"/identity/connect');
});

function readPaths(file: string): Record<string, unknown> {
  const parsed: unknown = JSON.parse(readFileSync(file, "utf8"));
  if (!isRecord(parsed) || !isRecord(parsed.paths)) {
    throw new Error(`Brak paths w ${file}`);
  }

  return parsed.paths;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}
