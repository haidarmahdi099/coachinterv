import { Link, createFileRoute, useNavigate } from "@tanstack/react-router";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Mic } from "lucide-react";
import { toast } from "sonner";

import { ErrorState, ListSkeleton, PageHeader, Spinner } from "@/components/app/bits";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { errorMessage } from "@/lib/api/client";
import { sessionApi } from "@/lib/api/services";
import { formatDate } from "@/lib/format";
import { usePlan } from "@/lib/queries";

export const Route = createFileRoute("/app/plans/$id")({
  head: () => ({ meta: [{ title: "Interview plan — CoachInterv" }] }),
  component: PlanDetail,
});

function PlanDetail() {
  const { id } = Route.useParams();
  const navigate = useNavigate();
  const qc = useQueryClient();
  const plan = usePlan(id);

  const start = useMutation({
    mutationFn: () => sessionApi.createInterview(id),
    onSuccess: async (s) => {
      await qc.invalidateQueries({ queryKey: ["sessions", "interview"] });
      await navigate({ to: "/app/interviews/$id", params: { id: s.id } });
    },
    onError: (e) => toast.error(errorMessage(e, "Couldn't create the interview session.")),
  });

  if (plan.isLoading) return <ListSkeleton rows={4} />;
  if (plan.isError) return <ErrorState error={plan.error} onRetry={() => void plan.refetch()} />;
  const p = plan.data;
  if (!p) return null;
  const topics = [...(p.topics ?? [])].sort((a, b) => a.sequence - b.sequence);

  return (
    <>
      <Button asChild variant="ghost" size="sm" className="mb-4 -ml-3">
        <Link to="/app/plans">
          <ArrowLeft /> All plans
        </Link>
      </Button>
      <PageHeader
        title={p.title ?? p.targetRole ?? "Interview plan"}
        sub={`Created ${formatDate(p.createdAtUtc)} · about ${p.durationMinutes ?? 10} minutes by voice`}
        actions={
          <Button
            className="rounded-full"
            disabled={start.isPending}
            onClick={() => start.mutate()}
          >
            {start.isPending ? <Spinner /> : <Mic />} Start interview with this plan
          </Button>
        }
      />
      <ol className="space-y-4">
        {topics.map((t) => (
          <li key={t.id} className="rounded-3xl border border-border bg-card p-6">
            <div className="flex flex-wrap items-center gap-3">
              <span className="grid h-8 w-8 place-items-center rounded-full bg-gradient-brand text-sm font-bold text-primary-foreground">
                {t.sequence}
              </span>
              <h3 className="text-lg font-semibold">{t.name}</h3>
              {t.expectedProficiencyLevel !== undefined && (
                <Badge variant="secondary">Expected: {String(t.expectedProficiencyLevel)}</Badge>
              )}
            </div>
            {t.description && <p className="mt-3 text-muted-foreground">{t.description}</p>}
            {t.objective && (
              <p className="mt-3 text-sm">
                <span className="font-medium">Objective: </span>
                <span className="text-muted-foreground">{t.objective}</span>
              </p>
            )}
          </li>
        ))}
        {!topics.length && <p className="text-muted-foreground">This plan has no topics.</p>}
      </ol>
    </>
  );
}
