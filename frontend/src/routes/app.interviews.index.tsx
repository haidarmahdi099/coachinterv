import { Link, createFileRoute } from "@tanstack/react-router";
import { Mic } from "lucide-react";

import { EmptyState, PageHeader } from "@/components/app/bits";
import { SessionList } from "@/components/app/session-list";
import { Button } from "@/components/ui/button";

export const Route = createFileRoute("/app/interviews/")({
  head: () => ({ meta: [{ title: "Interviews — CoachInterv" }] }),
  component: InterviewsIndex,
});

function InterviewsIndex() {
  const pick = (
    <Button asChild className="rounded-full">
      <Link to="/app/plans">
        <Mic /> Pick a plan to start
      </Link>
    </Button>
  );
  return (
    <>
      <PageHeader
        title="Interviews"
        sub="Every technical interview you've started. Open one to rejoin, read the transcript, or view your evaluation."
        actions={pick}
      />
      <SessionList
        kind="interview"
        empty={
          <EmptyState
            title="No interviews yet"
            body="Choose one of your interview plans to start a live voice interview."
            action={pick}
          />
        }
      />
    </>
  );
}
