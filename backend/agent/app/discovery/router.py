
from fastapi import APIRouter, Depends

from app.auth import verify_agent_api_key
from app.ai.gemini_client import GeminiClient
from app.discovery.schemas import (
    DiscoveryAgentRequest,
    DiscoveryAgentResponse,
    CandidateProfileExtractionRequest,
)
from app.discovery.profile_schemas import CandidateProfileExtraction
from app.discovery.service import DiscoveryAgentService


router = APIRouter(
    prefix="/api/discovery",
    tags=["Discovery"],
)


def get_discovery_agent_service() -> DiscoveryAgentService:
    gemini_client = GeminiClient()

    return DiscoveryAgentService(gemini_client)


@router.post(
    "/message",
    response_model=DiscoveryAgentResponse,
    dependencies=[Depends(verify_agent_api_key)],
)
async def send_message(
    request: DiscoveryAgentRequest,
    service: DiscoveryAgentService = Depends(
        get_discovery_agent_service
    ),
) -> DiscoveryAgentResponse:

    return await service.process_message(request)


@router.post(
    "/extract-profile",
    response_model=CandidateProfileExtraction,
    dependencies=[Depends(verify_agent_api_key)],
)
async def extract_candidate_profile(
    request: CandidateProfileExtractionRequest,
) -> CandidateProfileExtraction:

    gemini_client = GeminiClient()
    service = DiscoveryAgentService(gemini_client)

    try:
        return await service.extract_candidate_profile(request)
    finally:
        await gemini_client.close()
