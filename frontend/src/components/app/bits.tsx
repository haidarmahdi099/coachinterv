import { Link } from "@tanstack/react-router";
import { AlertTriangle, Inbox, Loader2, Mic } from "lucide-react";
import type { ReactNode } from "react";

import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";
import { errorMessage, isApiError } from "@/lib/api/client";
import { statusLabel, statusTone, type StatusTone } from "@/lib/format";
import type { SessionDto } from "@/lib/api/types";

export function PageHeader({
  title,
  sub,
  actions,
}: {
  title: string;
  sub?: string;
  actions?: ReactNode;
}) {
  return (
    <div className="mb-8 flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <h1 className="text-3xl font-bold tracking-tight">{title}</h1>
        {sub && <p className="mt-2 max-w-2xl text-muted-foreground">{sub}</p>}
      </div>
      {actions && <div className="flex flex-wrap gap-3">{actions}</div>}
    </div>
  );
}

const TONES: Record<StatusTone, string> = {
  active: "bg-primary/15 text-primary",
  done: "bg-chart-2/15 text-chart-2",
  stopped: "bg-destructive/15 text-destructive",
  neutral: "bg-secondary text-muted-foreground",
};

export function StatusPill({ status }: { status: SessionDto["status"] }) {
  return (
    <span
      className={cn(
        "inline-flex items-center rounded-full px-2.5 py-1 text-xs font-medium capitalize",
        TONES[statusTone(status)],
      )}
    >
      {statusLabel(status)}
    </span>
  );
}

export function EmptyState({
  title,
  body,
  action,
}: {
  title: string;
  body: string;
  action?: ReactNode;
}) {
  return (
    <div className="rounded-3xl border border-dashed border-border bg-card/40 px-6 py-14 text-center">
      <Inbox className="mx-auto h-10 w-10 text-muted-foreground" />
      <h3 className="mt-4 text-lg font-semibold">{title}</h3>
      <p className="mx-auto mt-2 max-w-md text-sm text-muted-foreground">{body}</p>
      {action && <div className="mt-6 flex justify-center">{action}</div>}
    </div>
  );
}

export function ErrorState({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const denied = isApiError(error) && error.status === 403;
  return (
    <div
      role="alert"
      className="rounded-3xl border border-destructive/30 bg-destructive/10 px-6 py-10 text-center"
    >
      <AlertTriangle className="mx-auto h-9 w-9 text-destructive" />
      <h3 className="mt-3 text-lg font-semibold">
        {denied ? "Access denied" : "Couldn't load this"}
      </h3>
      <p className="mx-auto mt-2 max-w-md text-sm text-muted-foreground">{errorMessage(error)}</p>
      <div className="mt-5 flex justify-center gap-3">
        {!denied && onRetry && (
          <Button variant="outline" onClick={onRetry}>
            Try again
          </Button>
        )}
        <Button asChild variant="ghost">
          <Link to="/app">Back to dashboard</Link>
        </Button>
      </div>
    </div>
  );
}

export function ListSkeleton({ rows = 3 }: { rows?: number }) {
  return (
    <div className="space-y-3" aria-busy="true" aria-label="Loading">
      {Array.from({ length: rows }).map((_, i) => (
        <Skeleton key={i} className="h-20 w-full rounded-2xl" />
      ))}
    </div>
  );
}

export function Spinner({ className }: { className?: string }) {
  return <Loader2 className={cn("h-4 w-4 animate-spin", className)} aria-hidden />;
}

export function BrandMark({ className }: { className?: string }) {
  return (
    <Link
      to="/"
      className={cn("flex items-center gap-2 font-display text-lg font-bold", className)}
    >
      <span className="grid h-9 w-9 place-items-center rounded-xl bg-gradient-brand text-primary-foreground">
        <Mic className="h-5 w-5" />
      </span>
      CoachInterv
    </Link>
  );
}

export function Pager({
  page,
  hasNext,
  onChange,
  loading,
}: {
  page: number;
  hasNext: boolean;
  onChange: (p: number) => void;
  loading?: boolean;
}) {
  if (page === 1 && !hasNext) return null;
  return (
    <div className="mt-6 flex items-center justify-between text-sm text-muted-foreground">
      <Button
        variant="outline"
        size="sm"
        disabled={page <= 1 || loading}
        onClick={() => onChange(page - 1)}
      >
        Previous
      </Button>
      <span>Page {page}</span>
      <Button
        variant="outline"
        size="sm"
        disabled={!hasNext || loading}
        onClick={() => onChange(page + 1)}
      >
        Next
      </Button>
    </div>
  );
}
