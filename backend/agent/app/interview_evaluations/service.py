
from app.ai.gemini_client import GeminiClient
from app.interview_evaluations.schemas import (
    InterviewEvaluationRequest,
    InterviewEvaluationResponse,
)


class InterviewEvaluationService:
    def __init__(self, gemini_client: GeminiClient):
        self._gemini_client = gemini_client

    async def generate(
        self,
        request: InterviewEvaluationRequest,
    ) -> InterviewEvaluationResponse:

        # ---------------------------------------------
        # Validate interview plan topics.
        # ---------------------------------------------

        topic_ids = [
            topic.id
            for topic in request.interview_plan.topics
        ]

        if len(topic_ids) != len(set(topic_ids)):
            raise ValueError(
                "The interview plan contains duplicate topic IDs."
            )

        messages = request.conversation

        message_ids = [
            message.id
            for message in messages
        ]

        if len(message_ids) != len(set(message_ids)):
            raise ValueError(
                "The conversation contains duplicate message IDs."
            )

        messages_by_id = {
            message.id: message
            for message in messages
        }

        message_positions = {
            message.id: index
            for index, message in enumerate(messages)
        }

        valid_topic_ids = set(topic_ids)

        # ---------------------------------------------
        # Validate technical questions and answers.
        # ---------------------------------------------

        evaluated_pairs = set()
        assessed_topics = set()

        answered_questions = set()

        for candidate_message in messages:

            if candidate_message.role != "Candidate":
                continue

            if candidate_message.reply_to_message_id is None:
                continue

            question = messages_by_id.get(
                candidate_message.reply_to_message_id
            )

            if question is None:
                raise ValueError(
                    "A candidate answer references an unknown message."
                )

            if question.role != "Assistant":
                raise ValueError(
                    "A candidate answer must reference an assistant message."
                )

            if (
                message_positions[question.id]
                >= message_positions[candidate_message.id]
            ):
                raise ValueError(
                    "A candidate answer cannot precede its question."
                )

            # Redirect messages are never technically evaluated.
            if question.action == "Redirect":
                continue

            if question.action not in ("Question", "FollowUp"):
                raise ValueError(
                    "A candidate answer references an invalid assistant action."
                )

            topic_id = question.interview_plan_topic_id

            if topic_id is None or topic_id not in valid_topic_ids:
                raise ValueError(
                    "A technical question references an invalid interview topic."
                )

            if question.id in answered_questions:
                raise ValueError(
                    "A technical question cannot have multiple linked answers."
                )

            answered_questions.add(question.id)

            pair = (
                question.id,
                candidate_message.id,
            )

            evaluated_pairs.add(pair)
            assessed_topics.add(topic_id)

        if not evaluated_pairs:
            raise ValueError(
                "The interview does not contain any valid technical answers."
            )

        # ---------------------------------------------
        # Generate the AI evaluation.
        # ---------------------------------------------

        evaluation = await self._gemini_client.generate_interview_evaluation(
            request
        )

        # ---------------------------------------------
        # Verify the final evaluation is complete.
        # ---------------------------------------------

        returned_pairs = {
            (
                answer.question_message_id,
                answer.candidate_message_id,
            )
            for answer in evaluation.answer_evaluations
        }

        if returned_pairs != evaluated_pairs:
            raise ValueError(
                "The evaluation does not cover all valid candidate answers."
            )

        returned_topics = {
            topic.interview_plan_topic_id
            for topic in evaluation.topic_evaluations
        }

        if returned_topics != assessed_topics:
            raise ValueError(
                "The evaluation does not cover all assessed interview topics."
            )

        return evaluation
