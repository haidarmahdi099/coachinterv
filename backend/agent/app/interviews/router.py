from fastapi import APIRouter, Depends

from app.auth import verify_agent_api_key
from app.ai.gemini_client import GeminiClient
from app.interviews.schemas import (
    InterviewAgentRequest,
    InterviewAgentResponse,
)
from app.interviews.service import InterviewAgentService


router = APIRouter(
    prefix="/api/interviews",
    tags=["AI Interviews"],
)


async def get_interview_agent_service():
    gemini_client = GeminiClient()

    try:
        yield InterviewAgentService(gemini_client)
    finally:
        await gemini_client.close()


@router.post(
    "/respond",
    response_model=InterviewAgentResponse,
    dependencies=[Depends(verify_agent_api_key)],
)
async def generate_interview_response(
    request: InterviewAgentRequest,
    service: InterviewAgentService = Depends(
        get_interview_agent_service
    ),
) -> InterviewAgentResponse:

    return await service.generate(request)