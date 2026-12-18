import { ApiProvider, clearQueries } from "@jjdevhub/api-client/ApiProvider";
import { cleanup, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { createMemoryRouter, RouterProvider } from "react-router";
import { clearSession, refreshStorageKey } from "../auth/session";
import { routes } from "../routes";
import { calls, installGateway, json, unsignedToken } from "../stubGateway";

class FakeEventSource {
  static instances: FakeEventSource[] = [];

  readonly url: string;

  closed = false;

  private readonly listeners = new Map<string, Set<(event: MessageEvent) => void>>();

  constructor(url: string) {
    this.url = url;
    FakeEventSource.instances.push(this);
  }

  addEventListener(type: string, listener: (event: MessageEvent) => void) {
    const bucket = this.listeners.get(type) ?? new Set();
    bucket.add(listener);
    this.listeners.set(type, bucket);
  }

  removeEventListener(type: string, listener: (event: MessageEvent) => void) {
    this.listeners.get(type)?.delete(listener);
  }

  close() {
    this.closed = true;
  }

  emit(kind: string) {
    const event = new MessageEvent("inquiry", {
      data: JSON.stringify({ kind, id: "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa", sender: "Ada" }),
    });
    for (const listener of this.listeners.get("inquiry") ?? []) {
      listener(event);
    }
  }
}

afterEach(() => {
  cleanup();
  clearSession();
  sessionStorage.clear();
  localStorage.clear();
  FakeEventSource.instances = [];
  vi.unstubAllGlobals();
});

beforeEach(() => {
  clearQueries();
  installGateway();
  vi.stubGlobal("EventSource", FakeEventSource);
});

function renderAt(entry: string) {
  const router = createMemoryRouter(routes, { initialEntries: [entry] });
  render(
    <ApiProvider>
      <RouterProvider router={router} />
    </ApiProvider>,
  );
  return router;
}

function signInOwner() {
  sessionStorage.setItem(refreshStorageKey, "refresh-1");
  installGateway({
    role: "owner",
    routes: (url) => {
      if (url.pathname === "/contact/inquiries/students" || url.pathname === "/contact/inquiries/recruiters") {
        return json([]);
      }
      return null;
    },
  });
}

function gets(path: string) {
  return calls.filter((call) => call.method === "GET" && call.url === path);
}

it("student_event_refreshes_only_the_student_inbox", async () => {
  signInOwner();
  renderAt("/intranet/contact/students");
  await screen.findByRole("heading", { name: "Skrzynka studentów" });
  await waitFor(() => {
    expect(FakeEventSource.instances).toHaveLength(1);
  });
  const beforeStudents = gets("/contact/inquiries/students").length;
  const beforeRecruiters = gets("/contact/inquiries/recruiters").length;
  FakeEventSource.instances[0]?.emit("student");
  await waitFor(() => {
    expect(gets("/contact/inquiries/students").length).toBeGreaterThan(beforeStudents);
  });
  expect(gets("/contact/inquiries/recruiters")).toHaveLength(beforeRecruiters);
});

it("recruiter_event_does_not_refresh_the_student_inbox", async () => {
  signInOwner();
  renderAt("/intranet/contact/students");
  await screen.findByRole("heading", { name: "Skrzynka studentów" });
  await waitFor(() => {
    expect(FakeEventSource.instances).toHaveLength(1);
  });
  const beforeStudents = gets("/contact/inquiries/students").length;
  FakeEventSource.instances[0]?.emit("recruiter");
  await waitFor(() => {
    expect(gets("/contact/inquiries/students")).toHaveLength(beforeStudents);
  });
});

it("stream_url_has_the_token_and_the_list_does_not", async () => {
  signInOwner();
  renderAt("/intranet/contact/students");
  await screen.findByRole("heading", { name: "Skrzynka studentów" });
  await waitFor(() => {
    expect(FakeEventSource.instances).toHaveLength(1);
  });
  const stream = FakeEventSource.instances[0]?.url ?? "";
  expect(stream).toContain("/contact/inquiries/stream");
  expect(stream).toContain(`access_token=${encodeURIComponent(unsignedToken("owner"))}`);
  const list = gets("/contact/inquiries/students")[0];
  expect(list?.search.includes("access_token")).toBe(false);
  expect(list?.authorization).toContain("Bearer ");
});

it("leaving_intranet_closes_the_stream", async () => {
  signInOwner();
  const router = renderAt("/intranet");
  await screen.findByRole("heading", { name: "Intranet" });
  await waitFor(() => {
    expect(FakeEventSource.instances).toHaveLength(1);
  });
  await router.navigate("/pl");
  await waitFor(() => {
    expect(FakeEventSource.instances[0]?.closed).toBe(true);
  });
});
