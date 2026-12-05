
from pydantic import BaseModel, Field


class CandidateProject(BaseModel):
    name: str | None = None
    description: str | None = None
    technologies: list[str] = Field(default_factory=list)


class CandidateProfileExtraction(BaseModel):
    professional_title: str | None = None
    current_role: str | None = None
    professional_summary: str | None = None
    years_of_experience: float | None = None
    target_role: str | None = None
    career_goals: str | None = None

    skills: list[str] = Field(default_factory=list)
    projects: list[CandidateProject] = Field(default_factory=list)
