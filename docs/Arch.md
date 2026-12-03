# Arch.md — Focus Flow architecture

## 1. Overview

Focus Flow is a web app: a static HTML/CSS/JavaScript front end served by an ASP.NET Core application, talking to a REST API and SignalR hubs, backed by SQL Server. Back end follows **N-tier: DAL → BLL → PL**.

```
Browser (HTML/CSS/JS ES modules, Chart.js, SignalR JS client)
   │  HTTPS  REST (JSON)           │  WebSocket (SignalR)
   ▼                               ▼
PL  FocusFlow.PL    Controllers, Hubs, Middleware, wwwroot (front end), DI setup
   │ calls
BLL FocusFlow.BLL   Services, DTOs, validators, business rules, mappers, email service
   │ calls
DAL FocusFlow.DAL   EF Core DbContext, Entities, Repositories, UnitOfWork, Migrations
   ▼
SQL Server (FocusFlowDb)         File storage: /uploads on disk (Library, profile pictures)
```

Dependency rule: **PL → BLL → DAL**. PL never touches DAL or DbContext. BLL never references ASP.NET (no HttpContext). DAL knows nothing above it. Entities live in DAL; BLL exposes DTOs only; controllers never return entities.

## 2. Technology

| Concern | Choice |
|---|---|
| Runtime | .NET 11, ASP.NET Core Web API (controllers) |
| ORM | EF Core 11 + SQL Server provider, code-first, migrations (must match `Database.md`) |
| Auth | ASP.NET Core cookie authentication (14-day sliding HttpOnly cookie; Secure in production, SameSite=Lax); password hashing with `PasswordHasher<User>` (PBKDF2) |
| Real time | SignalR (`SessionHub`, `TeamHub`) |
| Email | MailKit over SMTP, settings in `appsettings.json` (dev: smtp4dev or Mailtrap) |
| Mapping | Manual mappers (static classes) or AutoMapper. Choose manual. |
| Validation | FluentValidation in BLL, or data annotations on DTOs |
| Front end | Vanilla HTML, CSS, JS (ES modules). Chart.js from CDN for charts. No framework. |
| Logging | `ILogger` + Serilog console/file |
| Tests | xUnit for BLL (ranking, ownership transfer, timer math, goal progress) |

## 3. Solution layout

```
FocusFlow.sln
├─ FocusFlow.DAL
│  ├─ Entities/           User, UserToken, TaskItem, Goal, LibraryItem, Team, TeamMember,
│  │                      TeamInvitation, TeamTask, TeamMessage, FocusSession, SessionParticipant,
│  │                      SessionTask, Notification
│  ├─ Data/               AppDbContext.cs (Fluent API config, indexes, constraints from Database.md)
│  ├─ Repositories/       IGenericRepository<T>, GenericRepository<T>, plus specific repos
│  │                      (IUserRepository, ITaskRepository, ITeamRepository, ISessionRepository, ...)
│  ├─ UnitOfWork/         IUnitOfWork, UnitOfWork (SaveChangesAsync, BeginTransactionAsync)
│  └─ Migrations/
├─ FocusFlow.BLL
│  ├─ DTOs/               Auth, Tasks, Goals, Dashboard, Teams, Sessions, Leaderboard, Library, Profile, Notifications
│  ├─ Interfaces/         IAuthService, ITaskService, IGoalService, IDashboardService, ITeamService,
│  │                      ISessionService, ILeaderboardService, ILibraryService, IProfileService,
│  │                      INotificationService, IEmailService, IFileStorage, ITokenService, IClock
│  ├─ Services/           implementations
│  ├─ Validators/
│  ├─ Mappers/
│  └─ Exceptions/         NotFoundException, ForbiddenException, ValidationException, ConflictException
└─ FocusFlow.PL
   ├─ Controllers/        AuthController, TasksController, GoalsController, DashboardController,
   │                      TeamsController, SessionsController, LibraryController, ProfileController,
   │                      NotificationsController
   ├─ Hubs/               SessionHub, TeamHub
   ├─ Middleware/         ExceptionHandlingMiddleware (maps BLL exceptions to HTTP codes)
   ├─ Extensions/         ServiceCollectionExtensions (DI), cookie authentication setup
   ├─ wwwroot/            front end (see Design.md for pages)
   │  ├─ index.html (splash) verify.html forgot-password.html reset-password.html
   │  ├─ dashboard.html tasks.html focus.html teams.html team-room.html session-room.html library.html profile.html
   │  ├─ css/   tokens.css base.css components.css pages.css
   │  └─ js/    api.js auth.js nav.js ui.js (toasts, modals), pages/*.js, realtime.js
   ├─ uploads/            runtime files (git-ignored)
   └─ Program.cs, appsettings.json
```

## 4. Cross-cutting design

### 4.1 Authentication and authorization
- `POST /api/auth/login` issues an HttpOnly cookie with user ID, email, name, and role claims. `GET /api/auth/me` returns the current user; `POST /api/auth/logout` clears the cookie.
- All endpoints except `/api/auth/*` and the invite-link preview require `[Authorize]`.
- Authorization of ownership is done in the BLL (the service receives `currentUserId`): a user can only read or change their own tasks, goals, library items, profile, and their own session box.
- Team rules in BLL: only members read team data; only the Owner (or session Acting Host) closes sessions, accepts requests, changes Access.
- SignalR uses the same HttpOnly authentication cookie. Hub methods re-check membership.

