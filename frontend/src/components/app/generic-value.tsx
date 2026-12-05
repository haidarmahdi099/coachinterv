import { Progress } from "@/components/ui/progress";

/**
 * Renders an arbitrary JSON value readably. Used for the interview evaluation, whose exact
 * schema isn't in the handoff, so nothing is silently dropped when the backend adds fields.
 */

const HIDDEN = new Set(["id", "interviewSessionId", "sessionId", "candidateId", "userId"]);
const humanize = (k: string) =>
  k
    .replace(/([a-z])([A-Z])/g, "$1 $2")
    .replace(/[_-]/g, " ")
    .replace(/^./, (c) => c.toUpperCase());
const isScoreKey = (k: string) => /score|rating|level/i.test(k);

function ScoreBar({ label, value }: { label: string; value: number }) {
  const pct = value <= 1 ? value * 100 : value <= 10 ? value * 10 : Math.min(100, value);
  return (
    <div>
      <div className="mb-2 flex justify-between text-sm">
        <span>{label}</span>
        <span className="text-muted-foreground">{value}</span>
      </div>
      <Progress value={pct} />
    </div>
  );
}

export function GenericValue({ value, label }: { value: unknown; label?: string }) {
  if (value === null || value === undefined || value === "")
    return <span className="text-muted-foreground">—</span>;
  if (typeof value === "number" && label && isScoreKey(label))
    return <ScoreBar label={humanize(label)} value={value} />;
  if (typeof value === "string" || typeof value === "number" || typeof value === "boolean")
    return <span className="whitespace-pre-wrap">{String(value)}</span>;
  if (Array.isArray(value)) {
    if (value.every((v) => v === null || typeof v !== "object")) {
      return (
        <ul className="list-disc space-y-1 pl-5">
          {value.map((v, i) => (
            <li key={i}>{String(v)}</li>
          ))}
        </ul>
      );
    }
    return (
      <div className="space-y-3">
        {value.map((v, i) => (
          <div key={i} className="rounded-2xl bg-secondary/60 p-4">
            <GenericValue value={v} />
          </div>
        ))}
      </div>
    );
  }
  const entries = Object.entries(value as Record<string, unknown>).filter(
    ([k, v]) => !HIDDEN.has(k) && v !== null && v !== undefined,
  );
  const scores = entries.filter(([k, v]) => typeof v === "number" && isScoreKey(k));
  const rest = entries.filter(([k, v]) => !(typeof v === "number" && isScoreKey(k)));
  return (
    <div className="space-y-5">
      {scores.length > 0 && (
        <div className="space-y-4">
          {scores.map(([k, v]) => (
            <ScoreBar key={k} label={humanize(k)} value={v as number} />
          ))}
        </div>
      )}
      {rest.map(([k, v]) => (
        <div key={k}>
          <h4 className="mb-2 text-sm font-semibold text-muted-foreground">{humanize(k)}</h4>
          <GenericValue value={v} label={k} />
        </div>
      ))}
    </div>
  );
}
