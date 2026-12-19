export function gatewayPath(service: string, rawPath: string): string;

export function prefixDocument(
  document: { paths?: Record<string, unknown>; servers?: unknown },
  service: string,
): { paths?: Record<string, unknown> };

export function generate(): Promise<void>;
