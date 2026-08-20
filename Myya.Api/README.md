# Myya API

## Local development

### Run with Docker Compose

```bash
cp .env.example .env
docker compose up --build
```

The API is available at `http://localhost:8080`. Docker Compose waits for PostgreSQL and Redis, applies EF migrations once during API startup, and persists their data in named volumes.

### Local HTTPS certificate

```bash
dotnet dev-certs https --trust
mkdir -p .https
dotnet dev-certs https -ep ./.https/myya-api.pfx -p "your-local-certificate-password"
HTTPS_CERT_PASSWORD="your-local-certificate-password" docker compose -f docker-compose.yml -f docker-compose.https.yml up --build
```

The HTTPS endpoint is `https://localhost:8443`. The `.https` directory, `.env`, logs, and all `appsettings*.json` files are excluded from Git. Start a new local configuration from `appsettings.example.json`; use environment variables or .NET user secrets for all real credentials.

### Health check

- Liveness: `http://localhost:8080/health/live`
- Readiness (application, PostgreSQL, Redis): `http://localhost:8080/health/ready`

## Deployment

The CI workflow restores, builds, and tests every push and pull request. The CD workflow deploys `main` over SSH using Docker Compose. Configure these GitHub secrets before enabling server deployment: `SERVER_HOST`, `SERVER_PORT` (optional), `SERVER_USER`, `SERVER_SSH_KEY`, and `DEPLOY_PATH` (optional). On the VPS create `.env.production` beside `docker-compose.yml`; it must contain `ASPNETCORE_ENVIRONMENT=Production` and production values such as `POSTGRES_PASSWORD`, `GEMINI_API_KEY`, and a strong `JWT_SECRET_KEY`.
