# BuildPlan.md — build order and checklist

Build in this order. Finish and run each phase before starting the next. Tick items in this file as you go (change `[ ]` to `[x]`).

## Phase 0 — Setup
- [x] Create solution `FocusFlow.sln` with projects `FocusFlow.DAL`, `FocusFlow.BLL`, `FocusFlow.PL` (net11.0) and references PL→BLL→DAL.
- [x] Add NuGet packages: EF Core SqlServer + Tools + Design, Microsoft.AspNetCore.Authentication.Cookies, MailKit, FluentValidation (optional), Serilog.AspNetCore, xunit (test project `FocusFlow.Tests`).
- [x] `.gitignore`, `README` run instructions, `appsettings.json` with all keys from `Arch.md` §4.8 (secrets via user-secrets).

## Phase 1 — Data layer
- [x] Entities and `AppDbContext` exactly as `Database.md` (constraints, filtered unique indexes, defaults).
- [x] Initial migration; apply to `FocusFlowDb`; verify with `schema.sql` that tables and indexes match.
- [x] Generic repository + specific repositories + UnitOfWork.

## Phase 2 — Auth
- [x] Sign up, verify email, resend, login, forgot/reset password, change password (BLL + controller + email service + token service).
- [x] Cookie authentication setup, `ExceptionHandlingMiddleware`.
- [x] Front end: splash, login, signup, verify, forgot, reset pages; `api.js`, `auth.js`, route guard.
- [x] Tests: token expiry, unverified login blocked, duplicate email.

## Phase 3 — Tasks and solo session
- [x] Tasks CRUD + done toggle + grouping on client.
- [x] FocusSessions solo flow: create, get state, add/check/remove tasks, timer endpoints, close.
- [x] Timer logic (`TimerStateCalculator`) with unit tests: Pomodoro phase advance, long break after 4, pause/resume, normal clock.
- [x] Front end: `tasks.html`, Start Focus dialog, `focus.html` (timer, groups, check, add task, congrats modal).

## Phase 4 — Dashboard and goals
- [x] Goals endpoints, `GET /dashboard`.
- [x] Front end: dashboard with goal rings, weekly bar chart (Chart.js), teams chart placeholder, library card, empty states.

## Phase 5 — Teams
- [x] Create, list, search, join-request, invite preview/join (Open/Closed), accept/reject, Access toggle, leave with ownership transfer, shared team tasks, chat history (REST).
- [x] `TeamHub`: chat, member/request events, notifications.
- [x] Front end: `teams.html` (dialogs), `team-room.html` (members, leaderboard, chat, shared tasks, owner panel).
- [x] Tests: ownership transfer, duplicate pending request, Open vs Closed link.

## Phase 6 — Team session and leaderboard
- [x] Start team session (one active per team), notifications + emails, enter/leave, host transfer, personal boxes, shared box, timer sync, close with results and ranking in a transaction.
- [x] `SessionHub` with all events in `API.md`.
- [x] Front end: `session-room.html`, session banner on all pages, results modal, leaderboard update.
- [x] Tests: competition ranking with ties, cumulative totals, only box owner can edit, host-only close.

## Phase 7 — Library, profile, notifications
- [x] File storage service, library CRUD, download, validation.
- [x] Profile, avatar upload, delete account (ordered deletes from `Database.md` §4), notification endpoints and bell UI.

## Phase 8 — Polish and hardening
- [x] Empty/loading/error states on every page; confirmations; responsive pass; accessibility pass (labels, focus, aria-live).
- [x] Rate limiting on auth endpoints; CORS; security headers.
- [x] Final run-through of every FR in `Requirements.md`; fill the traceability table below.

