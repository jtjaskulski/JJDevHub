import { useCallback } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { isApiProblem } from "./client";

export const projectionRetryLimit = 5;

export function projectionDelay(failureCount: number): number {
  return 100 * 2 ** failureCount;
}

export function retryNotFoundAfterCreate(failureCount: number, error: unknown): boolean {
  return failureCount < projectionRetryLimit && isApiProblem(error) && error.status === 404;
}

export function readQueryOptions<T>(queryKey: readonly unknown[], queryFn: () => Promise<T>) {
  return {
    queryKey,
    queryFn,
    retry: false,
  };
}

export function projectionQueryOptions<T>(mutationKey: readonly unknown[], queryFn: () => Promise<T>) {
  return {
    queryKey: [...mutationKey, "projection"],
    queryFn,
    retry: retryNotFoundAfterCreate,
    retryDelay: projectionDelay,
  };
}

export function useReadQuery<T>(queryKey: readonly unknown[], queryFn: () => Promise<T>) {
  return useQuery(readQueryOptions(queryKey, queryFn));
}

export function usePolledQuery<T>(
  queryKey: readonly unknown[],
  enabled: boolean,
  queryFn: () => Promise<T>,
  interval: (data: T | undefined, failed: boolean) => number | false,
) {
  return useQuery({
    queryKey,
    enabled,
    queryFn,
    retry: false,
    refetchInterval: (query) => interval(query.state.data, query.state.status === "error"),
  });
}

export function useProjectionQuery<T>(mutationKey: readonly unknown[], queryFn: () => Promise<T>) {
  return useQuery(projectionQueryOptions(mutationKey, queryFn));
}

export function useCommandMutation<TData, TVariables>(
  mutationKey: readonly unknown[],
  mutationFn: (variables: TVariables) => Promise<TData>,
) {
  return useMutation({
    mutationKey,
    mutationFn,
  });
}

export function useCreateMutation<TData, TVariables>(
  mutationKey: readonly unknown[],
  mutationFn: (variables: TVariables) => Promise<TData>,
) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationKey,
    mutationFn,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: [...mutationKey, "projection"] });
    },
  });
}

export function useInvalidateKey() {
  const queryClient = useQueryClient();
  return useCallback((queryKey: readonly unknown[]) => {
    void queryClient.invalidateQueries({ queryKey: [...queryKey] });
  }, [queryClient]);
}
