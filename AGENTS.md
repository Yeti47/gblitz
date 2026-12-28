# Agent Instructions

Baseline rules for AI coding agents working in this repository.

Sections 1–7 are mandatory for every repository. Sections 8–10 describe how code is written in this one.

---

## 1. Secrets in Agent Context

- **Never read `.env` files or `.env.*` variants** — not to debug configuration, verify a value, or confirm a variable name. Ask the user for the specific non-secret value instead. This covers `.env.local`, `.env.development`, `.env.production`, and every other real environment file, with no exceptions.
- The only exception is committed documentation examples — `.env.example`, `.env.<env>.example` (e.g. `.env.production.example`), and `example.env`. These hold placeholder values, not real credentials, and are safe to read. If one appears to contain a live credential instead of a placeholder, stop and tell the user.
- Never echo, quote, or summarize secret material (API keys, tokens, passwords, connection strings, private keys) into chat, commit messages, PR bodies, issues, or logs. Refer to a secret by name and location only.
- If a secret is exposed in chat — pasted by the user, printed by a tool, or leaked by your own action — stop the current task, tell the user exactly what was exposed and where, and recommend rotating it immediately. Do not repeat the value in your warning.
- Treat `secrets/`, key material, token files, and local auth files as sensitive. Reading them requires explicit user approval for that specific file.

---

## 2. Branching, Commits, and Documentation

### Branches

- Implement features on a feature branch, e.g. `feature/create-document-endpoint`.
- Implement bug fixes on a bug branch, e.g. `bug/fix-unresponsive-login-form`.
- If the project uses an issue tracker, prefix the branch description with the issue ID: `<type>/<issue-id>_<description>`, e.g. `feature/36836_create-order-endpoints` or `bug/41207_fix-unresponsive-login-form`. Use the ID exactly as the tracker exposes it — never invent one, and ask if the issue is not identifiable.
- The user may explicitly override these rules, e.g. to prototype on `main` or iterate on an experimental branch. An override covers only the work the user named — never treat one approval as a standing policy.

### Commits and pushes

