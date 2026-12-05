import { useCallback, useEffect, useRef, useState } from "react";
import type { Room } from "livekit-client";

import { errorMessage } from "./api/client";
import { sessionApi } from "./api/services";
import type { VoiceKind } from "./api/types";

export type CallState = "idle" | "connecting" | "live" | "reconnecting" | "ended" | "error";

interface Options {
  kind: VoiceKind;
  sessionId: string;
  /** Fired after the room closes for any reason so the page can reload authoritative session status. */
  onClosed?: () => void;
}

/**
 * Voice call lifecycle for a Discovery or Technical Interview session:
 *   mic permission -> POST voice/start -> POST voice/token -> join LiveKit -> publish mic, play agent audio.
 * A room disconnect never marks the session complete; the caller re-fetches backend status in onClosed.
 */
export function useVoiceCall({ kind, sessionId, onClosed }: Options) {
  const [state, setState] = useState<CallState>("idle");
  const [error, setError] = useState<string | null>(null);
  const [muted, setMuted] = useState(false);
  const [agentSpeaking, setAgentSpeaking] = useState(false);
  const [userSpeaking, setUserSpeaking] = useState(false);
  const [needsAudioUnlock, setNeedsAudioUnlock] = useState(false);
  const [elapsed, setElapsed] = useState(0);

  const roomRef = useRef<Room | null>(null);
  const audioHostRef = useRef<HTMLDivElement | null>(null);
  const hangingUp = useRef(false);
  const onClosedRef = useRef(onClosed);
  onClosedRef.current = onClosed;

  // Elapsed timer while connected (display only; the backend enforces the 10-minute limit).
  useEffect(() => {
    if (state !== "live" && state !== "reconnecting") return;
    const t = window.setInterval(() => setElapsed((s) => s + 1), 1000);
    return () => window.clearInterval(t);
  }, [state]);

  const teardown = useCallback(() => {
    const room = roomRef.current;
    roomRef.current = null;
    if (room) void room.disconnect();
    audioHostRef.current?.replaceChildren();
    setAgentSpeaking(false);
    setUserSpeaking(false);
  }, []);

  useEffect(() => teardown, [teardown]);

  const start = useCallback(async () => {
    if (roomRef.current) return;
    setError(null);
    setElapsed(0);
    setMuted(false);
    hangingUp.current = false;
    setState("connecting");
    try {
      // 1. Ask for the mic BEFORE starting the session so a denial doesn't burn the 10-minute window.
      if (!navigator.mediaDevices?.getUserMedia)
        throw new Error("This browser can't access a microphone.");
      try {
        const probe = await navigator.mediaDevices.getUserMedia({ audio: true });
        probe.getTracks().forEach((t) => t.stop());
      } catch (e) {
        const name = e instanceof DOMException ? e.name : "";
        if (name === "NotAllowedError" || name === "SecurityError")
          throw new Error(
            "Microphone permission was denied. Allow it in your browser's address bar and try again.",
          );
        if (name === "NotFoundError" || name === "OverconstrainedError")
          throw new Error("No microphone was found. Connect one and try again.");
        throw new Error("Couldn't open your microphone. Check that no other app is using it.");
      }

      // 2. Backend lifecycle: start/validate, then fetch short-lived room credentials.
      await sessionApi.startVoice(kind, sessionId);
      const creds = await sessionApi.voiceToken(kind, sessionId);

      // 3. LiveKit (browser-only, so load lazily to keep SSR clean).
      const { Room, RoomEvent, Track } = await import("livekit-client");
      const room = new Room({ adaptiveStream: true, dynacast: true });
      roomRef.current = room;

      room
        .on(RoomEvent.TrackSubscribed, (track) => {
          if (track.kind !== Track.Kind.Audio) return;
          const el = track.attach();
          audioHostRef.current?.appendChild(el);
        })
        .on(RoomEvent.TrackUnsubscribed, (track) => {
          track.detach().forEach((el) => el.remove());
        })
        .on(RoomEvent.ActiveSpeakersChanged, (speakers) => {
          setAgentSpeaking(speakers.some((s) => !s.isLocal));
          setUserSpeaking(speakers.some((s) => s.isLocal));
        })
        .on(RoomEvent.AudioPlaybackStatusChanged, () => setNeedsAudioUnlock(!room.canPlaybackAudio))
        .on(RoomEvent.Reconnecting, () => setState("reconnecting"))
        .on(RoomEvent.Reconnected, () => setState("live"))
        .on(RoomEvent.MediaDevicesError, () => {
          setError("Microphone problem. Check your device and reconnect.");
        })
        .on(RoomEvent.Disconnected, () => {
          if (roomRef.current !== room) return;
          roomRef.current = null;
          audioHostRef.current?.replaceChildren();
          setAgentSpeaking(false);
          setUserSpeaking(false);
          setState("ended");
          if (!hangingUp.current) setError("The connection to the interviewer was lost.");
          onClosedRef.current?.();
        });

      await room.connect(creds.serverUrl, creds.token);
      await room.localParticipant.setMicrophoneEnabled(true);
      setNeedsAudioUnlock(!room.canPlaybackAudio);
      setState("live");
    } catch (e) {
      teardown();
      setState("error");
      setError(errorMessage(e, "Couldn't start the voice session."));
      onClosedRef.current?.();
    }
  }, [kind, sessionId, teardown]);

  const hangUp = useCallback(() => {
    hangingUp.current = true;
    const room = roomRef.current;
    if (room) void room.disconnect();
    else {
      setState("ended");
      onClosedRef.current?.();
    }
  }, []);

  const toggleMute = useCallback(async () => {
    const room = roomRef.current;
    if (!room) return;
    const next = !muted;
    try {
      await room.localParticipant.setMicrophoneEnabled(!next);
      setMuted(next);
    } catch {
      setError("Couldn't change the microphone state.");
    }
  }, [muted]);

  const unlockAudio = useCallback(async () => {
    const room = roomRef.current;
    if (!room) return;
    await room.startAudio();
    setNeedsAudioUnlock(!room.canPlaybackAudio);
  }, []);

  return {
    state,
    error,
    muted,
    agentSpeaking,
    userSpeaking,
    needsAudioUnlock,
    elapsed,
    audioHostRef,
    start,
    hangUp,
    toggleMute,
    unlockAudio,
  };
}
