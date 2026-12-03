# Agent_Prompt.md — give this prompt to the AI coding agent

Copy everything below the line into your agent (Claude Code, Cursor, Copilot agent, etc.) with all the files in this folder available in the project root.

---

You are a senior full-stack .NET engineer. Build the complete **Focus Flow** web application from the specification files in this folder. Work autonomously and do not stop until every phase in `BuildPlan.md` is finished and verified.

## 1. Read first (in this order, fully, before writing any code)
1. `README.md` — overview and file map
2. `Requirements.md` — what the system must do (IDs FR-*, NFR-*) and the confirmed decisions in §0
3. `Arch.md` — architecture, layers, technology, timer, real-time, security, conventions
4. `Database.md` and `schema.sql` — the exact database schema and the write rules the BLL must implement
5. `API.md` — every REST endpoint and SignalR hub contract
6. `Design.md` — screens, components, tokens, interactions
7. `BuildPlan.md` — phases and checklist
8. `focusflow_erd.png` / `focusflow_erd.drawio` — visual ERD (Chen notation) for reference

If two files seem to conflict, use this priority: `Requirements.md` §0 > `Database.md`/`schema.sql` > `API.md` > `Arch.md` > `Design.md`. Record every conflict and every assumption you make in a new file `ASSUMPTIONS.md` (one line each) and continue; do not stop to ask unless something makes the build impossible.

## 2. What to build
A web app where students manage tasks with priorities and due dates, run solo focus sessions (Pomodoro or normal clock), track daily/weekly task goals on a dashboard chart, and study in teams with shared live sessions, personal and shared task boxes, chat, notifications (in-app and email), a cumulative leaderboard, a personal file library, and a profile.

- Back end: ASP.NET Core 11 Web API, **N-tier DAL → BLL → PL** (strict dependency rule), EF Core + SQL Server, HttpOnly cookie auth, SignalR, MailKit.
- Front end: plain HTML, CSS, JavaScript (ES modules) in `FocusFlow.PL/wwwroot`, Chart.js from a CDN, SignalR JS client. No front-end framework.
- Database must match `schema.sql` exactly (create EF entities and migrations to produce the same tables, constraints, and indexes).

## 3. How to work
1. Follow `BuildPlan.md` phase by phase. After each phase: build, run the app, call the new endpoints, run tests, then tick the checkboxes in `BuildPlan.md`.
2. Keep the exact route names, request/response shapes, and SignalR method/event names from `API.md`.
3. Implement every rule in `Database.md` §4 inside BLL services, using a transaction where the file says so (closing a session, deleting an account, ownership transfer).
4. Implement the server-authoritative timer exactly as described in `Arch.md` §4.3 and cover it with unit tests.
5. Make the UI match `Design.md`: tokens, components, screens, empty/loading/error states, confirmations, responsive layout, accessibility.
6. Security is mandatory: ownership checks in the BLL for every action, hashed tokens, rate limits on auth endpoints, safe file handling, no `innerHTML` with user data.
7. Write unit tests (xUnit) for: timer calculation, ranking with ties, cumulative totals, ownership transfer, host transfer, goal progress, token expiry, authorization of box edits.
8. Provide a seed or dev helper only if it does not change production behavior.
9. Do not add features that are not in the files. Voice chat and anything under "Out of scope" must not be built.
10. Keep code clean: async/await, DTOs only across layers, one responsibility per class, small methods, meaningful names, no dead code, no secrets in source.

## 4. Deliverables
- Working solution `FocusFlow.sln` (DAL, BLL, PL, Tests) that runs with `dotnet run --project FocusFlow.PL` after `dotnet ef database update`.
- `FocusFlow.PL/wwwroot` with every page listed in `Arch.md` §3 and `Design.md` §3.
- EF migrations matching `schema.sql`.
- `ASSUMPTIONS.md`.
- Updated `README.md` with: prerequisites, configuration keys, how to run, how to run tests, how to try the main flows (sign up → verify via dev email → task → solo session → team → team session → leaderboard).
- Completed traceability table in `BuildPlan.md`.

## 5. Acceptance test (you must be able to demonstrate all of these)
1. Splash → Get Started → sign up → verification email arrives → verify → log in → Dashboard opens first.
2. Add tasks with all three priorities; Start Focus → choose Pomodoro; tasks show High, Medium, Low; tick a task (check mark); add a task during the session; finish all tasks → congratulations; dashboard chart and goal progress update.
3. Pomodoro shows a break reminder when the focus period ends and runs the break; Normal clock has no reminders.
4. Create a team; second user searches the name and requests to join; owner accepts. Second user can also join via invite link: Open joins immediately, Closed creates a request.
5. Any member starts a team session; the other members get an in-app notification and an email; they enter the session room and see the same timer after a page refresh.
6. Each participant sees everyone's box; only the box owner can edit their box; everyone can edit the shared box; chat works in the room.
7. Owner leaves the session → earliest remaining participant becomes host. Host closes the session → results modal shows ranks (ties share a rank) and the team leaderboard (cumulative) updates with badges 1, 2, 3.
8. Library upload/rename/delete with validation; profile picture; change password; forgot password; delete account (ownership transfer if needed).
9. All tests pass; no layer-dependency violations (PL does not reference DAL types).

When finished, print a short report: what was built per phase, tests run, assumptions made, and anything not completed.
