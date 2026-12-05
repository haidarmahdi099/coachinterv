from fastapi import APIRouter, Depends

from app.auth import verify_agent_api_key
from app.ai.gemini_client import GeminiClient
from app.interview_plans.schemas import (
    InterviewPlanGenerationRequest,
    InterviewPlanGenerationResponse,
)
from app.interview_plans.service import InterviewPlanAgentService


router = APIRouter(
    prefix="/api/interview-plans",
    tags=["Interview Plans"],
)


async def get_interview_plan_agent_service():
    gemini_client = GeminiClient()

    try:
        yield InterviewPlanAgentService(gemini_client)
    finally:
        await gemini_client.close()


@router.post(
    "/generate",
    response_model=InterviewPlanGenerationResponse,
    dependencies=[Depends(verify_agent_api_key)],
)
async def generate_interview_plan(
    request: InterviewPlanGenerationRequest,
    service: InterviewPlanAgentService = Depends(
        get_interview_plan_agent_service
    ),
) -> InterviewPlanGenerationResponse:

    return await service.generate(request)