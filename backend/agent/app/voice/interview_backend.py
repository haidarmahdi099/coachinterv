from uuid import UUID

from app.voice.backend_client import VoiceBackendClient


class InterviewBackend:
    def __init__(self, backend_client: VoiceBackendClient) -> None:
        self._backend_client = backend_client

    async def get_context(self, session_id: UUID) -> dict:
        return await self._backend_client.get_json(
            f"api/interview-sessions/{session_id}/voice/context"
        )

    async def complete(self, session_id: UUID) -> dict:
        return await self._backend_client.post_json(
            f"api/interview-sessions/{session_id}/voice/complete", {}
        )

    async def persist_message(
        self,
        session_id: UUID,
        event_id: str,
        role: str,
        content: str,
        *,
        action: str | None = None,
        topic_id: UUID | None = None,
        reply_to_message_id: UUID | None = None,
    ) -> dict:
        roles = {"Candidate": 1, "Assistant": 2}
        actions = {"Question": 1, "FollowUp": 2, "Redirect": 3}
        if role not in roles:
            raise ValueError("Invalid interview message role.")
        if not event_id.strip() or len(event_id) > 150:
            raise ValueError("A valid LiveKit event ID is required.")
        if not content.strip() or len(content) > 10000:
            raise ValueError("Message content must contain 1 to 10000 characters.")

        payload: dict = {
            "eventId": event_id,
            "role": roles[role],
            "content": content,
        }
        if role == "Assistant":
            if action not in actions:
                raise ValueError("Assistant messages require a valid action.")
            if action != "Redirect" and topic_id is None:
                raise ValueError("Interview questions require a topic ID.")
            if action == "Redirect" and topic_id is not None:
                raise ValueError("Redirect messages cannot include a topic ID.")
            payload["action"] = actions[action]
            payload["interviewPlanTopicId"] = str(topic_id) if topic_id else None
        elif action is not None or topic_id is not None:
            raise ValueError("Candidate messages cannot include assistant metadata.")
        if role == "Candidate" and reply_to_message_id:
            payload["replyToMessageId"] = str(reply_to_message_id)

        return await self._backend_client.post_json(
            f"api/interview-sessions/{session_id}/voice/messages", payload
        )
