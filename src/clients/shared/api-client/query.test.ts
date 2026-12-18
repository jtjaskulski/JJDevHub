import { QueryClient } from "@tanstack/react-query";
import { afterEach, expect, it, vi } from "vitest";
import type { ApiProblem } from "./client";
import { projectionQueryOptions, readQueryOptions } from "./query";

afterEach(() => {
  vi.useRealTimers();
});

it("projection_query_retries_not_found_five_times", async () => {
  vi.useFakeTimers();
  const timeouts = vi.spyOn(globalThis, "setTimeout");
  let calls = 0;
  const pending = queryClient().fetchQuery(
    projectionQueryOptions(["create", "lesson"], async () => {
      calls += 1;
      throw notFound("Nie znaleziono");
    }),
  );
  const assertion = expect(pending).rejects.toMatchObject({ type: "learning.lesson.not_found", status: 404 });
  await vi.runAllTimersAsync();
  await assertion;
  expect(calls).toBe(6);
  const delays = timeoutDelays(timeouts.mock.calls);
  expect(delays).toHaveLength(5);
  for (let index = 1; index < delays.length; index += 1) {
    const previous = delays[index - 1] ?? 0;
    const current = delays[index] ?? 0;
    expect(current).toBeGreaterThan(previous);
  }
});

it("projection_query_stops_on_success", async () => {
  vi.useFakeTimers();
  let calls = 0;
  const pending = queryClient().fetchQuery(
    projectionQueryOptions(["create", "lesson"], async () => {
      calls += 1;
      if (calls === 1) {
        throw notFound("Nie znaleziono");
      }

      return { slug: "intro" };
    }),
  );
  const assertion = expect(pending).resolves.toEqual({ slug: "intro" });
  await vi.runAllTimersAsync();
  await assertion;
  expect(calls).toBe(2);
});

it("existing_read_does_not_retry_not_found", async () => {
  let calls = 0;
  const pending = queryClient().fetchQuery(
    readQueryOptions(["lesson", "missing"], async () => {
      calls += 1;
      throw notFound("Lekcja nie istnieje");
    }),
  );

  await expect(pending).rejects.toMatchObject({ type: "learning.lesson.not_found", status: 404 });
  expect(calls).toBe(1);
});

it("client_error_is_not_retried", async () => {
  const polish = await attempts(readQueryOptions, unauthorized("Nie znaleziono"));
  const english = await attempts(projectionQueryOptions, unauthorized("Lesson does not exist."));
  const invalid = await attempts(projectionQueryOptions, problem(422, "learning.lesson.body_blank", "Treść lekcji jest pusta."));

  expect(polish.calls).toBe(1);
  expect(english.calls).toBe(1);
  expect(invalid.calls).toBe(1);
  expect(polish.error.type).toBe("learning.lesson.not_found");
  expect(english.error.type).toBe("learning.lesson.not_found");
  expect(invalid.error.type).toBe("learning.lesson.body_blank");
  expect(polish.error.type).not.toBe(polish.error.title);
  expect(english.error.type).not.toBe(english.error.title);
});

function queryClient() {
  return new QueryClient({
    defaultOptions: {
      queries: {
        retry: false,
      },
    },
  });
}

function notFound(title: string): ApiProblem {
  return problem(404, "learning.lesson.not_found", title);
}

function unauthorized(title: string): ApiProblem {
  return problem(401, "learning.lesson.not_found", title);
}

function problem(status: number, type: string, title: string): ApiProblem {
  return { status, type, title };
}

function timeoutDelays(calls: readonly unknown[][]): number[] {
  const delays: number[] = [];
  for (const call of calls) {
    const delay = call[1];
    if (typeof delay === "number" && delay > 0) {
      delays.push(delay);
    }
  }

  return delays;
}

async function attempts(
  options: typeof readQueryOptions | typeof projectionQueryOptions,
  error: ApiProblem,
): Promise<{ calls: number; error: ApiProblem }> {
  let calls = 0;
  try {
    await queryClient().fetchQuery(
      options(["create", "lesson"], async () => {
        calls += 1;
        throw error;
      }),
    );
  } catch (caught) {
    if (isProblem(caught)) {
      return { calls, error: caught };
    }

    throw caught;
  }

  throw new Error("Odczyt nie zwrócił błędu.");
}

function isProblem(error: unknown): error is ApiProblem {
  if (typeof error !== "object" || error === null) {
    return false;
  }

  return "type" in error && "title" in error && "status" in error;
}
