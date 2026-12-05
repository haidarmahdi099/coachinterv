/**
 * Thin fetch client for the CoachInterv .NET API.
 * - Base URL comes from VITE_API_BASE_URL (default "/api", proxied by Vite in dev).
 * - Candidate JWT is attached automatically; a 401 triggers one refresh-token attempt.
 * - Worker-only endpoints (X-Voice-Worker-Api-Key) are intentionally NOT exposed here.
 */

const RAW_BASE = import.meta.env["VITE_API_BASE_URL"] as string | undefined;
export const API_BASE = (RAW_BASE && RAW_BASE.trim() !== "" ? RAW_BASE : "/api").replace(
  /\/+$/,
  "",
);

export interface TokenPair {
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAtUtc?: string;
  refreshTokenExpiresAtUtc?: string;
}

/* ------------------------------ token store ------------------------------ */

const STORAGE_KEY = "coachinterv.auth";
let cache: TokenPair | null = null;
let loaded = false;
const listeners = new Set<() => void>();

function readStorage(): TokenPair | null {
  if (typeof window === "undefined") return null;
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as Partial<TokenPair>;
    if (parsed.accessToken && parsed.refreshToken) return parsed as TokenPair;
  } catch {
    /* corrupted or unavailable storage: treat as signed out */
  }
  return null;
}

export function getTokens(): TokenPair | null {
  if (!loaded && typeof window !== "undefined") {
    cache = readStorage();
    loaded = true;
  }
  return cache;
}

export function setTokens(tokens: TokenPair | null): void {
  cache = tokens;
  loaded = true;
  if (typeof window !== "undefined") {
    try {
      if (tokens) window.localStorage.setItem(STORAGE_KEY, JSON.stringify(tokens));
      else window.localStorage.removeItem(STORAGE_KEY);
    } catch {
      /* storage blocked: keep the in-memory copy for this tab */
    }
  }
  listeners.forEach((l) => l());
}

