import { Link } from "@tanstack/react-router";
import { ChevronRight } from "lucide-react";
import { useState, type ReactNode } from "react";

import { EmptyState, ErrorState, ListSkeleton, Pager, StatusPill } from "@/components/app/bits";
import { formatDate } from "@/lib/format";
import { hasNextPage, useSessionList } from "@/lib/queries";
import type { VoiceKind } from "@/lib/api/types";

const SIZE = 10;

export function SessionList({ kind, empty }: { kind: VoiceKind; empty: ReactNode }) {
  const [page, setPage] = useState(1);
  const q = useSessionList(kind, page, SIZE);

  if (q.isLoading) return <ListSkeleton />;
  if (q.isError) return <ErrorState error={q.error} onRetry={() => void q.refetch()} />;
  const items = q.data?.items ?? [];
  if (!items.length && page === 1) return <>{empty}</>;

  return (
    <>
      <ul className="space-y-3">
        {items.map((s, i) => (
          <li key={s.id}>
            {kind === "discovery" ? (
              <Link
                to="/app/discovery/$id"
                params={{ id: s.id }}
                className="group flex items-center justify-between rounded-2xl border border-border bg-card p-5 transition hover:border-primary/50"
              >
                <div>
                  <p className="font-medium">Discovery session #{(page - 1) * SIZE + i + 1}</p>
                  <p className="mt-1 text-sm text-muted-foreground">{formatDate(s.createdAtUtc)}</p>
                </div>
                <div className="flex items-center gap-3">
                  <StatusPill status={s.status} />
                  <ChevronRight className="h-4 w-4 text-muted-foreground transition group-hover:translate-x-1" />
                </div>
              </Link>
            ) : (
              <Link
                to="/app/interviews/$id"
                params={{ id: s.id }}
                className="group flex items-center justify-between rounded-2xl border border-border bg-card p-5 transition hover:border-primary/50"
              >
                <div>
                  <p className="font-medium">Interview session #{(page - 1) * SIZE + i + 1}</p>
                  <p className="mt-1 text-sm text-muted-foreground">{formatDate(s.createdAtUtc)}</p>
                </div>
                <div className="flex items-center gap-3">
                  <StatusPill status={s.status} />
                  <ChevronRight className="h-4 w-4 text-muted-foreground transition group-hover:translate-x-1" />
                </div>
              </Link>
            )}
          </li>
        ))}
      </ul>
      <Pager
        page={page}
        hasNext={hasNextPage(items, q.data?.total, page, SIZE)}
        onChange={setPage}
        loading={q.isFetching}
      />
    </>
  );
}
