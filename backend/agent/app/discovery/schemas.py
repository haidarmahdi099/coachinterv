
from typing import Literal
from uuid import UUID

from pydantic import BaseModel, Field, model_validator


DiscoveryInformationField = Literal[
    "professional_title",
    "current_role",
    "years_of_experience",
    "professional_summary",
    "target_role",
    "career_goals",
    "skills",
    "projects",
]


class DiscoveryMessage(BaseModel):
    role: Literal["user", "assistant"]
    content: str


class DiscoveryAgentRequest(BaseModel):
    discovery_session_id: UUID = Field(alias="discoverySessionId")

    messages: list[DiscoveryMessage]

    previously_completed_fields: list[DiscoveryInformationField] = Field(
    default_factory=list,
    alias="previouslyCompletedFields",
)

    required_follow_up_fields: list[DiscoveryInformationField] = Field(
        default_factory=list,
        alias="requiredFollowUpFields",
    )


class DiscoveryAgentResponse(BaseModel):
    content: str = Field(min_length=1)

    action: Literal["continue", "ready_to_complete"]

    completed_fields: list[DiscoveryInformationField] = Field(
        default_factory=list,
        alias="completedFields",
    )

    missing_fields: list[DiscoveryInformationField] = Field(
        default_factory=list,
        alias="missingFields",
    )

    not_applicable_fields: list[DiscoveryInformationField] = Field(
        default_factory=list,
        alias="notApplicableFields",
    )

    @model_validator(mode="after")
    def validate_completeness(self):
        fields = set(DiscoveryInformationField.__args__)

        completed = set(self.completed_fields)
        missing = set(self.missing_fields)
        not_applicable = set(self.not_applicable_fields)

        if len(completed) != len(self.completed_fields):
            raise ValueError("Duplicate completed fields are not allowed.")

        if len(missing) != len(self.missing_fields):
            raise ValueError("Duplicate missing fields are not allowed.")

        if len(not_applicable) != len(self.not_applicable_fields):
            raise ValueError("Duplicate not-applicable fields are not allowed.")

        if completed & missing or completed & not_applicable or missing & not_applicable:
            raise ValueError("Discovery field classifications cannot overlap.")

        if completed | missing | not_applicable != fields:
            raise ValueError(
                "Every discovery information field must be classified."
            )

        allowed_not_applicable = {"current_role", "projects"}

        if not_applicable - allowed_not_applicable:
            raise ValueError(
                "Only current role and projects can be marked not applicable."
            )

        if self.action == "ready_to_complete" and missing:
            raise ValueError(
                "Discovery cannot be ready to complete while required information is missing."
            )

        return self


class CandidateProfileExtractionRequest(BaseModel):
    discovery_session_id: UUID = Field(alias="discoverySessionId")
    conversation: list[DiscoveryMessage]
