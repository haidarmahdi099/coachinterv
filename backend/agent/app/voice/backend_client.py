from typing import Any

import httpx

from app.config import get_settings


class VoiceBackendClient:
    def __init__(
        self,
        *,
        transport: httpx.AsyncBaseTransport | None = None,
        base_url: str | None = None,
        api_key: str | None = None,
    ) -> None:
        settings = get_settings() if base_url is None or api_key is None else None
        configured_base_url = base_url or settings.backend_api_base_url
        configured_api_key = api_key or settings.voice_worker_api_key

        self._client = httpx.AsyncClient(
            base_url=configured_base_url.rstrip("/") + "/",
            headers={
                "X-Voice-Worker-Api-Key": configured_api_key,
                "Accept": "application/json",
            },
            timeout=httpx.Timeout(
                30.0,
                connect=5.0,
            ),
            transport=transport,
        )

    async def post_json(
        self,
        path: str,
        payload: dict[str, Any],
    ) -> dict[str, Any]:
        response = await self._client.post(
            path.lstrip("/"),
            json=payload,
        )

        response.raise_for_status()

        return response.json()

    async def get_json(self, path: str) -> dict[str, Any]:
        response = await self._client.get(path.lstrip("/"))
        response.raise_for_status()
        return response.json()

    async def close(self) -> None:
        await self._client.aclose()
