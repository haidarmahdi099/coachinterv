# CoachInterv backend containers

This Compose project is for local development and testing. It runs PostgreSQL, applies the EF Core migrations, starts the .NET API and AI agent API, and registers the LiveKit voice worker.

## Configure

From this directory, create the runtime environment files from the examples:

```powershell
Copy-Item .env.example .env
Copy-Item agent/.env.example agent/.env
```

Set the database password, JWT secret, agent shared keys, Gemini credentials/model, LiveKit credentials, and Brevo sender/API key in those files. The API and agent must use matching `AGENT_API_KEY` and `VOICE_WORKER_API_KEY` values. Keep these `.env` files private; they are excluded from Docker build contexts.

## Start

```powershell
docker compose up --build
```

The API is available at `http://localhost:5000`; the agent API is at `http://localhost:8000`. Compose waits for PostgreSQL, applies migrations with API background workers disabled, then starts the API with those workers enabled. The voice worker connects to LiveKit using the configured credentials.

Stop the containers with `docker compose down`. To also delete the local PostgreSQL data volume, use `docker compose down --volumes`.
