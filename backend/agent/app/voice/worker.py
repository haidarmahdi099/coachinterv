from __future__ import annotations

import asyncio
import logging
from typing import Any
from uuid import UUID

from google.genai import types
from livekit.agents import (
    AgentSession,
    AgentServer,
    ConversationItemAddedEvent,
    JobContext,
    UserInputTranscribedEvent,
    cli,
)
from livekit.plugins.google import realtime

from app.config import get_settings
from app.voice.agent import (
    DiscoveryVoiceAgent,
    TechnicalInterviewVoiceAgent,
    conversation_item_text,
    event_identifier,
)
from app.voice.backend_client import VoiceBackendClient
from app.voice.discovery_backend import DiscoveryBackend
from app.voice.interview_backend import InterviewBackend
from app.voice.persistence import OrderedPersistenceQueue

logger = logging.getLogger("coachinterv.voice.worker")
settings = get_settings()
MAX_VOICE_SESSION_SECONDS = 10 * 60
server = AgentServer(
    ws_url=settings.livekit_url,
    api_key=settings.livekit_api_key,
    api_secret=settings.livekit_api_secret,
)


def resolve_session(room_name: str) -> tuple[str, UUID]:
    prefixes = {
        "coachinterv-discovery-": "discovery",
        "coachinterv-interview-": "interview",
    }
    for prefix, session_type in prefixes.items():
        if room_name.startswith(prefix):
            try:
                return session_type, UUID(room_name[len(prefix):])
            except ValueError as exc:
                raise ValueError("Room name contains an invalid session ID.") from exc
    raise ValueError("Room name does not identify a CoachInterv voice session.")


@server.rtc_session(agent_name="coachinterv_voice")
async def entrypoint(ctx: JobContext) -> None:
    backend_client = VoiceBackendClient()
    persistence: OrderedPersistenceQueue | None = None
    session: AgentSession | None = None
    shutdown = asyncio.Event()
    completion_requested = asyncio.Event()
    closing_assistant_persisted = asyncio.Event()
    completion_watch_task: asyncio.Task[None] | None = None
    room_name = ctx.job.room.name
    try:
        session_type, session_id = resolve_session(room_name)
        persistence = OrderedPersistenceQueue(session_id)

        def mark_completed() -> None:
            completion_requested.set()

        if session_type == "discovery":
            voice_agent = DiscoveryVoiceAgent(
                session_id,
                DiscoveryBackend(backend_client),
                flush_transcripts=persistence.flush,
                on_completed=mark_completed,
            )
        else:
            interview_backend = InterviewBackend(backend_client)
            interview_context = await interview_backend.get_context(session_id)
            if interview_context.get("sessionId", "").lower() != str(session_id).lower():
                raise ValueError("Interview context does not match the room session.")
            voice_agent = TechnicalInterviewVoiceAgent(
                session_id,
                interview_backend,
                interview_context,
                on_completed=mark_completed,
            )

        async def stop_after_completion_message() -> None:
            await completion_requested.wait()
            try:
                await asyncio.wait_for(closing_assistant_persisted.wait(), timeout=20)
            except TimeoutError:
                logger.warning("Completed voice session had no persisted closing response session=%s", session_id)
            shutdown.set()

        completion_watch_task = asyncio.create_task(stop_after_completion_message())

        model = realtime.RealtimeModel(
            model=settings.gemini_voice_model,
            api_key=settings.gemini_api_key,
            # Gemini Live models are not available on the stable v1 API.
            api_version="v1beta",
            input_audio_transcription=types.AudioTranscriptionConfig(),
            output_audio_transcription=types.AudioTranscriptionConfig(),
        )
        session = AgentSession(llm=model)

        @session.on("user_input_transcribed")
        def on_user_transcribed(event: UserInputTranscribedEvent) -> None:
            if not event.is_final or not event.transcript.strip():
                return
            event_id = event_identifier(
                room_name,
                "candidate",
                event.item_id,
                event.transcript,
                event.created_at,
            )

            async def persist_candidate() -> Any:
                if session_type == "discovery":
                    return await voice_agent.backend.persist_message(
                        session_id, event_id, "Candidate", event.transcript.strip()
                    )
                return await voice_agent.persist_candidate_transcript(
                    event_id, event.transcript.strip()
                )

            persistence.enqueue(event_id, "candidate", persist_candidate)

        @session.on("conversation_item_added")
        def on_conversation_item(event: ConversationItemAddedEvent) -> None:
            item = event.item
            if getattr(item, "role", None) != "assistant":
                return
            if getattr(item, "interrupted", False):
                return
            content = conversation_item_text(item)
            if not content:
                return
            item_id = getattr(item, "id", None)
            event_id = event_identifier(room_name, "assistant", item_id, content)
            if session_type == "discovery":
                operation = lambda: voice_agent.backend.persist_message(
                    session_id, event_id, "Assistant", content
                )
            else:
                async def persist_technical_assistant() -> Any:
                    try:
                        return await voice_agent.persist_assistant_item(event_id, content)
                    except Exception:
                        voice_agent.last_assistant_message_id = None
                        voice_agent.last_assistant_action = None
                        raise

                operation = persist_technical_assistant
            write_result = persistence.enqueue(event_id, "assistant", operation)
            if completion_requested.is_set():
                def mark_closing_persisted(future: asyncio.Future[Any]) -> None:
                    try:
                        if future.result() is None:
                            logger.error("Closing assistant response was not persisted session=%s", session_id)
                    except Exception:
                        logger.exception("Closing assistant persistence task failed session=%s", session_id)
                    closing_assistant_persisted.set()

                write_result.add_done_callback(mark_closing_persisted)

        @ctx.room.on("disconnected")
        def on_room_disconnected(*_: Any) -> None:
            shutdown.set()

        async def on_job_shutdown(*_: Any) -> None:
            shutdown.set()

        ctx.add_shutdown_callback(on_job_shutdown)
        await ctx.connect()
        await session.start(voice_agent, room=ctx.room)
        await session.generate_reply(
            instructions="Begin the voice interview now with your brief introduction and first question.",
            input_modality="audio",
        )
        try:
            await asyncio.wait_for(
                shutdown.wait(), timeout=MAX_VOICE_SESSION_SECONDS
            )
        except TimeoutError:
            logger.info("Voice session reached its maximum duration room=%s", room_name)
    except asyncio.CancelledError:
        raise
    except Exception:
        logger.exception("Voice job failed room=%s", room_name)
        raise
    finally:
        if session is not None:
            try:
                await session.aclose()
            except Exception:
                logger.exception("Failed to close LiveKit agent session room=%s", room_name)
        if persistence is not None:
            try:
                if not await persistence.close():
                    logger.error("Some voice messages were not persisted session=%s", session_id)
            except Exception:
                logger.exception("Failed to drain voice persistence queue session=%s", session_id)
        if completion_watch_task is not None and not completion_watch_task.done():
            completion_watch_task.cancel()
            await asyncio.gather(completion_watch_task, return_exceptions=True)
        await backend_client.close()


if __name__ == "__main__":
    cli.run_app(server)
