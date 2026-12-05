import { expect, test } from "@playwright/test";

import {
  DEMO_EMAIL,
  DISCOVERY_ID,
  INTERVIEW_ID,
  PLAN_ID,
  authenticate,
  mockBackend,
} from "./support";

test("landing page and every public account flow work", async ({ page }) => {
  const backend = await mockBackend(page);

  await page.goto("/");
  await expect(page.getByRole("heading", { name: /talk your way to interview-ready/i })).toBeVisible();
  await expect(page.getByRole("heading", { name: /one learns you\. one challenges you\./i })).toBeVisible();
  await expect(page.getByRole("heading", { name: /everything you need to prepare seriously/i })).toBeVisible();
  await page.getByRole("link", { name: "Start practicing" }).click();
  await expect(page).toHaveURL(/\/register$/);

  await page.getByLabel("Username").fill("demo-candidate");
  await page.getByLabel("Email").fill(DEMO_EMAIL);
  await page.getByLabel("Password").fill("Correct-Horse-Battery-42!");
  await page.getByRole("button", { name: "Create account" }).click();
  await expect(page).toHaveURL(/\/verify-email\?email=/);
  await expect(page.getByLabel("Email")).toHaveValue(DEMO_EMAIL);
  await page.getByRole("button", { name: "Resend code" }).click();
  await page.getByLabel("Verification code").fill("123456");
  await page.getByRole("button", { name: "Verify" }).click();
  await expect(page).toHaveURL(/\/login$/);

  await page.getByRole("link", { name: "Forgot password\?" }).click();
  await page.getByLabel("Email").fill(DEMO_EMAIL);
  await page.getByRole("button", { name: "Send code" }).click();
  await expect(page).toHaveURL(/\/reset-password\?email=/);
  await page.getByLabel("Reset code").fill("654321");
  await page.getByLabel("New password").fill("Another-Strong-Password-42!");
  await page.getByRole("button", { name: "Update password" }).click();
  await expect(page).toHaveURL(/\/login$/);

  await page.getByLabel("Email").fill(DEMO_EMAIL);
  await page.getByLabel("Password").fill("Another-Strong-Password-42!");
  await page.getByRole("button", { name: "Sign in" }).click();
  await expect(page).toHaveURL(/\/app$/);
  await expect(page.getByRole("heading", { name: "Welcome, Demo Candidate" })).toBeVisible();

  expect(backend.calls.map((call) => call.path)).toEqual(
    expect.arrayContaining([
      "/auth/register",
      "/auth/resend-verification-code",
      "/auth/verify-email",
      "/auth/forgot-password",
      "/auth/reset-password",
      "/auth/login",
    ]),
  );
});

