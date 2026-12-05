import { api, extractTokens, getTokens, setTokens, type TokenPair } from "./client";
import type {
  CandidateProfile,
  InterviewPlan,
  MessageDto,
  ProfileInput,
  SessionDto,
  VoiceKind,
  VoiceToken,
} from "./types";

/* ------------------------------ list helpers ----------------------------- */

const LIST_KEYS = ["items", "data", "results", "messages", "sessions", "plans", "topics"];

/** The API may return a bare array or a paged envelope; normalise to an array. */
export function unwrapList<T>(r: unknown): T[] {
  if (Array.isArray(r)) return r as T[];
  if (r && typeof r === "object") {
    for (const k of LIST_KEYS) {
      const v = (r as Record<string, unknown>)[k];
      if (Array.isArray(v)) return v as T[];
    }
  }
  return [];
}

export function totalCount(r: unknown): number | undefined {
  if (r && typeof r === "object") {
    const o = r as Record<string, unknown>;
    for (const k of ["totalCount", "total", "totalItems"])
      if (typeof o[k] === "number") return o[k] as number;
  }
  return undefined;
}

const page = (p: number, size: number) => `?page=${p}&pageSize=${size}`;

/* ---------------------------------- auth --------------------------------- */

interface MessageResponse {
  message?: string;
}

export const authApi = {
  register: (body: { username: string; email: string; password: string }) =>
    api.post<MessageResponse>("/auth/register", body, { auth: false }),
  verifyEmail: (body: { email: string; code: string }) =>
    api.post<MessageResponse>("/auth/verify-email", body, { auth: false }),
  // Request fields match the corresponding backend request DTOs.
  resendVerification: (body: { email: string }) =>
    api.post<MessageResponse>("/auth/resend-verification-code", body, { auth: false }),
  forgotPassword: (body: { email: string }) =>
    api.post<MessageResponse>("/auth/forgot-password", body, { auth: false }),
  resetPassword: (body: { email: string; code: string; newPassword: string }) =>
    api.post<MessageResponse>("/auth/reset-password", body, { auth: false }),
  async login(body: { email: string; password: string }): Promise<TokenPair> {
    const res = await api.post<unknown>("/auth/login", body, { auth: false });
    const tokens = extractTokens(res);
    if (!tokens) throw new Error("Unexpected login response from the server.");
    setTokens(tokens);
    return tokens;
  },
  async logout(): Promise<void> {
    const t = getTokens();
    try {
      if (t) await api.post("/auth/logout", { refreshToken: t.refreshToken });
    } catch {
      /* sign out locally even if the server call fails */
    } finally {
      setTokens(null);
    }
  },
};

/* --------------------------------- profile ------------------------------- */

export const profileApi = {
  get: () => api.get<CandidateProfile>("/candidate-profile"),
  save: (body: ProfileInput) => api.put<CandidateProfile | undefined>("/candidate-profile", body),
  confirm: () => api.post<CandidateProfile | undefined>("/candidate-profile/confirm"),
};

/* -------------------------- voice-capable sessions ------------------------ */

const base = (kind: VoiceKind) =>
  kind === "discovery" ? "/discovery/sessions" : "/interview-sessions";

export const sessionApi = {
  list: (kind: VoiceKind, p = 1, size = 10) => api.get<unknown>(`${base(kind)}${page(p, size)}`),
  get: (kind: VoiceKind, id: string) => api.get<SessionDto>(`${base(kind)}/${id}`),
  messages: async (kind: VoiceKind, id: string) =>
    unwrapList<MessageDto>(await api.get<unknown>(`${base(kind)}/${id}/messages`)),
  startVoice: (kind: VoiceKind, id: string) => api.post<unknown>(`${base(kind)}/${id}/voice/start`),
  voiceToken: (kind: VoiceKind, id: string) =>
    api.post<VoiceToken>(`${base(kind)}/${id}/voice/token`),
  complete: (kind: VoiceKind, id: string) => api.post<unknown>(`${base(kind)}/${id}/complete`),
  cancel: (kind: VoiceKind, id: string) => api.post<unknown>(`${base(kind)}/${id}/cancel`),
  createDiscovery: () => api.post<SessionDto>("/discovery/sessions"),
  createInterview: (interviewPlanId: string) =>
    api.post<SessionDto>("/interview-sessions", { interviewPlanId }),
};

/* ----------------------------- plans/evaluations -------------------------- */

export const planApi = {
  generate: () => api.post<InterviewPlan>("/interview-plans/generate"),
  list: (p = 1, size = 10) => api.get<unknown>(`/interview-plans${page(p, size)}`),
  get: (id: string) => api.get<InterviewPlan>(`/interview-plans/${id}`),
};

export const evaluationApi = {
  generate: (sessionId: string) =>
    api.post<unknown>(`/interview-evaluations/${sessionId}/generate`),
  get: (sessionId: string) =>
    api.get<Record<string, unknown>>(`/interview-evaluations/${sessionId}`),
};
