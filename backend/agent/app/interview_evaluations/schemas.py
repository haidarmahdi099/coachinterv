
from decimal import Decimal
from typing import Literal
from uuid import UUID
from decimal import Decimal
from pydantic import BaseModel, ConfigDict, Field


class InterviewEvaluationBaseModel(BaseModel):
    model_config = ConfigDict(populate_by_name=True)


# ---------------------------------------------------------
# Evaluation Request
# ---------------------------------------------------------

class EvaluationTopicInput(InterviewEvaluationBaseModel):
    id: UUID

    name: str = Field(min_length=1, max_length=150)

    description: str | None = None

    objective: str | None = None

    sequence: int = Field(ge=1, le=5)

    expected_proficiency_level: Literal[1, 2, 3, 4, 5] | None = Field(
        default=None,
        alias="expectedProficiencyLevel",
    )


class EvaluationInterviewPlanInput(InterviewEvaluationBaseModel):
    title: str

    target_role: str = Field(alias="targetRole")

    experience_level: Literal[1, 2, 3, 4, 5, 6] = Field(
        alias="experienceLevel",
    )

    overview: str | None = None

    estimated_duration_minutes: Literal[10] = Field(
        alias="estimatedDurationMinutes",
    )

    topics: list[EvaluationTopicInput] = Field(
        min_length=3,
        max_length=5,
    )


class EvaluationMessageInput(InterviewEvaluationBaseModel):
    id: UUID

    role: Literal["Candidate", "Assistant"]

    content: str = Field(min_length=1, max_length=10000)

    action: Literal["Question", "FollowUp", "Redirect"] | None = None

    interview_plan_topic_id: UUID | None = Field(
        default=None,
        alias="interviewPlanTopicId",
    )

    reply_to_message_id: UUID | None = Field(
        default=None,
        alias="replyToMessageId",
    )


class InterviewEvaluationRequest(InterviewEvaluationBaseModel):
    interview_session_id: UUID = Field(alias="interviewSessionId")

    interview_plan: EvaluationInterviewPlanInput = Field(
        alias="interviewPlan",
    )

    conversation: list[EvaluationMessageInput] = Field(
        min_length=2,
    )


# ---------------------------------------------------------
# Answer Evaluation
# ---------------------------------------------------------

class InterviewAnswerEvaluationResult(
    InterviewEvaluationBaseModel
):
    question_message_id: UUID = Field(alias="questionMessageId")

    candidate_message_id: UUID = Field(alias="candidateMessageId")

    interview_plan_topic_id: UUID = Field(alias="interviewPlanTopicId")

    score: float = Field(ge=0, le=100)

    feedback: str = Field(min_length=1, max_length=2000)

    strengths: list[str] = Field(default_factory=list)

    missing_concepts: list[str] = Field(
        default_factory=list,
        alias="missingConcepts",
    )

    recommendations: list[str] = Field(default_factory=list)


# ---------------------------------------------------------
# Topic Evaluation
# ---------------------------------------------------------

class InterviewTopicEvaluationResult(
    InterviewEvaluationBaseModel
):
    interview_plan_topic_id: UUID = Field(
        alias="interviewPlanTopicId",
    )

    score: float = Field(ge=0, le=100)

    feedback: str = Field(min_length=1, max_length=2000)

    strengths: list[str] = Field(default_factory=list)

    knowledge_gaps: list[str] = Field(
        default_factory=list,
        alias="knowledgeGaps",
    )

    recommendations: list[str] = Field(default_factory=list)


# ---------------------------------------------------------
# Final Interview Evaluation
# ---------------------------------------------------------

class InterviewEvaluationResponse(
    InterviewEvaluationBaseModel
):
    overall_score: float = Field(
    ge=0,
    le=100,
    alias="overallScore",
)

    overall_feedback: str = Field(
        min_length=1,
        max_length=4000,
        alias="overallFeedback",
    )

    strengths: list[str] = Field(default_factory=list)

    areas_for_improvement: list[str] = Field(
        default_factory=list,
        alias="areasForImprovement",
    )

    recommendations: list[str] = Field(default_factory=list)

    topic_evaluations: list[InterviewTopicEvaluationResult] = Field(
        min_length=1,
        alias="topicEvaluations",
    )

    answer_evaluations: list[InterviewAnswerEvaluationResult] = Field(
        min_length=1,
        alias="answerEvaluations",
    )