test("authenticated candidate can complete the main interview preparation journey", async ({
  page,
}) => {
  await authenticate(page);
  const backend = await mockBackend(page);

  await page.goto("/app");
  await expect(page.getByRole("heading", { name: "Welcome, Demo Candidate" })).toBeVisible();
  await expect(page.getByRole("heading", { name: "Your journey" })).toBeVisible();

  await page.goto("/app/discovery");
  await expect(page.getByRole("heading", { name: "No Discovery sessions yet" })).toBeVisible();
  await page.getByRole("button", { name: "New Discovery session" }).click();
  await expect(page).toHaveURL(new RegExp(`/app/discovery/${DISCOVERY_ID}$`));
  await expect(page.getByRole("heading", { name: "Discovery session" })).toBeVisible();
  await expect(page.getByText("Tell me about a project you are proud of.")).toBeVisible();
  await page.getByRole("button", { name: "Start voice session" }).click();
  await expect(page.getByRole("alert")).toContainText("voice worker is waking up");
  await page.getByRole("button", { name: "Finish & build my profile" }).click();
  await expect(page.getByText("Session completed.")).toBeVisible();

  await page.goto("/app/profile");
  await expect(page.getByRole("heading", { name: "My profile" })).toBeVisible();
  await page.getByLabel("Professional title").fill("Software Engineer");
  await page.getByLabel("Current role").fill("Frontend Developer");
  await page.getByLabel("Years of experience").fill("4");
  await page.getByLabel("Target role").fill("Senior Frontend Engineer");
  await page.getByLabel("Professional summary").fill("I build accessible, reliable web apps.");
  await page.getByLabel("Career goals").fill("Lead product engineering teams.");
  await page.getByPlaceholder("Type a skill and press Enter").fill("React, TypeScript");
  await page.getByRole("button", { name: "Add", exact: true }).click();
  await page.getByRole("button", { name: "Add project" }).click();
  await page.getByLabel("Project name").fill("CoachInterv");
  await page.getByLabel("Description").fill("An AI voice interview coaching platform.");
  await page.getByLabel("Technologies").fill("React, ASP.NET Core, Python");
  await page.getByRole("button", { name: "Save changes" }).click();
  await expect(page.getByText("Profile saved.")).toBeVisible();
  await page.getByRole("button", { name: "Confirm profile" }).click();
  await expect(page.getByText("Profile confirmed. You can now generate an interview plan.")).toBeVisible();

  await page.goto("/app/plans");
  await expect(page.getByRole("heading", { name: "No plans yet" })).toBeVisible();
  await page.goto("/app/interviews");
  await expect(page.getByRole("heading", { name: "No interviews yet" })).toBeVisible();
  await page.goto("/app/plans");
  await page.getByRole("button", { name: "Generate new plan" }).click();
  await expect(page).toHaveURL(new RegExp(`/app/plans/${PLAN_ID}$`));
  await expect(page.getByRole("heading", { name: "Senior Frontend Engineer" })).toBeVisible();
  await expect(page.getByRole("heading", { name: "React performance" })).toBeVisible();

  await page.getByRole("button", { name: "Start interview with this plan" }).click();
  await expect(page).toHaveURL(new RegExp(`/app/interviews/${INTERVIEW_ID}$`));
  await expect(page.getByRole("heading", { name: "Technical interview" })).toBeVisible();
  await expect(
    page.getByText("How would you improve rendering performance in a React application?"),
  ).toBeVisible();

  await page.getByRole("button", { name: "Start voice session" }).click();
  await expect(page.getByRole("alert")).toContainText("voice worker is waking up");
  await expect(page.getByRole("button", { name: "Reconnect" })).toBeVisible();

  await page.getByRole("button", { name: "Complete interview" }).click();
  await expect(page.getByText("Session completed.")).toBeVisible();
  await page.getByRole("link", { name: "View evaluation" }).click();
  await expect(page.getByRole("heading", { name: "Interview evaluation" })).toBeVisible();
  await page.getByRole("button", { name: "Generate evaluation" }).click();
  await expect(page.getByText("Clear reasoning")).toBeVisible();
  await expect(page.getByText("86")).toBeVisible();

  expect(backend.calls.map((call) => call.path)).toEqual(
    expect.arrayContaining([
      "/discovery/sessions",
      `/discovery/sessions/${DISCOVERY_ID}/complete`,
      `/discovery/sessions/${DISCOVERY_ID}/voice/start`,
      `/discovery/sessions/${DISCOVERY_ID}/voice/token`,
      "/candidate-profile",
      "/candidate-profile/confirm",
      "/interview-plans/generate",
      "/interview-sessions",
      `/interview-sessions/${INTERVIEW_ID}/voice/start`,
      `/interview-sessions/${INTERVIEW_ID}/voice/token`,
      `/interview-sessions/${INTERVIEW_ID}/complete`,
      `/interview-evaluations/${INTERVIEW_ID}/generate`,
    ]),
  );
});

test("protected routes redirect signed-out visitors and sign-out clears the session", async ({
  page,
}) => {
  const backend = await mockBackend(page);
  await page.goto("/app/profile");
  await expect(page).toHaveURL(/\/login$/);

  await page.getByLabel("Email").fill(DEMO_EMAIL);
  await page.getByLabel("Password").fill("password");
  await page.getByRole("button", { name: "Sign in" }).click();
  await expect(page).toHaveURL(/\/app$/);
  await page.getByRole("button", { name: "Sign out" }).click();
  await expect(page).toHaveURL(/\/login$/);
  await page.goto("/app");
  await expect(page).toHaveURL(/\/login$/);
  expect(backend.calls.map((call) => call.path)).toContain("/auth/logout");
});

test("mobile landing navigation opens and follows section links", async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await mockBackend(page);
  await page.goto("/");
  await page.getByRole("button", { name: "Toggle menu" }).click();
  await page.getByRole("link", { name: "Agents" }).click();
  await expect(page).toHaveURL(/#agents$/);
  await expect(page.getByRole("heading", { name: /one learns you\. one challenges you\./i })).toBeVisible();
});
