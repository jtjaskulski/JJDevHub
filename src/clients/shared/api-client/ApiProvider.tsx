import { createContext, useContext, type ReactNode } from "react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createClient, gatewayBase } from "./client";

type ApiProviderProps = {
  children: ReactNode;
};

type ApiClient = ReturnType<typeof createClient>;

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: false,
    },
  },
});

const client = createClient(gatewayBase(), "pl");

const ApiContext = createContext<ApiClient | null>(null);

export function clearQueries(): void {
  queryClient.clear();
}

export function ApiProvider({ children }: ApiProviderProps) {
  return (
    <QueryClientProvider client={queryClient}>
      <ApiContext.Provider value={client}>{children}</ApiContext.Provider>
    </QueryClientProvider>
  );
}

export function useApiClient(): ApiClient {
  const value = useContext(ApiContext);
  if (value === null) {
    throw new Error("Brak klienta API");
  }

  return value;
}
