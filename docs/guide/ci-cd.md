# CI/CD

Four GitHub Actions workflows in `.github/workflows/` and a Dependabot configuration. Nothing needs a secret: the
workflows use the `GITHUB_TOKEN` GitHub provides.

| Workflow | Runs on | What it does |
| -------- | ------- | ------------ |
| `ci.yml` | push to `main`, every pull request, manual | `api`: format check, build (warnings are errors), all tests with Testcontainers PostgreSQL. `web`: lint, typecheck, test, build, Prettier, hook tests. `contract`: the generated client matches the API. `e2e`: builds both images, starts the Compose stack, runs Playwright. `images`: on `main`, pushes both images to GHCR when `BRIDLE_PUBLISH_IMAGES` is `true` |
| `security.yml` | push to `main`, pull requests, weekly, manual | gitleaks over the whole git history |
| `cleanup.yml` | a pull request closes, weekly, manual | deletes that pull request's caches; keeps the newest 20 versions of each image |
| `template.yml` | the template repository only | packs the template, generates a project, builds and tests it (not copied into generated projects) |

## Turning it on

New repositories have Actions enabled. If it was turned off (as in the template's own repository, to save minutes):

- **Settings → Actions → General → Actions permissions → Allow all actions and reusable workflows**, or
- `gh api -X PUT repos/<owner>/<repo>/actions/permissions -F enabled=true`

Then:

1. **Workflow permissions** (Settings → Actions → General): "Read repository contents and packages permissions" is
   enough; the `images` and `cleanup` jobs ask for `packages: write` themselves.
2. **Push to `main`** or open a pull request. `ci` and `security` start on their own.
3. **Images** are published only when the repository variable `BRIDLE_PUBLISH_IMAGES` is `true` (Settings →
   Secrets and variables → Actions → Variables). They then appear under the repository's Packages as `ghcr.io/<owner>/<name>-api` and `<name>-admin`, tagged
   with the commit SHA and `latest`. They are private by default; change the visibility in each package's settings
   if a server should pull them without logging in.
4. **Branch protection** (Settings → Branches): require `api`, `web`, `contract` and `gitleaks` before merging.

## Running on your own machines

Every job reads its runner from the repository variable `BRIDLE_RUNNER` (Settings → Secrets and variables →
Actions → Variables). Unset means `ubuntu-latest`. To use self-hosted runners, set it to a JSON label list:

```
["self-hosted","linux"]
```

A self-hosted runner needs Linux, Docker (for Testcontainers, the image builds and the Compose stack) and outbound
internet access. .NET, Node and pnpm are installed by the workflow steps on each run.

## Saving minutes

- **Run only on demand:** replace a workflow's `on:` block with `on: workflow_dispatch:` and start it from the
  Actions tab (`gh workflow run ci.yml`).
- **Drop the heavy jobs:** `e2e` builds two images and starts the whole stack on every push. Remove it from
  `ci.yml` (and from `images.needs`) if the integration tests are enough for you (`docs/guide/first-steps.md`).
- **Disable one workflow** without touching the file: `gh workflow disable ci.yml` (and `enable` to undo).
- **Turn everything off:** `gh api -X PUT repos/<owner>/<repo>/actions/permissions -F enabled=false`.
  Workflow files stay; nothing runs until it is turned back on.
- **Delete old runs:** `gh run list --limit 100 --json databaseId --jq '.[].databaseId' | xargs -n1 gh run delete`.

## Dependabot

`.github/dependabot.yml` checks NuGet, npm, the actions and the Docker base images monthly and opens one pull
request (and one branch) per update group. Each pull request runs `ci`.

- Major versions (.NET 11, the next Node, a new base image line) are ignored, so it stays on the current LTS
  lines. To have them proposed, remove the `version-update:semver-major` rule from that ecosystem.
- Closing a Dependabot pull request tells it not to propose that version again; its branch is deleted with it.
- To stop it entirely, delete `.github/dependabot.yml`. Then update the SHA-pinned actions and the packages by hand.

## Deploying

The pipeline stops at published images; where they run is up to you. The images are built for a deploy that:

1. pulls `<name>-api:<sha>` and `<name>-admin:<sha>`;
2. backs up the database, then runs `docker run <name>-api:<sha> migrate` once (`docs/guide/migration-safety.md`);
3. starts the new API and panel, and waits for `GET /health/ready`;
4. keeps the previous tag, so rolling back is starting the old SHA again.

`deploy/docker-compose.yml` shows the same order with `depends_on`. Put production values in the environment of
the host (or your platform's secret store), never in the repository.
