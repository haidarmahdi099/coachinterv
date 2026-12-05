from app.ai.gemini_client import GeminiClient
from app.interview_plans.schemas import (
    InterviewPlanGenerationRequest,
    InterviewPlanGenerationResponse,
)


class InterviewPlanAgentService:
    def __init__(self, gemini_client: GeminiClient):
        self._gemini_client = gemini_client

    async def generate(
        self,
        request: InterviewPlanGenerationRequest,
    ) -> InterviewPlanGenerationResponse:

        return await self._gemini_client.generate_interview_plan(
            request.candidate_profile
        )