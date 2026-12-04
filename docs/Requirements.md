# Requirements.md — Focus Flow functional and non-functional requirements

"Shall" = mandatory. IDs are stable; reference them in code comments and tests. (Version 1.0, same content as the SRS document.)

## 0. Confirmed decisions (do not change)

1. Any team member can **start** a team session. Only the **Team Owner** can **close** it. Any participant can **leave** at any time.
2. If the Team Owner leaves the session, the **earliest-joined remaining participant becomes Acting Host** (can close, pause, skip break).
3. Invite link has **Access**: Open = join immediately; Closed = join request that the Owner accepts or rejects. Search-by-name always creates a join request.
4. Leaderboard is **cumulative**. On session close the system ranks the session participants and adds completed tasks to each member's cumulative total in that team.
5. In a team session every participant has a **personal box** (visible to all, editable only by its owner) and there is one **shared team box** everyone can edit.
6. Forgot Password and Change Password exist. Daily/Weekly goals are **a number of tasks**.
7. No voice chat in version 1 (members paste an external meeting link in chat).
8. Proposed defaults (change only if told): Pomodoro 25/5, long break 15 after 4 focus cycles; session lists tasks due today or overdue and not done, plus tasks added during session; equal totals share a rank; owner leaving the team transfers ownership to longest-standing member (team deleted if empty); team names unique case-insensitive; verify link 24 h, reset link 1 h; library 20 MB, types pdf/docx/pptx/xlsx/txt/png/jpg.

## 1. User stories (short form)

AUTH: see splash and Get Started; sign up with name/email/password; verify email; log in; reset forgotten password; change password.
TASK: add task with title, priority, due date; edit, delete, tick; see tasks grouped High/Medium/Low.
SES: Start Focus and choose Pomodoro or Normal; see tasks High→Medium→Low; tick a task and see it marked; get break reminder (Pomodoro); add tasks during session; get congratulations when all done.
DASH/GOAL: dashboard opens first; set daily/weekly goal (tasks); bar chart of finished tasks per day; see my teams with progress; see library count with Add Items.
TEAM: create team; search and request to join; join with invite link; owner accepts/rejects; owner sets Access; see members and leaderboard; chat; leave team.
TSES: start session; get notified when someone starts; see big shared timer; own box of tasks; see others' boxes read-only; shared box; owner closes; leave session.
LB: see session top finisher; see cumulative ranking.
LIB: upload files with a name; rename and delete.
PRF: see account; upload picture; log out; delete account.
NOT: notification (in app and email) when a session starts; owner notified of join requests.

## 2. Functional requirements

### AUTH
- FR-AUTH-01 Splash screen with logo and Get Started button on first load.
- FR-AUTH-02 Ask visitor if they have an account; route to Login or Sign up.
- FR-AUTH-03 Sign up collects full name, email, password.
- FR-AUTH-04 Reject sign up when the email is already registered.
- FR-AUTH-05 Send verification email with a single-use link after sign up.
- FR-AUTH-06 Block login until email verified; offer resend.
- FR-AUTH-07 Store only salted password hashes.
- FR-AUTH-08 Authenticate email + password and open the Dashboard.
- FR-AUTH-09 Forgot Password sends a single-use reset link.
- FR-AUTH-10 Change Password requires current and new password.
- FR-AUTH-11 Log out ends the session (client discards token).

### TASK
- FR-TASK-01 Create task: title, priority (High/Medium/Low), due date.
- FR-TASK-02 Edit and delete own tasks.
- FR-TASK-03 Mark done / not done; record completion time.
- FR-TASK-04 Display grouped High, Medium, Low.
- FR-TASK-05 Tasks visible only to their owner.
- FR-TASK-06 Empty state with Add Task.

