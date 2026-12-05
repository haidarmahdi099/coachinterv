from typing import Literal

from pydantic import BaseModel, ConfigDict, Field


class InterviewBaseModel(BaseModel):
    model_config = ConfigDict(populate_by_name=True)


class InterviewPlanTopicInput(InterviewBaseModel):
    name: str = Field(min_length=1, max_length=150)

    description: str | None = Field(
        default=None,
        max_length=2000,
    )

    objective: str | None = Field(
        default=None,
        max_length=1000,
    )

    sequence: int = Field(ge=1, le=5)

    expected_proficiency_level: Literal[1, 2, 3, 4, 5] | None = Field(
        default=None,
        alias="expectedProficiencyLevel",
    )


class InterviewPlanInput(InterviewBaseModel):
    title: str = Field(min_length=1, max_length=200)

    target_role: str = Field(
        min_length=1,
        max_length=150,
        alias="targetRole",
    )

    experience_level: Literal[1, 2, 3, 4, 5, 6] = Field(
        alias="experienceLevel",
    )

    overview: str | None = Field(
        default=None,
        max_length=2000,
    )

    estimated_duration_minutes: Literal[10] = Field(
        alias="estimatedDurationMinutes",
    )

    topics: list[InterviewPlanTopicInput] = Field(
        min_length=3,
        max_length=5,
    )


class InterviewMessageInput(InterviewBaseModel):
    role: Literal["Candidate", "Assistant"]

    content: str = Field(
        min_length=1,
        max_length=10000,
    )


class InterviewAgentRequest(InterviewBaseModel):
    interview_plan: InterviewPlanInput = Field(
        alias="interviewPlan",
    )

    conversation: list[InterviewMessageInput] = Field(
        default_factory=list,
    )


class InterviewAgentResponse(InterviewBaseModel):
    action: Literal[
        "question",
        "follow_up",
        "redirect",
    ]

    message: str = Field(
        min_length=1,
        max_length=2000,
    )

    topic_sequence: int | None = Field(
        default=None,
        ge=1,
        le=5,
        alias="topicSequence",
    )