# CoachInterv — AI Voice Interview Coach

CoachInterv helps candidates prepare for interviews through guided voice conversations. A Discovery interview builds a candidate profile, and a Technical Interview uses that profile to create a tailored interview plan, run a live voice session, and produce structured feedback.

## Overview

The project combines a React web app, an ASP.NET Core API, Python AI services, PostgreSQL, Gemini, and LiveKit. The browser uses the API for account and interview workflows, then connects to LiveKit for real-time audio. A LiveKit worker runs the voice agent and sends interview transcripts back to the API for persistence.

CoachInterv currently includes:

- Account registration, email verification, login, logout, and password recovery
- Candidate profiles with skills and project history
- Discovery voice interviews to collect and confirm candidate profile details
- AI-generated technical interview plans tailored to the candidate
- Live technical voice interviews with persisted transcripts
- Interview evaluations with overall and per-topic feedback

## Architecture

```mermaid
flowchart LR
    Browser[React web app]
    API[ASP.NET Core API]
    DB[(PostgreSQL)]
    Agent[Python FastAPI agent]
    Worker[LiveKit voice worker]
    LK[LiveKit Cloud]
    Gemini[Gemini API]
    Email[Brevo email API]

    Browser -->|REST API| API
    API --> DB
    API -->|AI planning, responses, evaluation| Agent
    Agent --> Gemini
    API --> Email
    API -->|voice token and room dispatch| LK
    Browser <-->|real-time audio| LK
    Worker <-->|agent audio and room events| LK
    Worker -->|transcripts and session actions| API
    Worker --> Gemini
```

### Main components

**Frontend** — React and TypeScript app built with TanStack Start, TanStack Router, Vite, and Tailwind CSS. It handles account flows, profiles, interview plans, sessions, transcripts, and evaluation pages.

**.NET API** — ASP.NET Core API backed by Entity Framework Core and PostgreSQL. It owns authentication, candidate and session data, interview lifecycle, LiveKit tokens, and transcript persistence. EF Core migrations are applied by a one-shot Compose service at startup.

**AI agent API** — Python FastAPI service for Discovery, interview-plan generation, technical interview responses, and evaluation workflows using Gemini.

**Voice worker** — LiveKit Agents worker that joins Discovery and Technical Interview rooms, runs Gemini Live voice conversations, and persists transcript events through the .NET API.

**PostgreSQL** — Stores accounts, candidate profiles, Discovery sessions, interview plans, interview sessions, transcripts, and evaluations.

## Voice interview flows

### Discovery

The candidate speaks with the Discovery agent to build a profile, including professional title, current role, experience, summary, target role, career goals, skills, and projects. The backend tracks which required fields are complete and the candidate can review the resulting profile.

### Technical Interview

The candidate selects a plan generated from their profile and starts a voice session. The LiveKit worker asks questions based on the plan, saves transcript events through the API, and uses the interview context to evaluate the completed session.

Both voice flows require a browser microphone, working LiveKit credentials, and an accessible Gemini API. Account email verification and password recovery require valid Brevo configuration.

## Technology stack

| Area | Technologies |
| --- | --- |
| Frontend | React 19, TypeScript, TanStack Start, TanStack Router, Vite, Tailwind CSS |
| API | C#, .NET 10, ASP.NET Core, Entity Framework Core |
| AI services | Python, FastAPI, Google GenAI SDK, Gemini |
| Voice | LiveKit Cloud, LiveKit Agents, Gemini Live |
| Database | PostgreSQL |
| Email | Brevo |
| Containers | Docker, Docker Compose |

## Repository layout

```text
.
├── backend/
│   ├── agent/                 # FastAPI services and LiveKit worker
│   ├── src/                   # .NET API, application, domain, infrastructure
│   ├── tests/                 # .NET tests
│   ├── compose.yaml           # PostgreSQL, API, agent API, worker, migrations
│   ├── Dockerfile.api
│   └── Dockerfile.agent
├── frontend/                  # React web app and its Compose project
├── CoachInterv.slnx            # .NET solution
└── README.md
```

## Run with Docker Compose

Docker Desktop must be running. The backend and frontend are separate Compose projects and are started from their own directories.

