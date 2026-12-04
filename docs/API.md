# API.md — REST endpoints and SignalR contract

Base path `/api`. JSON, camelCase. Auth = the `FocusFlow.Auth` HttpOnly cookie unless marked **public**. Errors use the shape in `Arch.md` §4.2. Enums are strings.

## 1. Auth (public unless noted)

| Method | Route | Body | Result |
|---|---|---|---|
| POST | /auth/signup | `{fullName,email,password}` | 201 `{message}`; sends verification email |
| POST | /auth/verify-email | `{token}` | 200 |
| POST | /auth/resend-verification | `{email}` | 200 (generic) |
| POST | /auth/login | `{email,password}` | 200 `{user}` + Set-Cookie; 403 `email_not_verified` if not verified |
| GET | /auth/me | — | Current authenticated user |
| POST | /auth/logout | — | Clears authentication cookie |
| POST | /auth/forgot-password | `{email}` | 200 (always generic) |
| POST | /auth/reset-password | `{token,newPassword}` | 200 |
| POST | /auth/change-password | `{currentPassword,newPassword}` | 200 (auth) |

## 2. Tasks (auth)

| Method | Route | Notes |
|---|---|---|
| GET | /tasks?date=&status= | list own tasks, grouped by client. `status` = all/open/done |
| POST | /tasks | `{title,priority,dueDate}` |
| PUT | /tasks/{id} | edit title, priority, dueDate |
| PATCH | /tasks/{id}/done | `{isDone}` sets/clears CompletedAt |
| DELETE | /tasks/{id} | |

## 3. Goals and dashboard (auth)

| Method | Route | Notes |
|---|---|---|
| GET | /goals | `[ {goalType,targetTasks} ]` |
| PUT | /goals/{goalType} | `{targetTasks}` for `Daily` or `Weekly` |
| GET | /dashboard | `{ goals:{daily:{target,done},weekly:{target,done}}, weekChart:[{date,count}], teams:[{teamId,name,totalCompleted}], libraryCount, openTasksCount }` |

## 4. Solo and shared session endpoints (auth)

| Method | Route | Notes |
|---|---|---|
| POST | /sessions | `{timerMode,focusMinutes?,breakMinutes?,longBreakMinutes?,teamId?}`. No `teamId` = solo. Team: caller must be a member, 409 if team already has an active session. Creates the starter's participant row. Team start triggers notifications. |
| GET | /sessions/{id} | full room state: session, timerState, host, participants with their boxes (tasks grouped High/Medium/Low), shared team tasks |
| POST | /sessions/{id}/join | team members only; creates/reactivates participant |
| POST | /sessions/{id}/leave | sets LeftAt; Acting Host transfer if needed |
| POST | /sessions/{id}/close | Owner or Acting Host only (solo: starter). Computes results, ranks, cumulative totals. Returns `{results:[{userId,name,tasksCompleted,rank}]}` |
| POST | /sessions/{id}/timer | `{action:"pause"|"resume"|"skipBreak"}` (host only in team sessions) |
| GET | /sessions/{id}/timer | TimerState |
| POST | /sessions/{id}/tasks | add a task to caller's own box: `{title,priority,dueDate?}` (creates Task if new, or `{taskId}` to attach an existing one) |
| PATCH | /sessions/{id}/tasks/{taskId}/check | `{isChecked}`; only the box owner; also updates Tasks.IsDone/CompletedAt |
| DELETE | /sessions/{id}/tasks/{taskId} | remove from own box |
| GET | /sessions/active | the caller's active solo or team session if any |

Solo session start default task list: caller's tasks that are not done and due today or earlier (client may also choose a subset: `taskIds` in POST /sessions).

## 5. Teams (auth)

| Method | Route | Notes |
|---|---|---|
| GET | /teams | teams of the caller with `{teamId,name,role,hasActiveSession,activeSessionId,memberCount}` |
| POST | /teams | `{teamName,studyMode}`; 409 if name taken |
| GET | /teams/search?name= | `[ {teamId,teamName,memberCount} ]` partial, case-insensitive; empty list → UI shows "Team not found" |
| POST | /teams/{id}/join-request | search flow, creates Pending invitation (409 if already member or pending) |
| GET | /teams/invite/{joinToken} | preview `{teamId,teamName,accessMode}` |
| POST | /teams/invite/{joinToken}/join | Open: adds member, returns `{status:"joined"}`; Closed: creates request, returns `{status:"pending"}` |
| GET | /teams/{id} | team room data: info, members ranked by TotalCompleted (with `rank`), `lastSessionWinner`, active session summary, `inviteLink` (owner only), pending requests count (owner only) |
| PUT | /teams/{id}/access | owner: `{accessMode:"Open"|"Closed"}` |
| GET | /teams/{id}/requests | owner: pending requests |
| POST | /teams/{id}/requests/{invitationId}/accept | owner |
| POST | /teams/{id}/requests/{invitationId}/reject | owner |
| POST | /teams/{id}/leave | member; ownership transfer rule applies |
| GET | /teams/{id}/messages?before=&limit=50 | chat history |
| POST | /teams/{id}/messages | `{content}` (also broadcast) |
| GET | /teams/{id}/tasks | shared team tasks |
| POST | /teams/{id}/tasks | `{title,priority}` any member |
| PATCH | /teams/{id}/tasks/{taskId} | `{title?,priority?,isDone?}` any member |
| DELETE | /teams/{id}/tasks/{taskId} | any member |
| GET | /teams/{id}/leaderboard | `[ {userId,name,avatar,totalCompleted,rank} ]` |

