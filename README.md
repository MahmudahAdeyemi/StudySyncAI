# StudySync AI

**An AI academic planning and assessment assistant for university students.**

Students often know *when* their exams are but not *what* to study each day, or whether they actually understood what they studied. StudySync AI connects the two:

```
PLAN  →  STUDY  →  ASSESS  →  ADAPT
 ↑                               │
 └───────────────────────────────┘
```

1. **Plan:** chat with the assistant about your exams and paste your course outlines. It builds a day-by-day study plan where every session names real topics from your outline.
2. **Study:** work through the sessions in the plan.
3. **Assess:** take a quiz on any session (10–50 questions). Every question is tagged with the outline topic it tests, and you get a score per topic.
4. **Adapt:** topics where you score below 60% appear in a **Topics to revise** panel. One click asks the assistant to rework your plan with extra sessions on those topics.

Built by Adeyemi Mahmudah, University of Lagos. First built for the Claude Builder Club (UNILAG) hackathon in April 2026. Works for students at any institution.

## Screenshots

| Study plan built from course outlines | Quiz results scored by topic | Weak topics feed back into the plan |
|---|---|---|
| ![Study plan](docs/screenshots/study-plan.png) | ![Quiz results](docs/screenshots/quiz-results.png) | ![Topics to revise](docs/screenshots/topics-to-revise.png) |

## Features

- **Conversational setup:** exam dates are picked up from chat (`CSC301 on Jan 15`); outlines are saved when the first line names the course (`CSC 305 outline:`).
- **Personalised study plans:** prioritises exams that are closer, uses your outline topics, and asks for an outline instead of inventing vague tasks.
- **Outline-based quizzes:** multiple choice, 10–50 questions, minimum 10. Correct answers are never sent to the browser before you submit.
- **Topic-level scoring:** each answer is stored, so performance is tracked per topic across your 10 most recent quizzes.
- **Adaptive replanning:** weak topics are included in the planning prompt, and the plan adds targeted revision sessions.
- **Progress tracking:** passing a session's quiz (60%+) marks it done.
- **No sign-up needed:** start as a guest; a returning guest is recognised by an ID stored in the browser.
- **Optional accounts:** create an account at any time to keep your data and use it on other devices. Everything done as a guest moves into the account.
- **Any institution:** students enter their institution, and plans and quizzes are tailored to it.

## How it works

```
Browser (HTML/CSS/JS)
   │  fetch
   ▼
ASP.NET Core Web API ── Controllers → Services → Repositories → EF Core → PostgreSQL
   │
   └── IAIService ──► ClaudeService  (Claude Messages API)
                  └─► GeminiService  (Google Gemini API)
```

The AI provider sits behind one interface, `IAIService`, so the rest of the app doesn't know which model it is talking to. The provider is chosen in `appsettings.json`.

**Tech stack:** C# / ASP.NET Core 9 Web API, PostgreSQL with Entity Framework Core, vanilla HTML/CSS/JavaScript, Swagger.

## Running it locally

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL running locally
- EF Core tools: `dotnet tool install --global dotnet-ef`
- An API key for Claude ([Claude Console](https://platform.claude.com/)) or Gemini

### 1. Database

The default connection string in `StudySyncAI/appsettings.json` is:

```
Host=localhost;Port=5432;Database=StudentSyncAI;Username=postgres;Password=postgres
```

Change it if your PostgreSQL setup is different, then create the tables:

```bash
dotnet ef database update --project StudySyncAI
```

### 2. AI provider and key

Keys are stored with .NET User Secrets, never in `appsettings.json`.

**Claude:**

```bash
dotnet user-secrets set "Claude:ApiKey" "YOUR_KEY" --project StudySyncAI
```

and set `"AI": { "Provider": "Claude" }` in `StudySyncAI/appsettings.json`. The model is set in `Claude:Model` (default `claude-sonnet-5-5`).

**Gemini:**

```bash
dotnet user-secrets set "Gemini:ApiKey" "YOUR_KEY" --project StudySyncAI
```

and set `"AI": { "Provider": "Gemini" }`.

### 3. Login token key

Accounts use signed login tokens (JWT). Generate a random signing key once:

```bash
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)" --project StudySyncAI
```

The app won't start without it, and tells you this command if it's missing.

### 4. Run

```bash
dotnet run --project StudySyncAI
```

The log shows which AI provider is in use. Then open:

- **App:** http://localhost:5073
- **API docs (Swagger):** http://localhost:5073/swagger

## API overview

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `/api/auth/register` | Turn the current guest profile into an account (keeps its data) |
| POST | `/api/auth/login` | Log in; returns a token to send as `Authorization: Bearer …` |
| GET | `/api/user/{userId}?name=&institution=` | Get or create a student |
| POST | `/api/assistant` | Send a chat message; may save exams, outlines and a plan |
| GET | `/api/conversation/{userId}` | Chat history |
| GET | `/api/exam/{userId}` | Exams (with `hasOutline`) |
| POST | `/api/exam` | Add exams manually |
| DELETE | `/api/exam/{examId}?userId=` | Remove an exam |
| GET | `/api/studyplan/{userId}` | Latest study plan |
| GET | `/api/studyplan/{userId}/history` | Past plans |
| POST | `/api/quiz/generate` | Generate a quiz (answers withheld) |
| POST | `/api/quiz/submit` | Submit answers; returns score, answers and per-topic results |
| GET | `/api/quiz/{userId}/topics` | Topic accuracy across recent quizzes (`isWeak` below 60%) |
| GET | `/api/planprogress/{userId}` | Completed sessions |
| POST | `/api/planprogress/mark` | Mark a session done or not done |

**Access rule:** guest profiles work without a token. Once a profile has an account, every endpoint for that `userId` requires that account's token, enforced in one place (`Filters/UserAccessFilter.cs`). Passwords are stored only as salted hashes (ASP.NET Core `PasswordHasher`), and login/register are rate-limited to 10 attempts per minute per IP address.

## Project history

**Hackathon version (April 2026)**, tagged [`hackathon-version`](../../tree/hackathon-version): conversational exam and outline collection, AI study plans, quiz generation with a chosen question count, progress tracking. Ran on Gemini.

**Since the hackathon (December 2026):**

- Security fixes: quiz answers no longer sent before submission, quiz ownership checks, no resubmission, API keys moved to User Secrets
- Bug fixes: exam year rollover, time zone date shift, outline detection, intent detection, plan JSON extraction, user name saving
- Weak-topic tracking and adaptive replanning (the Assess → Adapt half of the loop)
- Better quiz and plan quality: subject-matter questions only, concrete plan tasks
- Claude integration behind the `IAIService` interface
- Frontend served by the API at http://localhost:5073
- Institution field instead of assuming UNILAG
- Optional accounts (register/login) while keeping guest mode

## Roadmap

- Deploy a hosted demo
- Password reset by email
- Merge guest data when logging in on a device that already has some
- Require a minimum number of questions before a topic is marked weak
- Rescheduling missed sessions from the plan view
- Spaced repetition for weak topics
- Tests for the services
