import { createFileRoute, useNavigate } from "@tanstack/react-router";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { MessageSquareText } from "lucide-react";
import { toast } from "sonner";

import { EmptyState, PageHeader, Spinner } from "@/components/app/bits";
import { SessionList } from "@/components/app/session-list";
import { Button } from "@/components/ui/button";
import { errorMessage } from "@/lib/api/client";
import { sessionApi } from "@/lib/api/services";

export const Route = createFileRoute("/app/discovery/")({
  head: () => ({ meta: [{ title: "Discovery — CoachInterv" }] }),
  component: DiscoveryIndex,
});

function DiscoveryIndex() {
  const navigate = useNavigate();
  const qc = useQueryClient();
  const create = useMutation({
    mutationFn: () => sessionApi.createDiscovery(),
    onSuccess: async (s) => {
      await qc.invalidateQueries({ queryKey: ["sessions", "discovery"] });
      await navigate({ to: "/app/discovery/$id", params: { id: s.id } });
    },
    onError: (e) => toast.error(errorMessage(e, "Couldn't create a Discovery session.")),
  });
  const start = (
    <Button className="rounded-full" disabled={create.isPending} onClick={() => create.mutate()}>
      {create.isPending ? <Spinner /> : <MessageSquareText />} New Discovery session
    </Button>
  );

  return (
    <>
      <PageHeader
        title="Discovery"
        sub="Talk to the Discovery agent about your experience, projects and goals. It turns the conversation into your candidate profile."
        actions={start}
      />
      <SessionList
        kind="discovery"
        empty={
          <EmptyState
            title="No Discovery sessions yet"
            body="Start a 10-minute voice conversation and we'll build your profile from it."
            action={start}
          />
        }
      />
    </>
  );
}
