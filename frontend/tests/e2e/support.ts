import type { Page, Route } from "@playwright/test";

export const DEMO_EMAIL = "candidate@example.com";
export const DISCOVERY_ID = "discovery-demo";
export const PLAN_ID = "plan-demo";
export const INTERVIEW_ID = "interview-demo";

const jwtPayload = Buffer.from(
  JSON.stringify({ name: "Demo Candidate", email: DEMO_EMAIL }),
).toString("base64url");
export const ACCESS_TOKEN = `e2e.${jwtPayload}.signature`;

export interface ApiCall {
  method: string;
  path: string;
  body?: unknown;
}

export interface DemoBackend {
  calls: ApiCall[];
  profile: Record<string, unknown> | null;
  discovery: Record<string, unknown> | null;
  plan: Record<string, unknown> | null;
  interview: Record<string, unknown> | null;
  evaluation: Record<string, unknown> | null;
}

const initialProfile = () => ({
  professionalTitle: "Software Engineer",
  currentRole: "Frontend Developer",
  professionalSummary: "Builds accessible web applications.",
  yearsOfExperience: 4,
  targetRole: "Senior Frontend Engineer",
  careerGoals: "Lead product engineering teams.",
  isConfirmed: true,
  skills: [{ name: "React" }, { name: "TypeScript" }],
  projects: [
    {
      name: "Portfolio",
      description: "A personal project.",
      technologies: ["React", "TypeScript"],
    },
  ],
});

const initialPlan = () => ({
  id: PLAN_ID,
  title: "Senior Frontend Engineer",
  targetRole: "Senior Frontend Engineer",
  durationMinutes: 20,
  createdAtUtc: "2026-12-01T12:00:00Z",
  topics: [
    {
      id: "topic-react",
      name: "React performance",
      description: "Rendering, memoization, and profiling.",
      objective: "Explain trade-offs in a real application.",
      sequence: 1,
      expectedProficiencyLevel: "Advanced",
    },
  ],
});

const initialSession = (id: string, interviewPlanId?: string) => ({
  id,
  interviewPlanId,
  status: "InProgress",
  createdAtUtc: "2026-12-01T12:00:00Z",
});

async function reply(route: Route, status: number, value?: unknown) {
  await route.fulfill({
    status,
    contentType: "application/json",
    body: value === undefined ? "" : JSON.stringify(value),
  });
}

function requestBody(route: Route): unknown {
  try {
    return route.request().postDataJSON();
  } catch {
    return undefined;
  }
}

export async function authenticate(page: Page) {
  await page.addInitScript(
    ({ accessToken }) => {
      localStorage.setItem(
        "coachinterv.auth",
        JSON.stringify({ accessToken, refreshToken: "e2e-refresh-token" }),
      );
    },
    { accessToken: ACCESS_TOKEN },
  );
}

