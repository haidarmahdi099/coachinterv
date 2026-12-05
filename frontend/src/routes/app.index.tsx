import { Link, createFileRoute } from "@tanstack/react-router";
import { ArrowRight, Check, Circle } from "lucide-react";

import { EmptyState, ListSkeleton, PageHeader, StatusPill } from "@/components/app/bits";
import { Button } from "@/components/ui/button";
import { useAuth } from "@/lib/auth";
import { formatDate, statusTone } from "@/lib/format";
import { usePlanList, useProfile, useSessionList } from "@/lib/queries";

export const Route = createFileRoute("/app/")({ component: Dashboard });

function Dashboard() {
  const { identity } = useAuth();
  const profile = useProfile();
  const discovery = useSessionList("discovery", 1, 5);
  const plans = usePlanList(1, 5);
  const interviews = useSessionList("interview", 1, 5);

  const hasProfile = !!profile.data;
  const confirmed = !!profile.data?.isConfirmed;
  const planCount = plans.data?.items.length ?? 0;
  const interviewItems = interviews.data?.items ?? [];
  const finished = interviewItems.filter((s) => statusTone(s.status) === "done");

  const steps = [
    { label: "Tell us about yourself (Discovery)", done: hasProfile, to: "/app/discovery" },
    { label: "Review and confirm your profile", done: confirmed, to: "/app/profile" },
    { label: "Generate an interview plan", done: planCount > 0, to: "/app/plans" },
    { label: "Take a voice interview", done: interviewItems.length > 0, to: "/app/interviews" },
    { label: "Read your evaluation", done: finished.length > 0, to: "/app/interviews" },
  ] as const;
  const next = steps.find((s) => !s.done);
  const loading = profile.isLoading || plans.isLoading || interviews.isLoading;

  return (
    <>
      <PageHeader
        title={`Welcome${identity.name ? `, ${identity.name}` : ""}`}
        sub="Your path from first conversation to interview-ready."
      />

      <section className="glass rounded-3xl p-6 md:p-8">
        <h2 className="text-lg font-semibold">Your journey</h2>
        {loading ? (
          <div className="mt-4">
            <ListSkeleton rows={3} />
          </div>
        ) : (
          <ol className="mt-5 space-y-3">
            {steps.map((s) => (
              <li key={s.label}>
                <Link
                  to={s.to}
                  className="flex items-center gap-3 rounded-xl px-3 py-2 transition hover:bg-secondary"
                >
                  {s.done ? (
                    <Check className="h-5 w-5 text-primary" />
                  ) : (
                    <Circle className="h-5 w-5 text-muted-foreground" />
                  )}
                  <span className={s.done ? "text-muted-foreground line-through" : ""}>
                    {s.label}
                  </span>
                </Link>
              </li>
            ))}
          </ol>
        )}
        {next && !loading && (
          <Button asChild className="mt-6 rounded-full">
            <Link to={next.to}>
              Continue: {next.label} <ArrowRight />
            </Link>
          </Button>
        )}
      </section>

      <div className="mt-8 grid gap-6 lg:grid-cols-2">
        <RecentList
          title="Recent discovery sessions"
          to="/app/discovery"
          base="discovery"
          data={discovery.data?.items}
          loading={discovery.isLoading}
        />
        <RecentList
          title="Recent interviews"
          to="/app/interviews"
          base="interviews"
          data={interviews.data?.items}
          loading={interviews.isLoading}
        />
      </div>
    </>
  );
}

function RecentList({
  title,
  to,
  base,
  data,
  loading,
}: {
  title: string;
  to: "/app/discovery" | "/app/interviews";
  base: "discovery" | "interviews";
  data:
    | { id: string; status?: string | number | undefined; createdAtUtc?: string | undefined }[]
    | undefined;
  loading: boolean;
}) {
  return (
    <section className="rounded-3xl border border-border bg-card p-6">
      <div className="mb-4 flex items-center justify-between">
        <h2 className="font-semibold">{title}</h2>
        <Link to={to} className="text-sm text-primary hover:underline">
          View all
        </Link>
      </div>
      {loading ? (
        <ListSkeleton rows={2} />
      ) : !data?.length ? (
        <EmptyState title="Nothing yet" body="Sessions you start will show up here." />
      ) : (
        <ul className="space-y-2">
          {data.map((s) => (
            <li key={s.id}>
              {base === "discovery" ? (
                <Link
                  to="/app/discovery/$id"
                  params={{ id: s.id }}
                  className="flex items-center justify-between rounded-xl px-3 py-3 transition hover:bg-secondary"
                >
                  <span className="text-sm text-muted-foreground">
                    {formatDate(s.createdAtUtc)}
                  </span>
                  <StatusPill status={s.status} />
                </Link>
              ) : (
                <Link
                  to="/app/interviews/$id"
                  params={{ id: s.id }}
                  className="flex items-center justify-between rounded-xl px-3 py-3 transition hover:bg-secondary"
                >
                  <span className="text-sm text-muted-foreground">
                    {formatDate(s.createdAtUtc)}
                  </span>
                  <StatusPill status={s.status} />
                </Link>
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