## 6. Library (auth)

| Method | Route | Notes |
|---|---|---|
| GET | /library | list own items |
| POST | /library | multipart: `name`, `file`; validates type and 20 MB |
| PUT | /library/{id} | `{name}` rename |
| GET | /library/{id}/download | owner only |
| DELETE | /library/{id} | deletes row and file |

## 7. Profile (auth)

| Method | Route | Notes |
|---|---|---|
| GET | /profile | `{userId,fullName,email,profileImageUrl,emailNotificationsEnabled}` |
| PUT | /profile | `{fullName?,emailNotificationsEnabled?}` |
| POST | /profile/picture | multipart `file` (png/jpg, max 2 MB) |
| DELETE | /profile | delete account; body `{password}` for confirmation |
| GET | /profile/picture/{userId} | avatar stream (any authenticated user, for team lists) |

## 8. Notifications (auth)

| Method | Route | Notes |
|---|---|---|
| GET | /notifications?unreadOnly= | latest 50 |
| POST | /notifications/{id}/read | |
| POST | /notifications/read-all | |

## 9. SignalR

Hub URLs: `/hubs/team` and `/hubs/session`. The `FocusFlow.Auth` HttpOnly cookie is sent automatically by same-origin SignalR connections.

### TeamHub (`/hubs/team`)
Client → server: `JoinTeam(teamId)`, `LeaveTeamGroup(teamId)`, `SendMessage(teamId, content)`.
Server → client: `MessageReceived(msg)`, `SessionStarted({teamId,teamName,sessionId,startedByName})`, `SessionClosed({teamId,sessionId})`, `MemberJoined(member)`, `MemberLeft(userId)`, `JoinRequestReceived(request)`, `LeaderboardUpdated(list)`, `NotificationReceived(notification)`.
Users are auto-added to groups for every team they belong to on connect (so the session banner and notifications work from any page).

### SessionHub (`/hubs/session`)
Client → server: `EnterSession(sessionId)`, `LeaveSession(sessionId)`, `AddTask(sessionId, {title,priority,taskId?})`, `CheckTask(sessionId, taskId, isChecked)`, `RemoveTask(sessionId, taskId)`, `AddSharedTask(sessionId, {title,priority})`, `UpdateSharedTask(sessionId, teamTaskId, patch)`, `RemoveSharedTask(sessionId, teamTaskId)`, `TimerAction(sessionId, action)`, `CloseSession(sessionId)`, `SendMessage(sessionId, content)`.
Server → client: `RoomState(state)` (to the caller after Enter), `ParticipantJoined(p)`, `ParticipantLeft(userId)`, `BoxChanged({userId,box})`, `SharedBoxChanged(tasks)`, `TimerState(state)`, `PhaseChanged({phase,message})`, `HostChanged(userId)`, `SessionClosed({results})`, `MessageReceived(msg)`.

Rules: `AddTask/CheckTask/RemoveTask` act only on the caller's own box (server ignores any userId from the client). `TimerAction` and `CloseSession` require host. Every method returns a `{ok,error?}` result.

## 10. Admin (Phase A1)

All routes require the `FocusFlow.Auth` HttpOnly authentication cookie (or JWT bearer) and a **database** role of `Admin` (one policy per `Permissions` constant), plus the stricter `admin` rate-limit policy. A suspended account receives `403 account_suspended` before any controller runs. The role is re-read from the database on every request, so a demotion applies on the next call.

