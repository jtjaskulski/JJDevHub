import type { Page, Route } from "@playwright/test";

export type MockLesson = {
  title: string;
  html: string;
};

const previewOrigin = "http://127.0.0.1:4173";

const versionsBody = {
  identity: "identity-v0.1.0",
  news: "news-v0.1.0",
  learning: "learning-v0.1.0",
  cv: "cv-v0.1.0",
  contact: "contact-v0.1.0",
  gateway: "gateway-v0.1.0",
};

export async function mockPublicApis(page: Page, lesson: MockLesson): Promise<void> {
  await page.route("**/versions", async (route) => {
    await fulfillJson(route, versionsBody);
  });
  await page.route("**/learning/lessons/lekcja", async (route) => {
    await fulfillJson(route, lessonBody(lesson));
  });
}

export async function remockLesson(page: Page, lesson: MockLesson): Promise<void> {
  await page.unroute("**/learning/lessons/lekcja");
  await page.route("**/learning/lessons/lekcja", async (route) => {
    await fulfillJson(route, lessonBody(lesson));
  });
}

function lessonBody(lesson: MockLesson) {
  return {
    slug: "lekcja",
    courseSlug: "przyklad",
    title: lesson.title,
    html: lesson.html,
    order: 1,
    visibility: "public",
    level: null,
  };
}

async function fulfillJson(route: Route, body: unknown): Promise<void> {
  const request = route.request();
  const origin = request.headers().origin ?? previewOrigin;
  const cors = {
    "Access-Control-Allow-Origin": origin,
    "Access-Control-Allow-Headers": "Accept-Language, Authorization, Content-Type",
    "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
    "Access-Control-Allow-Credentials": "true",
  };
  if (request.method() === "OPTIONS") {
    await route.fulfill({ status: 204, headers: cors });
    return;
  }

  await route.fulfill({
    status: 200,
    contentType: "application/json",
    headers: cors,
    body: JSON.stringify(body),
  });
}
