import { Mic, MicOff, PhoneOff, Volume2, Radio, RefreshCw } from "lucide-react";
import { useEffect } from "react";

import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/app/bits";
import { useVoiceCall, type CallState } from "@/lib/use-voice-call";
import { formatClock } from "@/lib/format";
import type { VoiceKind } from "@/lib/api/types";
import { cn } from "@/lib/utils";

const LIMIT_SECONDS = 10 * 60; // backend-enforced session length; shown for orientation only

const STATE_COPY: Record<CallState, string> = {
  idle: "Ready when you are",
  connecting: "Connecting…",
  live: "Live",
  reconnecting: "Reconnecting…",
  ended: "Call ended",
  error: "Couldn't connect",
};

interface Props {
  kind: VoiceKind;
  sessionId: string;
  agentName: string;
  /** Session is completed/cancelled/expired according to the backend: block joining. */
  locked: boolean;
  onClosed: () => void;
  /** Lets the page poll the persisted transcript only while a call is connected. */
  onStateChange?: (state: CallState) => void;
}

export function VoiceRoom({ kind, sessionId, agentName, locked, onClosed, onStateChange }: Props) {
  const call = useVoiceCall({ kind, sessionId, onClosed });
  useEffect(() => onStateChange?.(call.state), [call.state, onStateChange]);
  const busy = call.state === "connecting";
  const inCall = call.state === "live" || call.state === "reconnecting";
  const remaining = LIMIT_SECONDS - call.elapsed;

  return (
    <section
      className="glass relative overflow-hidden rounded-3xl p-6 md:p-8"
      aria-label="Voice session"
    >
      <div ref={call.audioHostRef} className="hidden" aria-hidden />

      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="relative grid h-12 w-12 place-items-center">
            {call.agentSpeaking && (
              <span className="pulse-ring absolute inset-0 rounded-full bg-primary/40" />
            )}
            <span className="relative grid h-12 w-12 place-items-center rounded-full bg-gradient-brand text-primary-foreground">
              <Radio className="h-6 w-6" />
            </span>
          </div>
          <div>
            <p className="font-semibold">{agentName}</p>
            <p className="text-xs text-muted-foreground" aria-live="polite">
              {STATE_COPY[call.state]}
            </p>
          </div>
        </div>
        {inCall && (
          <span className="flex items-center gap-2 rounded-full bg-destructive/15 px-3 py-1 text-xs font-medium text-destructive">
            <span className="h-2 w-2 animate-pulse rounded-full bg-destructive" />{" "}
            {formatClock(call.elapsed)}
            <span className="text-muted-foreground">
              · {remaining > 0 ? `${formatClock(remaining)} left` : "time limit reached"}
            </span>
          </span>
        )}
      </div>

      <div className="my-8 flex h-16 items-center justify-center gap-1" aria-hidden>
        {Array.from({ length: 36 }).map((_, i) => (
          <span
            key={i}
            className={cn(
              "w-1 rounded-full bg-gradient-brand transition-opacity",
              inCall && (call.agentSpeaking || call.userSpeaking)
                ? "wave-bar opacity-100"
                : "h-1.5 opacity-30",
            )}
            style={
              inCall && (call.agentSpeaking || call.userSpeaking)
                ? { height: `${30 + ((i * 37) % 70)}%`, animationDelay: `${(i % 8) * 0.12}s` }
                : undefined
            }
          />
        ))}
      </div>

      <p className="mb-5 text-center text-sm text-muted-foreground">
        {inCall
          ? call.agentSpeaking
            ? "The interviewer is speaking…"
            : call.userSpeaking
              ? "Listening to you…"
              : call.muted
                ? "You're muted."
                : "Your turn — speak naturally."
          : locked
            ? "This session is closed, so a new call can't be started."
            : "You'll be asked for microphone access, then the interviewer joins."}
      </p>

      {call.error && (
        <p
          role="alert"
          className="mb-5 rounded-xl bg-destructive/10 px-4 py-3 text-center text-sm text-destructive"
        >
          {call.error}
        </p>
      )}

      {call.needsAudioUnlock && inCall && (
        <div className="mb-5 flex justify-center">
          <Button variant="secondary" onClick={() => void call.unlockAudio()}>
            <Volume2 /> Enable interviewer audio
          </Button>
        </div>
      )}

      <div className="flex flex-wrap items-center justify-center gap-3">
        {!inCall && (
          <Button
            size="lg"
            className="rounded-full px-8"
            disabled={busy || locked}
            onClick={() => void call.start()}
          >
            {busy ? <Spinner /> : call.state === "idle" ? <Mic /> : <RefreshCw />}
            {busy ? "Connecting" : call.state === "idle" ? "Start voice session" : "Reconnect"}
          </Button>
        )}
        {inCall && (
          <>
            <Button
              variant="secondary"
              size="lg"
              className="rounded-full"
              onClick={() => void call.toggleMute()}
              aria-pressed={call.muted}
            >
              {call.muted ? <MicOff /> : <Mic />} {call.muted ? "Unmute" : "Mute"}
            </Button>
            <Button variant="destructive" size="lg" className="rounded-full" onClick={call.hangUp}>
              <PhoneOff /> Leave call
            </Button>
          </>
        )}
      </div>
      {call.state === "ended" && (
        <p className="mt-4 text-center text-xs text-muted-foreground">
          Leaving the call doesn't finish the session. Reconnect while it's still valid, or finish
          it below.
        </p>
      )}
    </section>
  );
}
