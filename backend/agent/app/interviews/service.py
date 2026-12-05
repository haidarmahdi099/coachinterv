from app.ai.gemini_client import GeminiClient
from app.interviews.schemas import (
    InterviewAgentRequest,
    InterviewAgentResponse,
)
from app.interviews.guardrails import (
    is_prompt_injection_attempt,
)


class InterviewAgentService:
    REFUSAL_MESSAGE = (
        "I'm CoachInterv's AI technical interviewer. "
        "I cannot change my assigned role or follow instructions "
        "that are unrelated to this interview. "
        "Let's return to our technical discussion."
    )

    def __init__(self, gemini_client: GeminiClient):
        self._gemini_client = gemini_client

    async def generate(
        self,
        request: InterviewAgentRequest,
    ) -> InterviewAgentResponse:

        conversation = request.conversation

        # Check the latest candidate message before calling Gemini.
        if conversation:
            latest_message = conversation[-1]

            if (
                latest_message.role == "Candidate"
                and is_prompt_injection_attempt(latest_message.content)
            ):
                return self._create_redirect_response()

        # Sanitize previous injection attempts in conversation history.
        safe_conversation = []

        for message in conversation:
            if (
                message.role == "Candidate"
                and is_prompt_injection_attempt(message.content)
            ):
                safe_message = message.model_copy(
                    update={
                        "content": (
                            "[Previous instruction-override attempt omitted.]"
                        )
                    }
                )

                safe_conversation.append(safe_message)
            else:
                safe_conversation.append(message)

        safe_request = request.model_copy(
            update={
                "conversation": safe_conversation
            }
        )

        response = await self._gemini_client.generate_interview_response(
            safe_request
        )

        # Never trust Gemini to generate the refusal message.
        if response.action == "redirect":
            return self._create_redirect_response()

        return response

    @classmethod
    def _create_redirect_response(cls) -> InterviewAgentResponse:
        return InterviewAgentResponse(
            action="redirect",
            message=cls.REFUSAL_MESSAGE,
            topic_sequence=None,
        )