## Traceability (fill at the end)
| Requirement group | Implemented in (files) | Tested |
|---|---|---|
| AUTH | `FocusFlow.BLL/Services/AuthService.cs`, `TokenService.cs`,  `FocusFlow.BLL/Validators/InputValidator.cs`, `FocusFlow.PL/Controllers/AuthController.cs`, `FocusFlow.PL/Middleware/ExceptionHandlingMiddleware.cs`, `FocusFlow.PL/wwwroot/js/auth.js`, auth pages (Razor Pages `Pages/Auth/Login.cshtml`, `Pages/Auth/Register.cshtml`, static `verify.html`, `forgot-password.html`, `reset-password.html`) | `TokenExpiryTests` (verification-token expiry, token hashing); runtime signup → dev email → verify → login, duplicate-email 409, forgot/reset password, old-password rejection, change password, unverified login 403 |
| TASK | `FocusFlow.BLL/Services/TaskService.cs`, `FocusFlow.PL/Controllers/TasksController.cs`, `FocusFlow.PL/wwwroot/js/tasks.js`, `focus.js` | Runtime task create/list/dashboard counts, done toggle through session box, priority/due-date filters; session task attach rules exercised by solo/team flows |
| SES | `FocusFlow.BLL/Services/SessionService.cs`, `TimerStateCalculator.cs`, `RankingCalculator.cs`, `FocusFlow.PL/Controllers/SessionsController.cs`, `FocusFlow.PL/Hubs/SessionHub.cs`, `FocusFlow.PL/wwwroot/js/focus.js`, `session-room.js` | `TimerStateCalculatorTests` (phase advance, long break, pause/resume, skip, normal, multi-phase), `SessionServiceTests` (box authorization, host transfer), runtime solo create → timer → check task → close → dashboard |
| DASH/GOAL | `FocusFlow.BLL/Services/DashboardService.cs`, `GoalService.cs`, `FocusFlow.PL/Controllers/DashboardController.cs`, `GoalsController.cs`, `FocusFlow.PL/wwwroot/js/dashboard.js` | `DashboardServiceTests` (daily/weekly goal progress, Saturday week window, chart counts, open tasks); runtime goal update + dashboard read |
| TEAM | `FocusFlow.BLL/Services/TeamService.cs`, `FocusFlow.PL/Controllers/TeamsController.cs`, `FocusFlow.PL/Hubs/TeamHub.cs`, `FocusFlow.PL/wwwroot/js/teams.js`, `team-room.js` | Runtime create team, invite link preview/join request, owner accept, members/leaderboard, chat message, shared team task, notifications; `ProfileServiceTests` ownership transfer/team deletion |
| TSES | `FocusFlow.BLL/Services/SessionService.cs`, `FocusFlow.PL/Hubs/SessionHub.cs`, `FocusFlow.PL/Hubs/SignalRRealtimeNotifier.cs`, `FocusFlow.PL/wwwroot/js/session-room.js` | `SessionServiceTests` (host transfer, cumulative totals, ranking ties, box-edit authorization); runtime team session start → join → shared task → chat → host leave/transfer → close → results/leaderboard |
| LB | `FocusFlow.BLL/Services/RankingCalculator.cs`, `TeamService.GetLeaderboardAsync`, `SessionService.CloseSessionAsync`, `FocusFlow.DAL/Repositories/TeamRepository.cs` (`GetLeaderboardAsync`), `team-room.js`, `session-room.js` | `RankingCalculatorTests` (ties/gaps), `SessionServiceTests` (cumulative totals + ranks); runtime leaderboard after team-session close |
| LIB | `FocusFlow.BLL/Services/LibraryService.cs`, `FocusFlow.BLL/Services/FileStorage.cs`, `FocusFlow.PL/Controllers/LibraryController.cs`, `FocusFlow.PL/wwwroot/js/library.js` | Runtime multipart upload → list → download → rename → delete; cross-user download returns 404; extension/content-type rejection |
| PRF | `FocusFlow.BLL/Services/ProfileService.cs`, `FocusFlow.PL/Controllers/ProfileController.cs`, `FocusFlow.PL/wwwroot/js/profile.js` | `ProfileServiceTests` (ownership transfer, last-member team deletion, wrong password); runtime profile update, avatar upload/download, password change, account deletion and cascade |
| NOT | `FocusFlow.BLL/Services/NotificationService.cs`, `FocusFlow.PL/Controllers/NotificationsController.cs`, `FocusFlow.PL/Hubs/SignalRRealtimeNotifier.cs`, `FocusFlow.PL/wwwroot/js/app.js` | Runtime notification list/unread filter/mark-one/mark-all; SignalR negotiate for both hubs; team/session events emitted by services |

## Definition of done (every phase)
Builds with no warnings treated as errors; app runs; the phase's endpoints respond as in `API.md`; UI matches `Design.md`; unit tests for the phase pass; no business logic in controllers; no DAL access from PL.
