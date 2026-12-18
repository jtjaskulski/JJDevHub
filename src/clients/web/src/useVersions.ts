import { useApiClient } from "@jjdevhub/api-client/ApiProvider";
import { useReadQuery } from "@jjdevhub/api-client/query";
import { readResult } from "./readResult";

const fields = ["identity", "news", "learning", "cv", "contact", "gateway"] as const;

export type VersionField = (typeof fields)[number];

export const versionFields: readonly VersionField[] = fields;

export function useVersions() {
  const client = useApiClient();
  return useReadQuery(["versions"], async () => readResult(await client.gateway.GET("/versions")));
}