### SES (solo session)
- FR-SES-01 On Start Focus ask Pomodoro or Normal clock.
- FR-SES-02 Show tasks in three groups High, Medium, Low.
- FR-SES-03 Checkbox per task; ticking shows a check mark and strike-through.
- FR-SES-04 Pomodoro: count down focus, notify to take a break at the end, run break countdown.
- FR-SES-05 Pomodoro: Pause, Skip Break, long break after 4 focus periods.
- FR-SES-06 Normal clock: start, pause, resume, stop; no break reminders.
- FR-SES-07 Add tasks during a session with a priority; placed in matching group.
- FR-SES-08 Congratulations message when all session tasks are done.
- FR-SES-09 Update daily/weekly goal progress when tasks complete.
- FR-SES-10 User can start another session afterwards.

### DASH / GOAL
- FR-DASH-01 Dashboard opens right after login.
- FR-GOAL-01 Set daily and weekly goal as number of tasks.
- FR-GOAL-02 Progress = completed tasks / target for current day and current week.
- FR-DASH-02 Bar chart: one bar per day, height = tasks completed that day.
- FR-DASH-03 Show user's teams with a small chart: one column per team = user's progress in that team.
- FR-DASH-04 No teams: message plus Create Team and Join Team buttons to Teams page.
- FR-DASH-05 Show library item count and Add Items button to Library.

### TEAM
- FR-TEAM-01 Teams page lists the user's teams; each has team name and Enter Team Room.
- FR-TEAM-02 No teams: Create Team and Join Team options.
- FR-TEAM-03 Create team with unique name and study mode.
- FR-TEAM-04 Creator becomes Owner; unique invite link generated.
- FR-TEAM-05 Search team by name; "Team not found" when none.
- FR-TEAM-06 Send a join request to a found team.
- FR-TEAM-07 Invite link + Access Open → join immediately.
- FR-TEAM-08 Invite link + Access Closed → join request for the Owner.
- FR-TEAM-09 Owner accepts/rejects requests; requester is notified.
- FR-TEAM-10 Owner toggles Access Open/Closed and copies invite link.
- FR-TEAM-11 List all members in the team room.
- FR-TEAM-12 Real-time team chat, stored with sender and time.
- FR-TEAM-13 Shared team task box editable by all members.
- FR-TEAM-14 Red Leave Team button with confirmation.
- FR-TEAM-15 Arrow back to the user's teams list.
- FR-TEAM-16 Ownership transfer when Owner leaves the team.

### TSES (team session)
- FR-TSES-01 Any member starts a session and chooses Pomodoro or Normal.
- FR-TSES-02 Running session: show Enter Session to members outside; none running: Start Session.
- FR-TSES-03 On start notify every other member in app and by email (team name + starter name).
- FR-TSES-04 Large session timer in sync for everyone; server-calculated (late joiners/refresh see same time).
- FR-TSES-05 Pomodoro phases announced to all participants.
- FR-TSES-06 Only team members may enter.
- FR-TSES-07 Each participant has a box with their name and tasks split High/Medium/Low.
- FR-TSES-08 Participant adds tasks to own box and ticks them; ticked tasks struck through for all.
- FR-TSES-09 All boxes visible to all participants in real time.
- FR-TSES-10 Only the box owner can edit the box.
- FR-TSES-11 Large shared box editable by any participant.
- FR-TSES-12 Close Session button usable only by Team Owner (or Acting Host).
- FR-TSES-13 Leave Session button for everyone; leaving does not end the session.
- FR-TSES-14 Owner leaves session → earliest-joined remaining participant becomes Acting Host.
- FR-TSES-15 Team chat inside the session room.
- FR-TSES-16 On close: save each participant's completed count, compute ranks, update leaderboard.

### LB
- FR-LB-01 On close rank participants by tasks completed in that session.
- FR-LB-02 Add each participant's completed tasks to cumulative total in that team.
- FR-LB-03 Members listed highest to lowest cumulative total.
- FR-LB-04 Ranks 1–3 get distinct markers; others plain numbers.
- FR-LB-05 Equal totals share the same rank.
- FR-LB-06 Show the top finisher of the last closed session next to the leaderboard.

### LIB
- FR-LIB-01 Add item: name + file upload.
- FR-LIB-02 Validate type and size; clear error on reject.
- FR-LIB-03 List items with name, type, size, date.
- FR-LIB-04 Open/download, rename, delete (confirm before delete).
- FR-LIB-05 Items visible only to their owner.
- FR-LIB-06 Empty state with Add Item.

