import { useMutation, useQueryClient } from "@tanstack/react-query";
import { toast } from "sonner";
import type { ReactNode } from "react";

import { Spinner } from "@/components/app/bits";
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger,
} from "@/components/ui/alert-dialog";
import { Button } from "@/components/ui/button";
import { errorMessage } from "@/lib/api/client";
import { sessionApi } from "@/lib/api/services";
import type { VoiceKind } from "@/lib/api/types";

interface Props {
  kind: VoiceKind;
  sessionId: string;
  /** Session already completed / cancelled / expired per the backend. */
  locked: boolean;
  completeLabel: string;
  completeHint: string;
  onCompleted?: () => void;
  extra?: ReactNode;
}

/** Complete / cancel through the backend lifecycle. Status always comes from the server afterwards. */
export function SessionActions({
  kind,
  sessionId,
  locked,
  completeLabel,
  completeHint,
  onCompleted,
  extra,
}: Props) {
  const qc = useQueryClient();
  const refresh = async () => {
    await Promise.all([
      qc.invalidateQueries({ queryKey: ["session", kind, sessionId] }),
      qc.invalidateQueries({ queryKey: ["messages", kind, sessionId] }),
      qc.invalidateQueries({ queryKey: ["sessions", kind] }),
      qc.invalidateQueries({ queryKey: ["profile"] }),
    ]);
  };

  const complete = useMutation({
    mutationFn: () => sessionApi.complete(kind, sessionId),
    onSuccess: async () => {
      toast.success("Session completed.");
      await refresh();
      onCompleted?.();
    },
    onError: async (e) => {
      toast.error(errorMessage(e, "Couldn't complete the session."));
      await refresh();
    },
  });
  const cancel = useMutation({
    mutationFn: () => sessionApi.cancel(kind, sessionId),
    onSuccess: async () => {
      toast.success("Session cancelled.");
      await refresh();
    },
    onError: async (e) => {
      toast.error(errorMessage(e, "Couldn't cancel the session."));
      await refresh();
    },
  });

  return (
    <div className="rounded-3xl border border-border bg-card p-6">
      <h2 className="font-semibold">Finish up</h2>
      <p className="mt-1 text-sm text-muted-foreground">{completeHint}</p>
      <div className="mt-4 flex flex-wrap gap-3">
        <Button
          disabled={locked || complete.isPending || cancel.isPending}
          onClick={() => complete.mutate()}
        >
          {complete.isPending && <Spinner />} {completeLabel}
        </Button>
        {extra}
        <AlertDialog>
          <AlertDialogTrigger asChild>
            <Button variant="outline" disabled={locked || complete.isPending || cancel.isPending}>
              Cancel session
            </Button>
          </AlertDialogTrigger>
          <AlertDialogContent>
            <AlertDialogHeader>
              <AlertDialogTitle>Cancel this session?</AlertDialogTitle>
              <AlertDialogDescription>
                The session will be closed and can't be resumed. Anything already saved to the
                transcript stays available.
              </AlertDialogDescription>
            </AlertDialogHeader>
            <AlertDialogFooter>
              <AlertDialogCancel>Keep session</AlertDialogCancel>
              <AlertDialogAction onClick={() => cancel.mutate()}>Cancel session</AlertDialogAction>
            </AlertDialogFooter>
          </AlertDialogContent>
        </AlertDialog>
      </div>
    </div>
  );
}
