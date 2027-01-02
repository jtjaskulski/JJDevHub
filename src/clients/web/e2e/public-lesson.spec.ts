import { expect, test } from "@playwright/test";
import { mockPublicApis, remockLesson } from "./mockPublicApis";

const lessonTitle = "Lekcja przyklad";
const lessonHtml = "<p>Akapit</p><script>alert(1)</script>";

test.describe("@mocked", () => {
  test.beforeEach(async ({ page }) => {
    await mockPublicApis(page, { title: lessonTitle, html: lessonHtml });
  });

  test("guest sees public lesson without script", async ({ page }) => {
    await page.goto("/pl/courses/przyklad/lekcja");
    await expect(page.getByRole("heading", { name: lessonTitle })).toBeVisible();
    await expect(page.locator("article script")).toHaveCount(0);
    await expect(page.locator("footer")).not.toContainText("web-v");
    await page.goto("/intranet");
    await expect(page).toHaveURL(/\/login/);
    await expect(page.locator("footer")).toContainText("web-v");
  });

  test("guest_does_not_see_lesson_complete", async ({ page }) => {
    await page.goto("/pl/courses/przyklad/lekcja");
    await expect(page.getByRole("heading", { name: lessonTitle })).toBeVisible();
    await expect(page.getByRole("button", { name: "Oznacz lekcję jako ukończoną" })).toHaveCount(0);
  });

  test("lesson_html_drops_javascript_href_and_iframe", async ({ page }) => {
    await remockLesson(page, {
      title: lessonTitle,
      html: '<iframe src="https://evil.example"></iframe><a href="javascript:alert(1)">zle</a><p>Akapit</p>',
    });
    await page.goto("/pl/courses/przyklad/lekcja");
    await expect(page.getByRole("heading", { name: lessonTitle })).toBeVisible();
    await expect(page.locator("article iframe")).toHaveCount(0);
    await expect(page.locator("article")).not.toContainText("javascript:");
    const html = await page.locator("article").innerHTML();
    expect(html.toLowerCase()).not.toContain("javascript:");
  });

  test("intranet_nav_link_ends_on_login", async ({ page }) => {
    await page.goto("/pl/courses/przyklad/lekcja");
    await expect(page.getByRole("heading", { name: lessonTitle })).toBeVisible();
    await page.getByRole("link", { name: "Intranet" }).click();
    await expect(page).toHaveURL(/\/login/);
    await expect(page.getByRole("heading", { name: "Logowanie" })).toBeVisible();
    await expect(page.locator("footer")).toContainText("web-v");
  });

  test("guest_from_intranet_cv_goes_to_login_with_next", async ({ page }) => {
    await page.goto("/intranet/cv");
    await expect(page).toHaveURL(/\/login\?next=/);
    expect(new URL(page.url()).searchParams.get("next")).toBe("/intranet/cv");
    await expect(page.getByRole("heading", { name: "Logowanie" })).toBeVisible();
  });

  test("english_lesson_path_shows_mocked_title", async ({ page }) => {
    await page.goto("/en/courses/przyklad/lekcja");
    await expect(page.getByRole("heading", { name: lessonTitle })).toBeVisible();
    await expect(page.locator("article script")).toHaveCount(0);
    await expect(page.locator("footer")).not.toContainText("web-v");
  });

  test("mocked_lesson_sends_accept_language_pl", async ({ page }) => {
    const language = page.waitForRequest((request) => request.url().includes("/learning/lessons/lekcja"));
    await page.goto("/pl/courses/przyklad/lekcja");
    const request = await language;
    expect(request.headers()["accept-language"]).toBe("pl");
    await expect(page.getByRole("heading", { name: lessonTitle })).toBeVisible();
  });
});