### PRF
- FR-PRF-01 Show name, email, picture.
- FR-PRF-02 Upload/replace profile picture.
- FR-PRF-03 Log out.
- FR-PRF-04 Delete account after confirmation; remove tasks, goals, library items, notifications.
- FR-PRF-05 If deleted user is a Team Owner apply FR-TEAM-16.

### NOT
- FR-NOT-01 In-app notification for session start, join request, request decision.
- FR-NOT-02 Email on session start to every team member except the starter.
- FR-NOT-03 Mark notifications read; turn off email notifications.

### ADMIN
- FR-ADMIN-01 Accounts have a role: `User` or `Admin`. Self-registration and OAuth always create `User`.
- FR-ADMIN-02 Only an active admin may promote another account; the target must be active and email-verified.
- FR-ADMIN-03 Any admin may be demoted, including themselves, only while at least one other active admin remains. Suspended admins do not count.
- FR-ADMIN-04 An admin cannot suspend or delete themselves, nor the last remaining active admin.
- FR-ADMIN-05 Role is read from the database on every authenticated request so promotions and demotions apply immediately.
- FR-ADMIN-06 Every role change is written to `AuditLogs` in the same transaction as the change.
- FR-ADMIN-07 Suspended accounts are rejected with HTTP 403 `account_suspended` on every authenticated request.
- FR-ADMIN-08 The initial admin is seeded from `Admin:Email` / `Admin:Password`; no credentials are hardcoded or committed.
- FR-ADMIN-09 Admin DTOs never expose password hashes, tokens, task titles, message bodies or library file paths.
- FR-ADMIN-10 Admins may act only through server-enforced authorization; the UI guard is cosmetic.
- FR-ADMIN-11 Admin console offers a dark operations UI with sidebar sections for overview, users, teams, reports, warnings, restrictions, appeals, analytics, performance, activity log, health and settings.
- FR-ADMIN-12 Suspensions may be temporary (days) or indefinite; bans deactivate restrictions, add a ban record, notify the user, write an audit entry and transfer owned teams to the earliest-joined eligible active member (or mark the team ownerless and locked).
- FR-ADMIN-13 Warnings and strikes are numbered; 3 active warnings or 2 active strikes trigger an automatic ban through `EnforcementPolicy`.
- FR-ADMIN-14 Message reports show only the reported message and a small surrounding context; every inspection writes a `MessageInspection` row and an audit entry.
- FR-ADMIN-15 Appeals can be approved (reversing the warning/restriction) or rejected, with a mandatory reason.
- FR-ADMIN-16 Account deletion anonymizes the user but preserves reports, warnings, restrictions, inspections and audit history.
- FR-ADMIN-17 Analytics are computed from real data; geographic/device/browser panels state that no telemetry provider is configured rather than inventing figures.
- FR-ADMIN-18 Performance monitoring reports real in-process request latency, throughput, endpoint hotspots, process memory and health; database/infrastructure metrics that are not instrumented are labelled unavailable.

## 3. Non-functional requirements

- NFR-SEC-01 HTTPS everywhere. NFR-SEC-02 Salted slow password hash. NFR-SEC-03 HttpOnly cookie authentication, authorize every action on the server. NFR-SEC-04 No access to other users' tasks, library items, personal session box. NFR-SEC-05 Single-use, expiring verify/reset links. NFR-SEC-06 Input validation/sanitization, parameterized queries.
- NFR-PERF-01 Pages load in ≤ 3 s on a normal connection. NFR-PERF-02 Live updates reach participants in ≤ 1 s.
- NFR-REL-01 Timer driven by server time. NFR-REL-02 Disconnected participant can rejoin; session keeps running.
- NFR-USE-01 Responsive desktop and mobile. NFR-USE-02 Every list has an empty state. NFR-USE-03 Confirm destructive actions.
- NFR-MNT-01 Strict N-tier: PL → BLL → DAL only. NFR-MNT-02 Repository pattern in DAL.

## 4. Out of scope (v1)
Voice chat, native mobile apps, collaborative editing of library files, payments.
