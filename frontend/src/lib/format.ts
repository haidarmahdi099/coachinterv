import type { MessageDto, SessionDto } from "./api/types";

export function formatDate(iso?: string | null): string {
  if (!iso) return "—";
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return "—";
  return d.toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" });
}

export function formatClock(totalSeconds: number): string {
  const s = Math.max(0, Math.floor(totalSeconds));
  return `${String(Math.floor(s / 60)).padStart(2, "0")}:${String(s % 60).padStart(2, "0")}`;
}

/** Enum values may arrive as strings ("Completed") or numbers; show something sensible either way. */
export function statusLabel(status: SessionDto["status"]): string {
  if (status === undefined || status === null || status === "") return "Unknown";
  if (typeof status === "number") return `Status ${status}`;
  return status.replace(/([a-z])([A-Z])/g, "$1 $2").replace(/[_-]/g, " ");
}

export type StatusTone = "active" | "done" | "stopped" | "neutral";

export function statusTone(status: SessionDto["status"]): StatusTone {
  const s = String(status ?? "").toLowerCase();
  if (/complet|finish|done/.test(s)) return "done";
  if (/cancel|expir|fail|abandon/.test(s)) return "stopped";
  if (/progress|active|started|live|created|pending/.test(s)) return "active";
  return "neutral";
}

export const isTerminal = (status: SessionDto["status"]) => {
  const t = statusTone(status);
  return t === "done" || t === "stopped";
};

export function messageRole(m: MessageDto): "candidate" | "assistant" {
  if (m.role === 1 || String(m.role).toLowerCase() === "candidate") return "candidate";
  return "assistant";
}

export function messageText(m: MessageDto): string {
  return String(m.content ?? m.text ?? "");
}

const ACTIONS: Record<string, string> = {
  "1": "Question",
  "2": "Follow-up",
  "3": "Redirect",
  question: "Question",
  followup: "Follow-up",
  redirect: "Redirect",
};
export function actionLabel(a: MessageDto["action"]): string | null {
  if (a === null || a === undefined || a === "") return null;
  return ACTIONS[String(a).toLowerCase()] ?? String(a);
}

/** Best-effort display name from the JWT payload (no signature check; display only). */
export function readJwtIdentity(token: string | undefined): { name?: string; email?: string } {
  if (!token) return {};
  try {
    const part = token.split(".")[1];
    if (!part) return {};
    const json = decodeURIComponent(
      atob(part.replace(/-/g, "+").replace(/_/g, "/"))
        .split("")
        .map((c) => "%" + c.charCodeAt(0).toString(16).padStart(2, "0"))
        .join(""),
    );
    const c = JSON.parse(json) as Record<string, unknown>;
    const pick = (...keys: string[]) =>
      keys.map((k) => c[k]).find((v): v is string => typeof v === "string");
    const out: { name?: string; email?: string } = {};
    const name = pick(
      "unique_name",
      "name",
      "preferred_username",
      "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name",
    );
    const email = pick(
      "email",
      "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress",
    );
    if (name) out.name = name;
    if (email) out.email = email;
    return out;
  } catch {
    return {};
  }
}