| Method | Route | Purpose |
|---|---|---|
| GET | /api/admin/overview | Platform totals, moderation and audit counters |
| GET | /api/admin/audit-logs?search=&action=&page=&pageSize= | Paged audit trail |
| GET | /api/admin/performance | In-process request metrics, latency percentiles, health |
| GET | /api/admin/users?search=&role=&status=&sort=&page=&pageSize= | Paged user list with per-user counts |
| GET | /api/admin/users/{id} | User detail: teams, warnings, reports, audit |
| POST | /api/admin/users | Create account |
| PUT | /api/admin/users/{id} | Update display name / email preference |
| POST | /api/admin/users/{id}/role | Set role (`User` / `Admin`) |
| POST | /api/admin/users/{id}/promote, /demote | Role shortcuts |
| POST | /api/admin/users/{id}/suspend | `{reason, days?}` — temporary or indefinite suspension |
| POST | /api/admin/users/{id}/ban | `{reason}` — ban + ownership transfer |
| POST | /api/admin/users/{id}/restore | `{reason}` — reactivate account |
| DELETE | /api/admin/users/{id}?reason= | Anonymize account, preserving moderation evidence |
| GET | /api/admin/teams?search=&status=&page=&pageSize= | Paged team list |
| GET | /api/admin/teams/{id} | Team detail: members, reports, audit |
| POST | /api/admin/teams/{id}/lock, /unlock | `{reason}` |
| POST | /api/admin/teams/{id}/transfer-ownership | `{newOwnerUserId, reason}` |
| DELETE | /api/admin/teams/{id}?reason= | Delete team and its content |
| GET | /api/admin/moderation/reports?search=&status=&reason=&targetType=&page=&pageSize= | Report queue |
| GET | /api/admin/moderation/reports/{id}?reviewReason= | Report detail + audited message context |
| POST | /api/admin/moderation/reports/{id}/action | `{action, reason, violationType?, isStrike?}` |
| GET | /api/admin/moderation/queue | Combined pending queue |
| GET | /api/admin/moderation/warnings?search= | Warnings |
| POST | /api/admin/moderation/warnings/{id}/cancel | `{reason}` |
| GET | /api/admin/moderation/restrictions?search= | Suspensions and bans |
| GET | /api/admin/moderation/appeals?status= | Appeals |
| POST | /api/admin/moderation/appeals/{id}/decision | `{decision: Approved|Rejected, reason}` |
| GET | /api/admin/analytics/global?from=&to= | Platform trends, feature usage, device/browser/country distribution |
| GET | /api/admin/analytics/audience?from=&to= | Real page visits, unique hashed visitors, countries, devices/browsers and recent locations |
| GET | /api/admin/analytics/users/{id}?from=&to= | Per-user analytics |
| GET | /api/admin/analytics/teams/{id}?from=&to= | Per-team analytics |

Moderation action values: `underreview`, `resolve`, `dismiss`, `escalate`, `deletemessage`, `warn`, `strike`, `suspend`, `ban`, `lockteam`, `deleteteam`. Warning escalation bans automatically at 3 active warnings or 2 active strikes.

### User-facing moderation
| Method | Route | Purpose |
|---|---|---|
| POST | /api/moderation/reports | Submit `{targetType, targetId, reason, details?}` |
| POST | /api/moderation/appeals | Submit `{warningId?, restrictionId?, reason}` |

### Health
`GET /health` (anonymous) returns `{status, application, database, checkedAtUtc}`; `503` when the database is unreachable. The admin performance endpoint reports real in-process metrics and explicitly marks unavailable infrastructure metrics instead of fabricating values.

---

## Authentication schemes (cookie + JWT)

FocusFlow accepts two credentials on every protected endpoint and on the SignalR hubs:

| Client | Credential | How |
|---|---|---|
| Browser app | HttpOnly cookie `FocusFlow.Auth` | `POST /api/auth/login` or the Razor login page |
| API / mobile / tools | JWT bearer (HS256) | `POST /api/auth/token`, then `Authorization: Bearer <token>` |
| SignalR (`/hubs/*`) with JWT | `?access_token=<token>` | WebSocket upgrades cannot set headers |

A policy scheme (`FocusFlow`) selects JWT when a bearer header or hub `access_token` is present, otherwise the cookie.

### `POST /api/auth/token`
Request: `{ "email": "...", "password": "..." }` (same validation and e-mail-verified rules as login; does **not** set a cookie).
Response `200`: `{ "tokenType": "Bearer", "accessToken": "...", "expiresAt": "<UTC>", "user": { ... } }`

JWT claims: `sub` (user id, string), `jti`, `email`, `name`, `role`, `email_verified`. Lifetime = `Jwt:ExpiryDays`.
Suspended/deleted accounts and role changes are enforced per request by `UserAccessMiddleware`, so a still-valid token never outlives a suspension or demotion.

### User ids are strings
All `userId`, `ownerId`, `senderId`, `startedBy`, `hostUserId` values in requests/responses/SignalR payloads are now strings (GUIDs), e.g. `POST /api/admin/users/{id}/promote` and `GET /api/profile/picture/{userId}`. Non-user ids (teams, tasks, sessions, ...) remain integers.

### Authorization policies
`AdminOnly` plus one policy per admin permission (`ViewUsers`, `BanUsers`, `ReviewMessageReports`, ... see `FocusFlow.BLL/Security/Permissions.cs`). At this foundation stage every permission policy requires the `Admin` role; finer permission mapping is added with the admin module.