### 1. Configure backend environment

From the repository root, create local environment files:

```powershell
Copy-Item backend/.env.example backend/.env
Copy-Item backend/agent/.env.example backend/agent/.env
```

Fill in the required values in both files. In particular:

- Configure PostgreSQL, JWT, and Brevo values in `backend/.env`.
- Configure `GEMINI_API_KEY`, `GEMINI_MODEL`, LiveKit, and worker settings in `backend/agent/.env`.
- Use the same `AGENT_API_KEY` and `VOICE_WORKER_API_KEY` in both files.
- Use matching LiveKit URL and API credentials in both files.
- For a non-Docker setup, set `DISCOVERY_AGENT_BASE_URL=http://localhost:8000` in `backend/.env` and `BACKEND_API_BASE_URL=http://localhost:5000` in `backend/agent/.env`.

Keep `.env` files private. They are ignored by Git and excluded from Docker build contexts. Commit the `.env.example` templates, not your local credentials.

### 2. Start the backend

The Compose file expects an external PostgreSQL data volume so database data is preserved when containers are recreated. On a fresh machine, create it once:

```powershell
docker volume create backend_coachinterv-postgres-data
```

Then start the backend from the `backend` directory:

```powershell
Set-Location backend
docker compose up --build -d
docker compose ps
```

The stack contains PostgreSQL, the .NET API, the Python agent API, the voice worker, and a one-shot database migration service. The API is available at `http://localhost:5000`; the agent API is available at `http://localhost:8000`.

### 3. Start the frontend

In a second PowerShell window, from the repository root:

```powershell
Set-Location frontend
docker compose up --build -d
```

Open the app at `http://localhost:8080`. The frontend proxies `/api` requests to the backend at `http://localhost:5000` by default. Set `VITE_API_PROXY_TARGET` in `frontend/.env` to use another API address.

To follow service logs:

```powershell
# Run from backend/
docker compose logs -f api agent-api voice-worker
```

Stop each stack with `docker compose down` from its directory. The backend PostgreSQL volume is preserved. To remove that data intentionally, remove the external volume separately with `docker volume rm backend_coachinterv-postgres-data`.

## Run without Docker

For local development without containerized application services, you still need PostgreSQL running and the environment files configured. Start the API from `backend` so it loads `backend/.env`:

```powershell
Set-Location backend
dotnet run --project .\src\CoachInterv.API\CoachInterv.API.csproj --launch-profile http
```

In separate terminals, create and install the Python environment from `backend/agent`:

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
```

Start the agent API:

```powershell
.\.venv\Scripts\python.exe -m uvicorn app.main:app --host 0.0.0.0 --port 8000
```

Start the LiveKit worker in another terminal from `backend/agent`:

```powershell
.\.venv\Scripts\python.exe -m app.voice.worker start
```

Run the frontend from `frontend`:

```powershell
npm ci
npm run dev
```

The frontend dev server uses `http://localhost:8080` and proxies API calls to `http://localhost:5000` by default.

## Tests and checks

Run the checks from the repository root unless noted otherwise.

```powershell
# Frontend tests, type check, and production build
Set-Location frontend
npm test
npx tsc --noEmit
npm run build

# .NET tests
Set-Location ..
dotnet test .\backend\tests\CoachInterv.Tests\CoachInterv.Tests.csproj

# Python agent tests (run from backend/agent with its virtual environment active)
Set-Location .\backend\agent
python -m unittest discover -s tests
```

Live voice calls additionally require valid external Gemini and LiveKit credentials and browser microphone access.

## Configuration and deployment notes

- Never commit runtime `.env` files or put credentials in source code.
- The Compose configuration is intended for local development and testing. Production hosting requires deployment-specific secrets, HTTPS, monitoring, backups, and database operations.
- The API currently has no CORS policy. If the frontend and API are deployed on separate origins, configure an allowlist for the frontend origin before deployment.
- The frontend stores authentication tokens in browser storage; review the authentication/session design before a public production launch.
- The voice worker must be running for Discovery and Technical Interview audio calls.

## Repository

[CoachInterv on GitHub](https://github.com/haidarmahdi099/coachinterv)

## License

No license has been selected for this repository yet.
