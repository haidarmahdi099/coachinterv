import { Link, createFileRoute } from "@tanstack/react-router";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Sparkles } from "lucide-react";
import { toast } from "sonner";

import { EmptyState, ErrorState, ListSkeleton, PageHeader, Spinner } from "@/components/app/bits";
import { GenericValue } from "@/components/app/generic-value";
import { Button } from "@/components/ui/button";
import { errorMessage } from "@/lib/api/client";
import { evaluationApi } from "@/lib/api/services";
import { useEvaluation } from "@/lib/queries";

export const Route = createFileRoute("/app/evaluations/$sessionId")({
  head: () => ({ meta: [{ title: "Evaluation — CoachInterv" }] }),
  component: EvaluationPage,
});

function EvaluationPage() {
  const { sessionId } = Route.useParams();
  const qc = useQueryClient();
  const q = useEvaluation(sessionId);

  const generate = useMutation({
    mutationFn: () => evaluationApi.generate(sessionId),
    onSuccess: async () => {
      toast.success("Evaluation ready.");
      await qc.invalidateQueries({ queryKey: ["evaluation", sessionId] });
    },
    onError: (e) =>
      toast.error(
        errorMessage(e, "Couldn't generate the evaluation. Make sure the interview is completed."),
      ),
  });

  return (
    <>
      <Button asChild variant="ghost" size="sm" className="mb-4 -ml-3">
        <Link to="/app/interviews/$id" params={{ id: sessionId }}>
          <ArrowLeft /> Back to interview
        </Link>
      </Button>
      <PageHeader title="Interview evaluation" sub="Scores, strengths and what to work on next." />
      {q.isLoading ? (
        <ListSkeleton rows={4} />
      ) : q.isError ? (
        <ErrorState error={q.error} onRetry={() => void q.refetch()} />
      ) : !q.data ? (
        <EmptyState
          title="No evaluation yet"
          body="Generate one after the interview is completed. It can take a little while."
          action={
            <Button
              className="rounded-full"
              disabled={generate.isPending}
              onClick={() => generate.mutate()}
            >
              {generate.isPending ? <Spinner /> : <Sparkles />}{" "}
              {generate.isPending ? "Generating…" : "Generate evaluation"}
            </Button>
          }
        />
      ) : (
        <div className="glass rounded-3xl p-6 md:p-8">
          <GenericValue value={q.data} />
        </div>
      )}
    </>
  );
}
