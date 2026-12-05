# CoachInterv Frontend

The CoachInterv frontend is a responsive interview coaching app built with React, TanStack Start, Vite, and Tailwind CSS. It connects to the ASP.NET Core API and LiveKit voice sessions.

## Run locally

Requirements: Node.js and npm.

```sh
cd frontend
npm install
copy .env.example .env
npm run dev
```

Run the API from `backend` on `http://localhost:5000`. Vite forwards `/api` requests there by default. Set `VITE_API_PROXY_TARGET` in `.env` if the API uses another address.

## Run in Docker

The frontend Compose project is independent and starts the Vite development server:

```powershell
docker compose up --build
```

Open `http://localhost:8080`. By default, the container proxies `/api` to an API running on the host at `http://localhost:5000`. Override `VITE_API_PROXY_TARGET` when the API listens elsewhere. Start the backend Compose project separately from `../backend`.

## Checks

```sh
npm test
npx tsc --noEmit
npm run build
```

The app routes include the public landing and account pages, plus the authenticated dashboard, profile, discovery, interview plan, interview, and evaluation pages. See [BACKEND_NOTES.md](BACKEND_NOTES.md) for API integration details.
