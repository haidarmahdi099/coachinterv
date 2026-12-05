from fastapi import APIRouter, Depends, HTTPException

from app.auth import verify_agent_api_key
from app.ai.gemini_client import GeminiClient
from app.interview_evaluations.schemas import (
    InterviewEvaluationRequest,
    InterviewEvaluationResponse,
)
from app.interview_evaluations.service import InterviewEvaluationService


router = APIRouter(
    prefix="/api/interview-evaluations",
    tags=["Interview Evaluations"],
)


async def get_interview_evaluation_service():
    gemini_client = GeminiClient()

    try:
        yield InterviewEvaluationService(gemini_client)
    finally:
        await gemini_client.close()


@router.post(
    "/generate",
    response_model=InterviewEvaluationResponse,
    dependencies=[Depends(verify_agent_api_key)],
)
async def generate_interview_evaluation(
    request: InterviewEvaluationRequest,
    service: InterviewEvaluationService = Depends(
        get_interview_evaluation_service
    ),
) -> InterviewEvaluationResponse:

    try:
        return await service.generate(request)

    except ValueError as exception:
        raise HTTPException(
            status_code=422,
            detail=str(exception),
        ) from exception