- Never commit or push without the user's approval for that specific action.
- Blanket approvals ("commit as you go for this task") are valid only when the user states them. Never infer standing permission from an earlier one-off approval, from the task description, or from the absence of an objection.
- Before committing, run the relevant formatters, linters, and secret scan (see [§4](#4-secrets-handling)).

### Documentation

- Before committing, check whether documentation still matches the implementation. Fix discrepancies that fall within scope; tell the user before making substantial documentation changes.
- Update related documentation whenever behavior, structure, or conventions change.
- In Markdown docs, use embedded Mermaid diagrams to visualize design decisions, data flow, and structure when a diagram conveys them more clearly than prose:

  ````markdown
  ```mermaid
  flowchart LR
    Client -->|POST /orders| PlaceOrder
    PlaceOrder --> OrderService
    OrderService --> Db[(Database)]
  ```
  ````

---

## 3. Dependency Pinning

All external dependencies must be pinned to an **immutable, content-addressed identifier**. Tags, version ranges, and `latest` are forbidden.

| Ecosystem | Required pin |
| --- | --- |
| Docker images / Compose / Kubernetes | `@sha256:<digest>` |
| GitHub Actions | `@<commit-sha> # vX` |
| Git-sourced packages (npm, NuGet, pip, Go) | `#<commit-sha>` |
| npm / pnpm / yarn | Exact version + committed lockfile |
| NuGet | Exact version + `packages.lock.json` |
| pip | `==` + `--hash=sha256:<hash>` |

### Docker images
```dockerfile
# WRONG
FROM node:20
FROM alpine:latest
FROM mcr.microsoft.com/dotnet/aspnet:9.0

# CORRECT — pin to digest
FROM node@sha256:<digest>
FROM alpine@sha256:<digest>
FROM mcr.microsoft.com/dotnet/aspnet@sha256:<digest>
```
To get a digest: `docker pull <image>:<tag>` then `docker inspect --format='{{index .RepoDigests 0}}' <image>:<tag>`

### Docker Compose / Kubernetes
Same rule. Never use `image: mongo:7`, always `image: mongo@sha256:<digest>`.

### GitHub Actions
```yaml
# WRONG
uses: actions/checkout@v4
uses: actions/setup-node@v4

# CORRECT — pin to commit SHA, tag in comment for readability
uses: actions/checkout@<sha> # v4
uses: actions/setup-node@<sha> # v4
```
To get the SHA: `gh api /repos/<owner>/<repo>/git/ref/tags/<tag> --jq .object.sha`  
If the tag is annotated, dereference: `gh api /repos/<owner>/<repo>/git/tags/<sha> --jq .object.sha`

### npm / pnpm / yarn
```json
// WRONG — ranges are mutable
"express": "^4.18.0"

// CORRECT — exact versions + lockfile committed
"express": "4.18.2"
```
Always commit `package-lock.json` / `pnpm-lock.yaml` / `yarn.lock`. Never run installs without `--frozen-lockfile` / `npm ci` in CI.

### NuGet
```xml
<!-- WRONG -->
<PackageReference Include="Newtonsoft.Json" Version="13.*" />

<!-- CORRECT — exact version + lock file -->
<PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
```
Enable lock files in `Directory.Build.props`:
```xml
<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
```
Use `--locked-mode` in CI and Dockerfiles. Commit all `packages.lock.json` files.

### Python (pip)
```txt
# WRONG
requests>=2.28

# CORRECT — exact version + hash pinning
requests==2.31.0 --hash=sha256:<hash>
```
Generate with `pip-compile --generate-hashes`.

### Git and other source dependencies
Pin Git-sourced dependencies to a full commit SHA, never a branch or tag. Applies to `git+https://…#<sha>` in npm/pip, `RepositoryUrl`-style NuGet references, and `go get <module>@<sha>`.

---

## 4. Secrets Handling

- **Never** hardcode secrets, tokens, passwords, or API keys in source files, Dockerfiles, or CI config.
- **Never** pass secrets as environment variables when a secrets manager or mounted secret file is available (e.g. Docker secrets, Kubernetes secrets mounted as files).
- **Never** log secrets. Treat any header named `Authorization`, `X-*-Secret`, `X-*-Key`, `X-*-Token`, or `Password` as sensitive — mask or omit from logs.
- Secrets that change independently of code (e.g. SMTP credentials, API keys) must be stored outside the repository and injected at runtime. Rotating them must **not** require a code change or pipeline trigger.
- CI/CD secrets (e.g. GitHub Actions secrets) should be **scoped as narrowly as possible** and reviewed when pipeline steps change. Delete any secret that is no longer referenced.

### Secret scanning with gitleaks

Every project must have gitleaks enabled. Never skip or `--no-verify` past it, and never commit with `SKIP=gitleaks`.

- Local scan of staged changes: `gitleaks git --pre-commit --redact --staged --verbose`
- Local scan of history: `gitleaks git --redact --verbose`
- Local scan of a directory (no Git): `gitleaks dir --redact --verbose`

Always pass `--redact` so detected values are not printed into terminal output, logs, or agent transcripts.

`.pre-commit-config.yaml`, pinned to a commit SHA per [§3](#3-dependency-pinning):

```yaml
repos:
  - repo: https://github.com/gitleaks/gitleaks
    rev: 83d9cd684c87d95d656c1458ef04895a7f1cbd8e # v8.30.1
    hooks:
      - id: gitleaks
```

CI workflow — least-privilege, with the action pinned to a commit SHA:

```yaml
name: gitleaks

on:
  pull_request:
  push:
  workflow_dispatch:

permissions:
  contents: read

jobs:
  scan:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@d23441a48e516b6c34aea4fa41551a30e30af803 # v6
        with:
          fetch-depth: 0
      - uses: gitleaks/gitleaks-action@e0c47f4f8be36e29cdc102c57e68cb5cbf0e8d1e # v3
        env:
          GITHUB_TOKEN: ${{ secrets.GITHUB_TOKEN }}
          # Required only when scanning repositories owned by an organization.
          GITLEAKS_LICENSE: ${{ secrets.GITLEAKS_LICENSE }}
```

A detected secret is not resolved by deleting it in a later commit — it stays in history. Rotate the credential, then decide with the user whether to rewrite history.

---

## 5. CI/CD Pipeline Hardening

- Set **least-privilege permissions** on every workflow. Declare `permissions:` explicitly; default to `contents: read` and add only what each job actually needs.
- Do not use `runs-on: self-hosted` unless the runner is hardened and isolated.
- Never use `pull_request_target` without careful review — it runs with write permissions against external PRs.
- Avoid `workflow_dispatch` inputs that are interpolated directly into shell commands (injection risk).
- Do not `curl | bash` or pipe remote content into a shell in any pipeline step.

---

## 6. Container & Infrastructure Security

- Containers must run as a **non-root user**. Create a dedicated user in the Dockerfile; use `USER` before `CMD`/`ENTRYPOINT`.
- Do not bind container ports to `0.0.0.0` unless the port must be publicly reachable. Prefer `127.0.0.1:<host>:<container>`.
- Do not mount the Docker socket (`/var/run/docker.sock`) into containers unless absolutely required.
- Cron jobs and scheduled tasks must run as the **least-privileged user** that can perform the operation — never as `root`.
- Use multi-stage Docker builds to keep build tooling out of final images.

---

## 7. Updating Pinned Dependencies

When a dependency must be updated:
1. Obtain the new immutable identifier (digest/SHA/exact version).
2. Update the pin.
3. Regenerate lockfiles if applicable.
4. Commit pin + lockfile together in the same change.

Do **not** bump a pin without verifying the new version/digest against the official release (check release notes, compare digests from the official registry or package index).

---

## 8. Coding Conventions — General

### Design

- **Keep it simple, yet extensible.** Solve the problem at hand in a way that is easy to change later. Don't build for requirements nobody has stated.
- **SOLID is a guide, not a goal.** Apply it where it makes code easier to change or test. When the "academically correct" design needs more code, indirection, or explanation than the problem deserves, choose the simpler one.
- An abstraction needs a concrete reason *today*: a second implementation, a test seam, or a boundary to something external (OS, GPU, network, file system). "We might need it" is not a reason.
- Prefer a little duplication over the wrong abstraction. Extract when the third use shows what the common part really is.
- Before adding a pattern, layer, or dependency, name the problem it solves here. If you can't, leave it out.

### Structure

- Organize by **feature**, never by technical role at the top level. Everything a feature needs lives together, so it can be understood, changed, or deleted in one place.
- Technical folders (`Services/`, `Api/`, `Shaders/`) are allowed only at the **lowest level**, inside a feature, and only once there are enough files to justify them. A feature with five files stays flat.
- Name nested folders after domain concepts (`Races/Laps/`) rather than kinds of classes (`Races/Managers/`).
- Shared technical foundations go into `CrossCutting/`, itself split by concern. Move something there when a second feature needs it, not in anticipation.
- Features may use `CrossCutting/`; `CrossCutting/` never references a feature.

### Code

- Prefer empty strings and empty collections over `null` for missing values where appropriate.
- Prefer immutability: return new instances instead of mutating shared state.
- Fail early and loudly: validate at the boundary, and throw with a message that says what was wrong and, if possible, how to fix it.
- Comments explain **why**: constraints, trade-offs, surprising behavior, where a magic number comes from. Don't restate what the code says.
- Keep the number of injected dependencies per class (services, handlers, components) small. Many dependencies signal a class with too many responsibilities:

  | Injected dependencies | Rating | Action |
  | --- | --- | --- |
  | up to 4 | 🟢 Green | Fine. |
  | 5 | 🟡 Yellow | Consider a refactor. |
  | 6, the sixth being framework infrastructure (`ILogger`) | 🟠 Orange | Refactor unless there's a good reason not to. |
  | 6 otherwise, or more than 6 | 🔴 Red | Refactor. |

  Refactor by splitting responsibilities into focused components, or by grouping dependencies that are always used together behind one domain-focused abstraction, never by bundling unrelated dependencies into a parameter object or by resolving them from the service provider.

---

## 9. Coding Conventions — C# / .NET

### Project setup

- Shared settings live in `Directory.Build.props`: nullable reference types, implicit usings, `TreatWarningsAsErrors`, and `GenerateDocumentationFile` enabled.
- Package versions live in `Directory.Packages.props` (central package management); the SDK is pinned in `global.json`. See [§3](#3-dependency-pinning).
- Use the `.slnx` solution format, with code in `src/` and tests in `tests/`.
- Format with CSharpier before committing: `dotnet csharpier format .` (a local tool; run `dotnet tool restore` once).
- Start with one project. Split when there is a real boundary to enforce, such as code that must not depend on the GPU.

### Types

- Classes are `sealed` by default. Unseal only for a designed extension point.
- Prefer composition over inheritance.
- Use immutable `sealed record`s for data-only contracts, and `readonly record struct` for small values.
- Small records use positional syntax. Larger ones declare explicit `init`-only properties, with `required` where a value must be supplied.
- Use `internal` for a component's implementation details, `public` for what other features consume.
- Avoid static helper classes. Put logic into domain-focused components or onto the type that owns the data. Pure, stateless functions (math, parsing) and `<Feature>Module` classes are fine as statics.

### Interfaces and dependency injection

- Depend on interfaces at **seams**: between features, and around anything external or worth faking in a test. An implementation detail used by a single class needs no interface.
- When an interface has a single implementation, keep both in one file, named after the implementation. Give the interface its own file once there are several.
- Small records and enums that exist only for one type may live in that type's file.
- Use constructor injection only. Prefer primary constructors for plain dependency capture; write a regular constructor with `_camelCase` readonly fields when it has work to do (validation, derived values, resource creation).
- Each feature registers itself through a `<Feature>Module.cs`: a static class with an `Add<Feature>` extension method. `Program.cs` stays a short, readable composition root.
- Use the Options pattern (`IOptions`) for external configuration, not for settings that users manage at runtime.
- Inject `ILogger<T>` into services that log. Use structured message templates, never string interpolation.

### Style

- File-scoped namespaces that match the folder; `using` directives at the top, outside the namespace.
- `var` wherever the compiler allows it.
- Always use braces, even for single-line bodies. Use guard clauses and early returns instead of deep nesting.
- Expression bodies for members that are a single expression.
- Modern syntax where it helps readability: collection expressions (`[]`), pattern matching (`is null`, `is not null`, `is { } value`), switch expressions, target-typed `new()`.
- Named constants instead of magic numbers, with a comment on where the value comes from.
- No `#region`. If a file seems to need one, it probably holds more than one type's worth of work.
- XML doc comments on public members: one or two sentences about purpose and contract. Use `<inheritdoc />` on implementations.

### Async, time, and errors

- Asynchronous methods end in `Async` and accept a `CancellationToken`, which is passed on.
- Take time from `TimeProvider`, not `DateTime.Now`, wherever behavior depends on it.
- Throw exceptions for failures; no `Result<T>` wrappers. Add a custom exception type only if a caller handles it differently.

### Tests

- xUnit, in a project that mirrors the folder structure of the code under test.
- Name tests `Subject_ExpectedBehavior` or `Subject_Condition_ExpectedBehavior`.
- Write small hand-written fakes (`FakeClock`) instead of using a mocking library.
- Test behavior through the public surface. Don't add interfaces or widen visibility only for a test; `InternalsVisibleTo` is fine.
- Tests needing something external (GPU, display, tools) carry `[Trait("Category", "Integration")]`, so the rest run anywhere.

---

## 10. Coding Conventions — Game

G-Blitz is a desktop game built directly on SDL3, without a game engine. In user-visible text the name is "G-Blitz"; in code it is `GBlitz`.

### Structure

```text
/src/GBlitz.Simulation/                 # the rules: tracks, gliders, races (no SDL, no packages)
/src/GBlitz/Program.cs
/src/GBlitz/CrossCutting/Platform/      # SDL: window, GPU device, input, frame targets
/src/GBlitz/CrossCutting/Rendering/     # materials, lighting, shaders, scene drawing
/src/GBlitz/CrossCutting/Models/        # GLB loading, generated meshes, light shapes
/src/GBlitz/CrossCutting/Audio/         # music, sound effects, announcer
/src/GBlitz/Features/Game/              # the way from screen to screen
/src/GBlitz/Features/GliderSelection/   # choosing and tuning, before a race
/src/GBlitz/Features/TrackSelection/    # choosing a track, between the glider and the race
/src/GBlitz/Features/Race/              # one folder per feature
/src/GBlitz/Features/Race/RaceModule.cs
/src/GBlitz/Features/Gliders/           # the gliders to choose from
/src/GBlitz/Features/Tracks/            # what the tracks look like, with one folder per world
/src/GBlitz/Features/Factions/          # who the gliders race for, and their homes
/src/GBlitz/Features/Showroom/
/tests/GBlitz.Tests/                    # mirrors src/GBlitz
/tests/GBlitz.Simulation.Tests/         # mirrors src/GBlitz.Simulation
/assets/                                # game assets and the sources that generate them
/release/                               # packaging, and what players find next to the game
```

### Simulation and rendering

- Game rules and physics never reference SDL, the GPU, or the wall clock. They are plain C#, advance in fixed time steps, and give the same result for the same input. Tests, ghosts, and replays depend on that.
- Rendering reads simulation state and never changes it. It interpolates between steps, so the frame rate doesn't affect gameplay.

### Track design

- Plan for about 20 racers on a track. A glider is 4.4 m wide for collisions, and tracks are 26 m wide by default.
- Leave room for at least two gliders (10 m or more) to get past obstacles, unless the spot is meant as a chokepoint.

### Frame loop

- Code that runs every frame doesn't allocate on the managed heap: no LINQ, capturing lambdas, string formatting, or boxing. Reuse buffers; prefer `Span<T>` and structs.
- Everywhere else, readability beats micro-optimization. Measure before optimizing, and state the numbers.
- Resolve services at startup, never during a frame.

### Native code

- Keep `unsafe` code and raw SDL calls inside `CrossCutting/`. Features work with managed types.
- Whoever creates a native resource owns it and releases it in `Dispose`.
- Check every SDL call that can fail, and include `SDL_GetError()` in the exception.

### Conventions

- Metres, seconds, and radians. Right-handed, +Y up, and +Z forward, matching glTF.
- Use `System.Numerics` for vectors and matrices.
- Lay out the HUD for 1920 × 1080 units, and place things relative to the edges or the middle of the canvas: a wide window
  makes it wider, and a narrow one higher.
