
import secrets

from fastapi import HTTPException, Security, status
from fastapi.security import APIKeyHeader

from app.config import get_settings


api_key_header = APIKeyHeader(
    name="X-Agent-Api-Key",
    auto_error=False,
)


async def verify_agent_api_key(
    api_key: str | None = Security(api_key_header),
) -> None:
    settings = get_settings()

    if not api_key or not secrets.compare_digest(
        api_key,
        settings.agent_api_key,
    ):
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Invalid or missing agent API key.",
        )
