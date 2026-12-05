import { Link, createFileRoute, useNavigate } from "@tanstack/react-router";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { ChevronRight, Sparkles } from "lucide-react";
import { useState } from "react";
import { toast } from "sonner";

import {
  EmptyState,
  ErrorState,
  ListSkeleton,
  PageHeader,
  Pager,
  Spinner,
} from "@/components/app/bits";
import { Button } from "@/components/ui/button";
import { errorMessage } from "@/lib/api/client";
import { planApi } from "@/lib/api/services";
import { formatDate } from "@/lib/format";
import { hasNextPage, usePlanList, useProfile } from "@/lib/queries";

export const Route = createFileRoute("/app/plans/")({
  head: () => ({ meta: [{ title: "Interview plans — CoachInterv" }] }),
  component: PlansIndex,
});

const SIZE = 10;

function PlansIndex() {
  const navigate = useNavigate();
  const qc = useQueryClient();
  const [page, setPage] = useState(1);
  const plans = usePlanList(page, SIZE);
  const profile = useProfile();

  const generate = useMutation({
    mutationFn: () => planApi.generate(),
    onSuccess: async (plan) => {
      toast.success("Interview plan generated.");
      await qc.invalidateQueries({ queryKey: ["plans"] });
      if (plan?.id) await navigate({ to: "/app/plans/$id", params: { id: plan.id } });
    },
    onError: (e) => toast.error(errorMessage(e, "Couldn't generate a plan.")),
  });

  const ready = !!profile.data?.isConfirmed && !!profile.data.targetRole;
  const blocker = profile.isLoading
    ? null
    : !profile.data
      ? "Complete Discovery (or fill in your profile) first."
      : !profile.data.isConfirmed
        ? "Confirm your profile first."
        : !profile.data.targetRole
          ? "Add a target role to your profile first."
          : null;

  const gen = (
    <Button
      className="rounded-full"
      disabled={!ready || generate.isPending}
      onClick={() => generate.mutate()}
    >
      {generate.isPending ? <Spinner /> : <Sparkles />}{" "}
      {generate.isPending ? "Generating…" : "Generate new plan"}
    </Button>
  );

  return (
    <>
      <PageHeader
        title="Interview plans"
        sub="A plan is the ordered list of topics your technical interviewer will cover. It's generated from your confirmed profile."
        actions={gen}
      />
      {blocker && (
        <p className="mb-6 rounded-2xl border border-border bg-card p-4 text-sm text-muted-foreground">
          {blocker}{" "}
          <Link
            to={profile.data ? "/app/profile" : "/app/discovery"}
            className="text-primary hover:underline"
          >
            {profile.data ? "Open profile" : "Start Discovery"}
          </Link>
        </p>
      )}
      {plans.isLoading ? (
        <ListSkeleton />
      ) : plans.isError ? (
        <ErrorState error={plans.error} onRetry={() => void plans.refetch()} />
      ) : !plans.data?.items.length ? (
        <EmptyState
          title="No plans yet"
          body="Generate your first plan once your profile is confirmed."
          action={gen}
        />
      ) : (
        <>
          <ul className="space-y-3">
            {plans.data.items.map((p, i) => (
              <li key={p.id}>
                <Link
                  to="/app/plans/$id"
                  params={{ id: p.id }}
                  className="group flex items-center justify-between rounded-2xl border border-border bg-card p-5 transition hover:border-primary/50"
                >
                  <div>
                    <p className="font-medium">
                      {p.title ?? p.targetRole ?? `Interview plan #${(page - 1) * SIZE + i + 1}`}
                    </p>
                    <p className="mt-1 text-sm text-muted-foreground">
                      {formatDate(p.createdAtUtc)}
                      {p.topics ? ` · ${p.topics.length} topics` : ""}
                    </p>
                  </div>
                  <ChevronRight className="h-4 w-4 text-muted-foreground transition group-hover:translate-x-1" />
                </Link>
              </li>
            ))}
          </ul>
          <Pager
            page={page}
            hasNext={hasNextPage(plans.data.items, plans.data.total, page, SIZE)}
            onChange={setPage}
            loading={plans.isFetching}
          />
        </>
      )}
    </>
  );
}
