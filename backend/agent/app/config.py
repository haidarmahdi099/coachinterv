
from functools import lru_cache
from pathlib import Path

from pydantic import Field
from pydantic_settings import BaseSettings, SettingsConfigDict


AGENT_DIRECTORY = Path(__file__).resolve().parent.parent


class Settings(BaseSettings):
    agent_api_key: str
    voice_worker_api_key: str
    gemini_api_key: str
    gemini_model: str
    gemini_voice_model: str = "gemini-3.8-live"

    livekit_url: str
    livekit_api_key: str
    livekit_api_secret: str = Field(repr=False)
    backend_api_base_url: str = "http://localhost:5000"

    model_config = SettingsConfigDict(
        env_file=AGENT_DIRECTORY / ".env",
        env_file_encoding="utf-8",
        extra="ignore",
    )


@lru_cache
def get_settings() -> Settings:
    return Settings()
