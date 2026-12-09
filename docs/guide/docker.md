# Docker

The whole stack runs from one command. This page explains what starts, how to configure it, and what to do when
it does not come up. If you hit a problem this page does not cover, please open an issue with the output of
`docker compose ps` and `docker compose logs`.

## What you need

- Docker Engine 24+ with Compose v2.20+ (Docker Desktop on Windows and macOS). Check with `docker compose version`;
  the root `compose.yaml` uses `include`, which older Compose versions do not understand.
- About 3 GB of free disk for the build images, and port 8080 free on the host.

## Run it

From the repository root:

```bash
docker compose up --build
```

The first build takes a few minutes (it restores NuGet and npm packages inside the images); later builds reuse the
cached layers. When the logs settle, open http://localhost:8080 and sign in with `admin@example.com` /
`ChangeMe123!`.

Add `-d` to run in the background, then `docker compose logs -f api` to follow one service.

## What starts

| Service | Image | Role | Reachable from the host |
| ------- | ----- | ---- | ----------------------- |
| `postgres` | `postgres:17-alpine` | the database, data in the `postgres-data` volume | no |
| `redis` | `redis:7-alpine` | shared cache (no persistence) | no |
| `migrate` | the API image, command `migrate` | applies migrations, seeds the administrator, exits | no |
| `api` | built from `deploy/api.Dockerfile` | the API on port 8080 inside the network | no |
| `admin` | built from `deploy/admin.Dockerfile` | nginx serving the panel and proxying `/api` to `api` | **yes**, `ADMIN_PORT` (8080) |

They start in order: PostgreSQL healthy → `migrate` finishes successfully → `api` healthy (`/health`) → `admin`.
If `migrate` fails, the API never starts, which is the point: a half-migrated database never serves traffic.

## Configure it

Compose reads `deploy/.env`, next to `deploy/docker-compose.yml` (also when you start it from the root through
`compose.yaml`). Without it, the development values below are used:

```bash
cp deploy/.env.example deploy/.env    # then edit
```

| Variable | Default | Used for |
| -------- | ------- | -------- |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | `bridle`, `bridle`, `bridle-dev-password` | the database and the API's connection string |
| `JWT_SIGNING_KEY` | a development key | signing access tokens; at least 32 characters (`openssl rand -base64 48`) |
| `BOOTSTRAP_ADMIN_EMAIL`, `BOOTSTRAP_ADMIN_PASSWORD` | `admin@example.com`, `ChangeMe123!` | the first administrator, created only while no user exists |
| `ADMIN_PORT` | `8080` | the host port of the panel |
| `BRIDLE_TAG` | `local` | the image tag to build or run |

Changing the bootstrap values after the first start has no effect: the administrator already exists. Reset the
database (below) to apply them.

## Only the database, for development from source

```bash
docker compose -f deploy/docker-compose.yml -f deploy/docker-compose.dev.yml up -d postgres redis
```

publishes PostgreSQL on `127.0.0.1:5432` and Redis on `127.0.0.1:6379`, which is what `appsettings.Development.json`
expects. Then `dotnet run --project apps/api/src/Bridle.Api` and `pnpm dev` (see the README).

## Build or run the images on their own

```bash
docker build -f deploy/api.Dockerfile -t bridle-api --build-arg GIT_SHA=$(git rev-parse HEAD) .
docker build -f deploy/admin.Dockerfile -t bridle-admin .
docker run --rm -e ConnectionStrings__Database="Host=...;Database=...;Username=...;Password=..." bridle-api migrate
```

Both build from the repository root. The API image runs as a non-root user on port 8080; `GET /version` reports the
`GIT_SHA` it was built with.

## Common problems

| Symptom | Cause and fix |
| ------- | ------------- |
| `include` is not allowed / unknown key | Compose is older than v2.20. Update Docker, or run `docker compose -f deploy/docker-compose.yml up --build`. |
| `port is already allocated` on 8080 | Something else uses the port. Set `ADMIN_PORT=8081` in `deploy/.env`. |
| Port 5432 in use (dev override only) | A local PostgreSQL is running. Stop it, or change the published port in `deploy/docker-compose.dev.yml` and the connection string in `appsettings.Development.json`. |
| `migrate` exits with an error | Read `docker compose logs migrate`. Usually a wrong `POSTGRES_*` value after the volume was created with other credentials: reset the database. |
| `api` stays unhealthy | `docker compose logs api`. A `Jwt:SigningKey` error means `JWT_SIGNING_KEY` is shorter than 32 characters. |
| Sign-in fails with the default password | The administrator was created earlier with other values; reset the database. |
| The panel loads but every call fails | Open http://localhost:8080/api/auth/me: a 401 envelope means the proxy and API work. A 502 means the API container is down. |
| The build fails restoring packages | The images restore from nuget.org and npm; check network or proxy settings for Docker. |

## Stop, reset, clean up

```bash
docker compose down            # stop, keep the data
docker compose down -v         # stop and delete the database volume (all data)
docker image prune             # remove dangling build layers
```

`down -v` deletes every note and user; there is no undo. The agent hooks block it for agents; run it yourself.
