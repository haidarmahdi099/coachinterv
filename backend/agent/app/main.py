from fastapi import FastAPI

from app.discovery.router import router as discovery_router
from app.interview_plans.router import router as interview_plans_router
from app.interviews.router import router as interviews_router
from app.interview_evaluations.router import (
    router as interview_evaluations_router,
)

app = FastAPI(
    title="CoachInterv AI Agent",
    description=(
        "AI-powered candidate discovery, interview planning, "
        "and technical interview services."
    ),
    version="1.0.0",
)


app.include_router(discovery_router)
app.include_router(interview_plans_router)
app.include_router(interviews_router)
app.include_router(interview_evaluations_router)

@app.get("/health")
async def health_check():
    return {
        "status": "healthy",
        "service": "coachinterv-ai-agent"
    }