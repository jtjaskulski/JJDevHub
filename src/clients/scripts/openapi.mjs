import { existsSync, mkdirSync, readFileSync, readdirSync, rmSync, writeFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";
import openapiTS, { astToString } from "openapi-typescript";

const services = ["gateway", "learning", "news", "cv", "contact", "identity"];

const scriptsDir = path.dirname(fileURLToPath(import.meta.url));
const clientsDir = path.resolve(scriptsDir, "..");
const repoRoot = path.resolve(clientsDir, "../..");
const openApiDir = path.join(repoRoot, "deploy", "openapi");
const generatedDir = path.join(clientsDir, "shared", "api-client", "generated");

export function gatewayPath(service, rawPath) {
  if (service === "gateway") {
    return rawPath;
  }

  if (service === "identity" && isIdentityRoot(rawPath)) {
    return rawPath;
  }

  if (rawPath === "/") {
    return `/${service}`;
  }

  return `/${service}${rawPath}`;
}

export function prefixDocument(document, service) {
  const copy = structuredClone(document);
  delete copy.servers;
  const source = copy.paths ?? {};
  const paths = {};
  for (const [rawPath, operation] of Object.entries(source)) {
    paths[gatewayPath(service, rawPath)] = operation;
  }

  copy.paths = paths;
  return copy;
}

function isIdentityRoot(rawPath) {
  return (
    rawPath === "/connect" ||
    rawPath.startsWith("/connect/") ||
    rawPath === "/.well-known" ||
    rawPath.startsWith("/.well-known/")
  );
}

function assertContract(service, document) {
  const paths = Object.keys(document.paths ?? {});
  if (service === "gateway" && !paths.includes("/versions")) {
    fail("deploy/openapi/gateway.json nie ma /versions");
  }

  if (service === "learning" && !paths.some((item) => item.toLowerCase().includes("lesson"))) {
    fail("deploy/openapi/learning.json nie ma ścieżki lekcji");
  }
}

function fail(message) {
  console.error(message);
  process.exit(1);
}

function readDocument(service) {
  const sourcePath = path.join(openApiDir, `${service}.json`);
  if (!existsSync(sourcePath)) {
    fail(`Brak ${sourcePath}`);
  }

  const document = JSON.parse(readFileSync(sourcePath, "utf8"));
  assertContract(service, document);
  return document;
}

async function render(service) {
  const prefixed = prefixDocument(readDocument(service), service);
  const ast = await openapiTS(prefixed);
  const rendered = typeof ast === "string" ? ast : astToString(ast);
  let text = rendered.replaceAll("\r\n", "\n");
  if (!text.endsWith("\n")) {
    text += "\n";
  }

  return text;
}

function writeGenerated(files) {
  mkdirSync(generatedDir, { recursive: true });
  const expected = new Set(files.map((file) => `${file.service}.ts`));
  for (const entry of readdirSync(generatedDir)) {
    if (!expected.has(entry)) {
      rmSync(path.join(generatedDir, entry), { recursive: true, force: true });
    }
  }

  for (const file of files) {
    writeFileSync(path.join(generatedDir, `${file.service}.ts`), file.text);
  }
}

export async function generate() {
  const files = [];
  for (const service of services) {
    files.push({ service, text: await render(service) });
  }

  writeGenerated(files);
}

function invokedDirectly() {
  const argument = process.argv[1];
  if (!argument) {
    return false;
  }

  return pathToFileURL(argument).href === import.meta.url;
}

if (invokedDirectly()) {
  await generate();
}