export async function mockBackend(
  page: Page,
  options: { withProfile?: boolean; withPlan?: boolean } = {},
): Promise<DemoBackend> {
  const state: DemoBackend = {
    calls: [],
    profile: options.withProfile ? initialProfile() : null,
    discovery: null,
    plan: options.withPlan ? initialPlan() : null,
    interview: null,
    evaluation: null,
  };

  await page.route("**/api/**", async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname.replace(/^\/api/, "");
    const method = request.method();
    const body = requestBody(route);
    state.calls.push({ method, path, body });

    if (method === "POST" && path === "/auth/register")
      return reply(route, 201, { message: "Account created. Check your email." });
    if (method === "POST" && path === "/auth/verify-email")
      return reply(route, 200, { message: "Email verified." });
    if (method === "POST" && path === "/auth/resend-verification-code")
      return reply(route, 200, { message: "A new code is on its way." });
    if (method === "POST" && path === "/auth/forgot-password")
      return reply(route, 200, { message: "Reset code sent." });
    if (method === "POST" && path === "/auth/reset-password")
      return reply(route, 200, { message: "Password updated." });
    if (method === "POST" && path === "/auth/login")
      return reply(route, 200, {
        accessToken: ACCESS_TOKEN,
        refreshToken: "e2e-refresh-token",
      });
    if (method === "POST" && path === "/auth/logout") return reply(route, 200, {});

    if (method === "GET" && path === "/candidate-profile")
      return state.profile
        ? reply(route, 200, state.profile)
        : reply(route, 404, { title: "Profile not found" });
    if (method === "PUT" && path === "/candidate-profile") {
      const input = (body ?? {}) as Record<string, unknown>;
      state.profile = {
        ...input,
        isConfirmed: false,
        skills: Array.isArray(input.skills) ? input.skills.map((name) => ({ name })) : [],
      };
      return reply(route, 200, state.profile);
    }
    if (method === "POST" && path === "/candidate-profile/confirm") {
      state.profile = { ...(state.profile ?? {}), isConfirmed: true };
      return reply(route, 200, state.profile);
    }

    if (method === "GET" && path === "/discovery/sessions")
      return reply(route, 200, state.discovery ? [state.discovery] : []);
    if (method === "POST" && path === "/discovery/sessions") {
      state.discovery = initialSession(DISCOVERY_ID);
      return reply(route, 201, state.discovery);
    }
    if (path === `/discovery/sessions/${DISCOVERY_ID}` && method === "GET")
      return state.discovery
        ? reply(route, 200, state.discovery)
        : reply(route, 404, { title: "Session not found" });
    if (path === `/discovery/sessions/${DISCOVERY_ID}/messages` && method === "GET")
      return reply(route, 200, [
        {
          id: "discovery-message-1",
          role: "Assistant",
          content: "Tell me about a project you are proud of.",
          createdAtUtc: "2026-12-01T12:01:00Z",
        },
      ]);
    if (path === `/discovery/sessions/${DISCOVERY_ID}/voice/start` && method === "POST")
      return reply(route, 200, { message: "Voice session started." });
    if (path === `/discovery/sessions/${DISCOVERY_ID}/voice/token` && method === "POST")
      return reply(route, 503, { detail: "The voice worker is waking up. Try again shortly." });
    if (path === `/discovery/sessions/${DISCOVERY_ID}/complete` && method === "POST") {
      state.discovery = { ...initialSession(DISCOVERY_ID), status: "Completed" };
      return reply(route, 200, state.discovery);
    }
    if (path === `/discovery/sessions/${DISCOVERY_ID}/cancel` && method === "POST") {
      state.discovery = { ...initialSession(DISCOVERY_ID), status: "Cancelled" };
      return reply(route, 200, state.discovery);
    }

    if (method === "GET" && path === "/interview-plans")
      return reply(route, 200, state.plan ? [state.plan] : []);
    if (method === "POST" && path === "/interview-plans/generate") {
      state.plan = initialPlan();
      return reply(route, 201, state.plan);
    }
    if (method === "GET" && path === `/interview-plans/${PLAN_ID}`)
      return state.plan
        ? reply(route, 200, state.plan)
        : reply(route, 404, { title: "Plan not found" });

    if (method === "GET" && path === "/interview-sessions")
      return reply(route, 200, state.interview ? [state.interview] : []);
    if (method === "POST" && path === "/interview-sessions") {
      state.interview = initialSession(INTERVIEW_ID, PLAN_ID);
      return reply(route, 201, state.interview);
    }
    if (path === `/interview-sessions/${INTERVIEW_ID}` && method === "GET")
      return state.interview
        ? reply(route, 200, state.interview)
        : reply(route, 404, { title: "Session not found" });
    if (path === `/interview-sessions/${INTERVIEW_ID}/messages` && method === "GET")
      return reply(route, 200, [
        {
          id: "interview-message-1",
          role: "Assistant",
          content: "How would you improve rendering performance in a React application?",
          topicId: "topic-react",
          action: "Question",
          createdAtUtc: "2026-12-01T12:02:00Z",
        },
      ]);
    if (path === `/interview-sessions/${INTERVIEW_ID}/voice/start` && method === "POST")
      return reply(route, 200, { message: "Voice session started." });
    if (path === `/interview-sessions/${INTERVIEW_ID}/voice/token` && method === "POST")
      return reply(route, 503, { detail: "The voice worker is waking up. Try again shortly." });
    if (path === `/interview-sessions/${INTERVIEW_ID}/complete` && method === "POST") {
      state.interview = { ...initialSession(INTERVIEW_ID, PLAN_ID), status: "Completed" };
      return reply(route, 200, state.interview);
    }
    if (path === `/interview-sessions/${INTERVIEW_ID}/cancel` && method === "POST") {
      state.interview = { ...initialSession(INTERVIEW_ID, PLAN_ID), status: "Cancelled" };
      return reply(route, 200, state.interview);
    }

    if (path === `/interview-evaluations/${INTERVIEW_ID}` && method === "GET")
      return state.evaluation
        ? reply(route, 200, state.evaluation)
        : reply(route, 404, { title: "Evaluation not found" });
    if (path === `/interview-evaluations/${INTERVIEW_ID}/generate` && method === "POST") {
      state.evaluation = {
        overallScore: 86,
        strengths: ["Clear reasoning", "Strong React fundamentals"],
        areasToImprove: ["Discuss trade-offs in more depth"],
      };
      return reply(route, 200, state.evaluation);
    }

    return reply(route, 404, { title: `Unhandled E2E API request: ${method} ${path}` });
  });

  return state;
}
