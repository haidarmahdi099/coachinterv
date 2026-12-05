from typing import Literal

from pydantic import BaseModel, ConfigDict, Field


class InterviewPlanBaseModel(BaseModel):
    model_config = ConfigDict(populate_by_name=True)


class CandidateProjectInput(InterviewPlanBaseModel):
    name: str | None = None

    description: str | None = None

    technologies: list[str] = Field(default_factory=list)


class CandidateProfileInput(InterviewPlanBaseModel):
    professional_title: str | None = Field(
        default=None,
        alias="professionalTitle",
    )

    current_role: str | None = Field(
        default=None,
        alias="currentRole",
    )

    professional_summary: str | None = Field(
        default=None,
        alias="professionalSummary",
    )

    years_of_experience: float | None = Field(
    default=None,
    alias="yearsOfExperience",
)

    target_role: str | None = Field(
        default=None,
        alias="targetRole",
    )

    career_goals: str | None = Field(
        default=None,
        alias="careerGoals",
    )

    skills: list[str] = Field(default_factory=list)

    projects: list[CandidateProjectInput] = Field(
        default_factory=list,
    )


class InterviewPlanGenerationRequest(InterviewPlanBaseModel):
    candidate_profile: CandidateProfileInput = Field(
        alias="candidateProfile",
    )


class InterviewPlanTopicResponse(InterviewPlanBaseModel):
    name: str = Field(max_length=150)

    description: str = Field(max_length=2000)

    objective: str = Field(max_length=1000)

    sequence: int = Field(ge=1)

    expected_proficiency_level: Literal[1, 2, 3, 4, 5] | None = Field(
        default=None,
        alias="expectedProficiencyLevel",
        description=(
            "Expected proficiency: 1 Beginner, 2 Elementary, "
            "3 Intermediate, 4 Advanced, 5 Expert."
        ),
    )


class InterviewPlanGenerationResponse(InterviewPlanBaseModel):
    title: str = Field(max_length=200)

    target_role: str = Field(
        max_length=150,
        alias="targetRole",
    )

    experience_level: Literal[1, 2, 3, 4, 5, 6] = Field(
        alias="experienceLevel",
        description=(
            "1 Student, 2 EntryLevel, 3 Junior, "
            "4 MidLevel, 5 Senior, 6 Lead."
        ),
    )

    overview: str = Field(max_length=2000)

    estimated_duration_minutes: Literal[10] = Field(
    alias="estimatedDurationMinutes",
)

    topics: list[InterviewPlanTopicResponse] = Field(
    min_length=3,
    max_length=5,
)