import { expect, test, type APIRequestContext } from "@playwright/test";

const gateway = process.env.PLAYWRIGHT_GATEWAY ?? "http://127.0.0.1:8080";

test.describe("@live", () => {
  test("live guest sees a public lesson from the gateway", async ({ page, request }) => {
    if (!(await gatewayReady(request))) {
      test.skip(true, "Brama nie odpowiada. @live wymaga działającego AppHosta.");
    }

    const path = process.env.PLAYWRIGHT_LIVE_LESSON ?? "/pl/courses/przyklad/lekcja";
    await page.goto(path);
    const missing = page.getByText("Nie ma takiej strony.");
    if ((await missing.count()) > 0) {
      test.skip(true, "Brak publicznej lekcji pod adresem @live.");
    }

    await expect(page.getByRole("heading").first()).toBeVisible();
    await expect(page.locator("article script")).toHaveCount(0);
    await expect(page.locator("footer")).not.toContainText("web-v");
  });

  test("live owner signs in to intranet", async ({ page, request }) => {
    if (!(await gatewayReady(request))) {
      test.skip(true, "Brama nie odpowiada. @live wymaga działającego Identity.");
    }

    const email = process.env.JJDEVHUB_E2E_OWNER;
    const secret = process.env.JJDEVHUB_E2E_OWNER_SECRET;
    if (email === undefined || email.length === 0 || secret === undefined || secret.length === 0) {
      test.skip(true, "Brak poświadczeń właściciela w środowisku. Scenariusz nie czyta hasła z gita.");
      return;
    }

    await page.goto("/login?next=/intranet");
    await page.getByRole("button", { name: "Zaloguj się" }).click();
    const emailField = page.locator('input[name="email"]');
    if ((await emailField.count()) === 0) {
      test.skip(true, "Identity nie pokazało formularza logowania.");
    }

    await emailField.fill(email);
    await page.locator('input[name="password"]').fill(secret);
    await page.locator("form").evaluate((form) => {
      if (form instanceof HTMLFormElement) {
        form.requestSubmit();
      }
    });
    await expect(page).toHaveURL(/\/intranet/);
    await expect(page.getByRole("heading", { name: "Intranet" })).toBeVisible();
  });
});

async function gatewayReady(request: APIRequestContext): Promise<boolean> {
  try {
    const response = await request.get(`${gateway}/health/live`, { timeout: 2000 });
    return response.ok();
  } catch (error) {
    if (error instanceof Error) {
      return false;
    }

    throw error;
  }
}
