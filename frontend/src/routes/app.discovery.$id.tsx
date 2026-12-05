import { Link, createFileRoute } from "@tanstack/react-router";
import { useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, UserRound } from "lucide-react";
import { useCallback, useState } from "react";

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
import { formatDate, isTerminal } from "@/lib/format";
import { useMessages, useSession } from "@/lib/queries";
import type { CallState } from "@/lib/use-voice-call";

export const Route = createFileRoute("/app/discovery/$id")({
  head: () => ({ meta: [{ title: "Discovery session — CoachInterv" }] }),
  component: DiscoverySession,
});

function DiscoverySession() {
  const { id } = Route.useParams();
  const qc = useQueryClient();
  const session = useSession("discovery", id);
  const [live, setLive] = useState(false);
  const messages = useMessages("discovery", id, live);

  // After any room close, the backend (not the room) says whether the session is still valid.
  const onClosed = useCallback(() => {
    setLive(false);
    void qc.invalidateQueries({ queryKey: ["session", "discovery", id] });
    void qc.invalidateQueries({ queryKey: ["messages", "discovery", id] });
    void qc.invalidateQueries({ queryKey: ["profile"] });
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

  return (
    <>
      <Button asChild variant="ghost" size="sm" className="mb-4 -ml-3">
        <Link to="/app/discovery">
          <ArrowLeft /> All sessions
        </Link>
      </Button>
      <PageHeader
        title="Discovery session"
        sub={`Started ${formatDate(s.createdAtUtc)}. Answer one question at a time; the agent saves what it learns as you go.`}
        actions={<StatusPill status={s.status} />}
      />

      <div className="space-y-6">
        <VoiceRoom
          kind="discovery"
          sessionId={id}
          agentName="Discovery Agent"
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
              body="Your conversation will appear here as the agent saves it."
            />
          ) : (
            <Transcript messages={messages.data} stickToBottom={live} />
          )}
        </section>

        <SessionActions
          kind="discovery"
          sessionId={id}
          locked={locked}
          completeLabel="Finish & build my profile"
          completeHint="Ends the session and asks the backend to extract and validate your profile. Partial answers are kept if time ran out."
          extra={
            <Button asChild variant="secondary">
              <Link to="/app/profile">
                <UserRound /> View profile
              </Link>
            </Button>
          }
        />
      </div>
    </>
  );
}
