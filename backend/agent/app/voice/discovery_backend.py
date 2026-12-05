
from uuid import UUID
from typing import Literal

from app.voice.backend_client import VoiceBackendClient


DiscoveryRole = Literal["Candidate", "Assistant"]


class DiscoveryBackend:
    def __init__(self, backend_client: VoiceBackendClient) -> None:
        self._backend_client = backend_client

    async def update_progress(
        self,
        session_id: UUID,
        completed_fields: list[str],
        missing_fields: list[str],
        not_applicable_fields: list[str],
    ) -> dict:
        payload = {
            "completedFields": completed_fields,
            "missingFields": missing_fields,
            "notApplicableFields": not_applicable_fields,
        }

        return await self._backend_client.post_json(
            f"api/discovery/sessions/{session_id}/voice/progress",
            payload,
        )

    async def persist_message(
        self,
        session_id: UUID,
        event_id: str,
        role: DiscoveryRole,
        content: str,
    ) -> dict:
        role_values = {
            "Candidate": 1,
            "Assistant": 2,
        }

        if not event_id.strip():
            raise ValueError("A LiveKit event ID is required.")

        if not content.strip():
            raise ValueError("Message content cannot be empty.")

        payload = {
            "eventId": event_id,
            "role": role_values[role],
            "content": content,
        }

        return await self._backend_client.post_json(
            f"api/discovery/sessions/{session_id}/voice/messages",
            payload,
        )