### 4.2 Error handling
- BLL throws typed exceptions; `ExceptionHandlingMiddleware` maps: Validation → 400, Unauthorized → 401, Forbidden → 403, NotFound → 404, Conflict → 409. Body: `{ "error": "code", "message": "human text", "details": {...} }`.
- Front end shows `message` in a toast.

### 4.3 Server-authoritative timer
The shared timer is computed from the database, never from client clocks.
- Stored on `FocusSessions`: `TimerMode, FocusMinutes, BreakMinutes, LongBreakMinutes, CurrentPhase, PhaseStartedAt, CompletedFocusCycles, IsPaused, PausedElapsedSeconds`.
- Server sends a **TimerState** payload: `{ mode, phase, phaseDurationSec, elapsedSec, serverNowUtc, isPaused }`.
- Client renders `remaining = phaseDurationSec - (elapsedSec + (now - receivedAt))` using a local ticking clock and re-syncs on every TimerState, on join, on reconnect, and every 30 s.
- Pomodoro phase change: when `elapsed >= duration`, the server (background `IHostedService` ticking every second over active Pomodoro sessions, or lazily on each request/hub call) advances Focus → Break (or LongBreak after every 4th focus cycle) → Focus, and broadcasts `PhaseChanged`. Clients show the "Time for a break" reminder on Focus → Break.
- Normal clock: counts up from `StartedAt`; supports pause/resume (`IsPaused`, `PausedElapsedSeconds`).
- Solo sessions use the same model and the same REST endpoints; they do not need SignalR (client polls TimerState on load and ticks locally).

### 4.3.1 Break reminder rule
Break length follows the session settings (default 25/5/15). Skip Break moves to the next Focus phase immediately. In a team session only the Host (Owner/Acting Host) can pause, resume, or skip for everyone. Normal participants can leave.

### 4.4 Real-time (SignalR)
- `SessionHub` groups: `session-{sessionId}`. `TeamHub` groups: `team-{teamId}` (chat, session-started banner, join requests, member list updates).
- Server → client events and client → server methods are listed in `API.md`.
- Every mutating hub method calls the same BLL service as the REST endpoint, then broadcasts the DTO result. State of truth is always the database. On (re)connect the client calls `GET /api/sessions/{id}` to rebuild the room.

### 4.5 Notifications
- `INotificationService.NotifySessionStartedAsync(session)` creates a Notification for every team member except the starter, pushes it through `TeamHub` (`NotificationReceived`), and sends emails via `IEmailService` for members with `EmailNotificationsEnabled = 1`.
- Email send is fire-and-forget through a `Channel<EmailJob>` + `BackgroundService` so the request is not blocked. Failures are logged and `IsEmailed` stays 0.
- Email templates (plain HTML strings): verify email, reset password, session started (team name, starter name, button "Enter session").

### 4.6 File storage
- `IFileStorage` saves to `uploads/library/{userId}/{guid}{ext}` and `uploads/avatars/{userId}.{ext}`; DB stores relative path.
- Library limits: 20 MB per file; allowed extensions: pdf, docx, pptx, xlsx, txt, png, jpg, jpeg. Validate extension and content type; store under a random name.
- Download endpoint streams the file after ownership check. `uploads/` is not served as static files.

### 4.7 Security checklist
HTTPS and HSTS; CORS only for the app origin; parameterized queries (EF Core); output encoding on the front end (`textContent`, never `innerHTML` with user data); rate-limit login, forgot-password, and resend-verification; token hashes (SHA-256) in DB, raw token only in the email link; generic message for forgot-password (do not reveal if an email exists); passwords min 8 chars with letter and number; do not log secrets; OAuth state-signing key and SMTP password from user-secrets or environment variables.

### 4.8 Configuration (`appsettings.json`)
`ConnectionStrings:Default`, `Jwt:{Key,Issuer,Audience,ExpiryDays}`, `Smtp:{Host,Port,User,Password,From}`, `App:{BaseUrl, WeekStartsOn, MaxUploadMb, DefaultPomodoro}`, `Uploads:Root`.

## 5. Front-end architecture
- Multi-page app. Each page has an ES module `js/pages/<page>.js`. Shared modules: `api.js` (same-origin fetch wrapper that sends the HttpOnly cookie automatically, handles 401 by redirecting to login, and parses error JSON), `auth.js`, `nav.js` (top navigation bar injected on every authenticated page), `ui.js` (toast, confirm modal, empty-state helper), `realtime.js` (SignalR connection helpers).
- Route guard: pages other than splash/login/signup/verify/forgot/reset redirect to `/login` when no token. `/login` and `/register` are server-rendered Razor Pages (`FocusFlow.PL/Pages/Auth`) that sign in with the same HttpOnly cookie; everything else stays a static SPA page. `login.html`/`signup.html` redirect to the Razor routes.
- State: kept in module variables and re-fetched from the API; no global store.
- All design tokens come from `css/tokens.css` (see `Design.md`).

## 6. Deployment
- Local: `dotnet run` in `FocusFlow.PL`, SQL Server LocalDB or Docker SQL Server. `dotnet ef database update` applies migrations.
- Optional: Dockerfile + docker-compose (api + sql). Not required for version 1.

## 7. Coding conventions
- C#: async everywhere, `CancellationToken` on service methods, nullable reference types on, one class per file, no business logic in controllers, services return DTOs.
- Naming: entities singular (`TaskItem` for table `Tasks` to avoid clash with `System.Threading.Tasks.Task`), DTOs end with `Dto`, requests end with `Request`.
- JS: ES modules, `const`/`let`, async/await, no jQuery, no inline event handlers in HTML.
- Dates: store UTC; the API returns ISO-8601; the front end formats in local time.