export function subscribeTokens(listener: () => void): () => void {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

/* --------------------------------- errors -------------------------------- */

export class ApiError extends Error {
  readonly status: number;
  readonly fieldErrors: Record<string, string[]>;
  constructor(status: number, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.fieldErrors = fieldErrors;
  }
}

export const isApiError = (e: unknown): e is ApiError => e instanceof ApiError;
export const isNotFound = (e: unknown) => isApiError(e) && e.status === 404;

export function errorMessage(
  e: unknown,
  fallback = "Something went wrong. Please try again.",
): string {
  if (isApiError(e)) {
    if (e.status === 0) return e.message;
    if (e.status === 403) return "You don't have access to this resource.";
    return e.message || fallback;
  }
  if (e instanceof Error && e.message) return e.message;
  return fallback;
}

function parseProblem(status: number, body: unknown): ApiError {
  let message = `Request failed (${status})`;
  let fieldErrors: Record<string, string[]> = {};
  if (typeof body === "string" && body.trim()) {
    message = body.trim().slice(0, 300);
  } else if (body && typeof body === "object") {
    const b = body as Record<string, unknown>;
    const first = (v: unknown) => (typeof v === "string" && v.trim() ? v : undefined);
    const errors = b["errors"];
    if (errors && typeof errors === "object" && !Array.isArray(errors)) {
      fieldErrors = Object.fromEntries(
        Object.entries(errors as Record<string, unknown>).map(([k, v]) => [
          k,
          Array.isArray(v) ? v.map(String) : [String(v)],
        ]),
      );
    } else if (Array.isArray(errors) && errors.length) {
      message = errors.map(String).join(" ");
    }
    const firstField = Object.values(fieldErrors)[0]?.[0];
    message =
      first(b["detail"]) ??
      first(b["message"]) ??
      first(b["error"]) ??
      firstField ??
      first(b["title"]) ??
      message;
  }
  return new ApiError(status, message, fieldErrors);
}

/* -------------------------------- requests ------------------------------- */

export interface RequestOptions {
  method?: "GET" | "POST" | "PUT" | "DELETE";
  body?: unknown;
  /** Set false for public endpoints (login, register, ...). */
  auth?: boolean;
  signal?: AbortSignal | undefined;
}

async function rawFetch(
  path: string,
  opts: RequestOptions,
  accessToken: string | null,
): Promise<Response> {
  const headers: Record<string, string> = { Accept: "application/json" };
  if (opts.body !== undefined) headers["Content-Type"] = "application/json";
  if (accessToken) headers["Authorization"] = `Bearer ${accessToken}`;
  const init: RequestInit = { method: opts.method ?? "GET", headers };
  if (opts.body !== undefined) init.body = JSON.stringify(opts.body);
  if (opts.signal) init.signal = opts.signal;
  try {
    return await fetch(`${API_BASE}${path}`, init);
  } catch (e) {
    if (e instanceof DOMException && e.name === "AbortError") throw e;
    throw new ApiError(0, "Can't reach the server. Check your connection and try again.");
  }
}

async function readBody(res: Response): Promise<unknown> {
  if (res.status === 204) return undefined;
  const text = await res.text();
  if (!text) return undefined;
  try {
    return JSON.parse(text);
  } catch {
    return text;
  }
}

/** Accepts either a flat token pair or one nested under `tokens`. */
export function extractTokens(payload: unknown): TokenPair | null {
  if (!payload || typeof payload !== "object") return null;
  const p = payload as Record<string, unknown>;
  const src = (p["accessToken"] ? p : (p["tokens"] as Record<string, unknown> | undefined)) ?? null;
  if (!src || typeof src["accessToken"] !== "string" || typeof src["refreshToken"] !== "string")
    return null;
  const out: TokenPair = { accessToken: src["accessToken"], refreshToken: src["refreshToken"] };
  if (typeof src["accessTokenExpiresAtUtc"] === "string")
    out.accessTokenExpiresAtUtc = src["accessTokenExpiresAtUtc"];
  if (typeof src["refreshTokenExpiresAtUtc"] === "string")
    out.refreshTokenExpiresAtUtc = src["refreshTokenExpiresAtUtc"];
  return out;
}

let refreshing: Promise<TokenPair | null> | null = null;

/** Single-flight refresh so parallel 401s share one refresh-token call. */
function refreshTokens(): Promise<TokenPair | null> {
  if (refreshing) return refreshing;
  const current = getTokens();
  if (!current) return Promise.resolve(null);
  refreshing = (async () => {
    try {
      const res = await rawFetch(
        "/auth/refresh-token",
        { method: "POST", body: { refreshToken: current.refreshToken } },
        null,
      );
      if (!res.ok) return null;
      const next = extractTokens(await readBody(res));
      if (next) setTokens(next);
      return next;
    } catch {
      return null;
    } finally {
      refreshing = null;
    }
  })();
  return refreshing;
}

export async function request<T>(path: string, opts: RequestOptions = {}): Promise<T> {
  const useAuth = opts.auth !== false;
  let res = await rawFetch(path, opts, useAuth ? (getTokens()?.accessToken ?? null) : null);

  if (res.status === 401 && useAuth && getTokens()) {
    const next = await refreshTokens();
    if (next) {
      res = await rawFetch(path, opts, next.accessToken);
    } else {
      setTokens(null); // refresh failed: session is over, AuthProvider redirects to sign-in
    }
  }

  const body = await readBody(res);
  if (!res.ok) throw parseProblem(res.status, body);
  return body as T;
}

export const api = {
  get: <T>(path: string, signal?: AbortSignal) => request<T>(path, { signal }),
  post: <T>(path: string, body?: unknown, opts: Pick<RequestOptions, "auth"> = {}) =>
    request<T>(path, { method: "POST", body: body ?? undefined, ...opts }),
  put: <T>(path: string, body?: unknown) => request<T>(path, { method: "PUT", body }),
};
