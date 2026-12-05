import { Link, createFileRoute } from "@tanstack/react-router";
import { useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, BarChart3 } from "lucide-react";
import { useCallback, useMemo, useState } from "react";

import {
  EmptyState,
  ErrorState,
  ListSkeleton,
  PageHeader,
  StatusPill,
} from "@/components/app/bits";
import { SessionActions } from "@/components/app/session-actions";
import { Transcript } from "@/components/app/transcript";
import { VoiceRoom } from "@/components/app/voice-room";
import { Button } from "@/components/ui/button";
import { formatDate, isTerminal, statusTone } from "@/lib/format";
import { useMessages, usePlan, useSession } from "@/lib/queries";
import type { CallState } from "@/lib/use-voice-call";

export const Route = createFileRoute("/app/interviews/$id")({
  head: () => ({ meta: [{ title: "Interview session — CoachInterv" }] }),
  component: InterviewSession,
});

function InterviewSession() {
  const { id } = Route.useParams();
  const qc = useQueryClient();
  const session = useSession("interview", id);
  const [live, setLive] = useState(false);
  const messages = useMessages("interview", id, live);
  const planId =
    typeof session.data?.interviewPlanId === "string" ? session.data.interviewPlanId : undefined;
  const plan = usePlan(planId);

  const topics = useMemo(
    () => new Map((plan.data?.topics ?? []).map((t) => [t.id, t.name] as const)),
    [plan.data],
  );

  const onClosed = useCallback(() => {
    setLive(false);
    void qc.invalidateQueries({ queryKey: ["session", "interview", id] });
    void qc.invalidateQueries({ queryKey: ["messages", "interview", id] });
  }, [qc, id]);
  const onState = useCallback(
    (st: CallState) => setLive(st === "live" || st === "reconnecting" || st === "connecting"),
    [],
  );

  if (session.isLoading) return <ListSkeleton rows={4} />;
  if (session.isError)
    return <ErrorState error={session.error} onRetry={() => void session.refetch()} />;
  const s = session.data;
  if (!s) return null;
  const locked = isTerminal(s.status);
  const done = statusTone(s.status) === "done";

  return (
    <>
      <Button asChild variant="ghost" size="sm" className="mb-4 -ml-3">
        <Link to="/app/interviews">
          <ArrowLeft /> All interviews
        </Link>
      </Button>
      <PageHeader
        title="Technical interview"
        sub={`Started ${formatDate(s.createdAtUtc)}.${planId ? " Plan topics are tagged in the transcript." : ""}`}
        actions={
          <>
            <StatusPill status={s.status} />
            {planId && (
              <Button asChild variant="outline" size="sm">
                <Link to="/app/plans/$id" params={{ id: planId }}>
                  View plan
                </Link>
              </Button>
            )}
          </>
        }
      />

      <div className="space-y-6">
        <VoiceRoom
          kind="interview"
          sessionId={id}
          agentName="Technical Interviewer"
          locked={locked}
          onClosed={onClosed}
          onStateChange={onState}
        />

        <section className="rounded-3xl border border-border bg-card p-6">
          <div className="mb-4 flex items-center justify-between">
            <h2 className="font-semibold">Transcript</h2>
            <Button
              variant="ghost"
              size="sm"
              onClick={() => void messages.refetch()}
              disabled={messages.isFetching}
            >
              Refresh
            </Button>
          </div>
          {messages.isLoading ? (
            <ListSkeleton rows={2} />
          ) : messages.isError ? (
            <ErrorState error={messages.error} onRetry={() => void messages.refetch()} />
          ) : !messages.data?.length ? (
            <EmptyState
              title="No messages yet"
              body="Questions and answers appear here as they're saved."
            />
          ) : (
            <Transcript messages={messages.data} topics={topics} stickToBottom={live} />
          )}
        </section>

        <SessionActions
          kind="interview"
          sessionId={id}
          locked={locked}
          completeLabel="Complete interview"
          completeHint="Ends the interview. Afterwards you can generate your evaluation."
          extra={
            done ? (
              <Button asChild variant="secondary">
                <Link to="/app/evaluations/$sessionId" params={{ sessionId: id }}>
                  <BarChart3 /> View evaluation
                </Link>
              </Button>
            ) : undefined
          }
        />
      </div>
    </>
  );
}
