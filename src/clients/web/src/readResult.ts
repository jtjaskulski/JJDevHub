import { isApiProblem, problemFromBody } from "@jjdevhub/api-client/client";

type ApiResult<T> = {
  data?: T;
  error?: unknown;
  response: Response;
};

export function readResult<T>(result: ApiResult<T>): T {
  if (result.response.ok && result.data !== undefined) {
    return result.data;
  }

  if (isApiProblem(result.error)) {
    throw result.error;
  }

  throw problemFromBody(result.error, result.response.status);
}
