# Design.md — Focus Flow UI/UX design spec

Front end: plain HTML, CSS, JavaScript. Responsive (mobile first), light theme (dark theme optional later). Language of UI text: English. All user text inserted with `textContent`.

## 1. Design tokens (`css/tokens.css`)

```css
:root{
  --font: "Inter", system-ui, sans-serif;
  --c-primary:#5B5BD6; --c-primary-dark:#4747B8; --c-primary-soft:#EEEEFC;
  --c-bg:#F7F7FB; --c-surface:#FFFFFF; --c-border:#E4E4EE;
  --c-text:#1F2033; --c-text-muted:#6B6C85;
  --c-high:#E5484D; --c-high-soft:#FDECEC;
  --c-medium:#F5A524; --c-medium-soft:#FEF3DC;
  --c-low:#30A46C; --c-low-soft:#E6F6EE;
  --c-success:#30A46C; --c-danger:#E5484D;
  --c-gold:#E8B923; --c-silver:#9AA0AE; --c-bronze:#C27A3E;
  --radius:12px; --radius-sm:8px; --shadow:0 2px 10px rgba(31,32,51,.08);
  --space-1:4px; --space-2:8px; --space-3:12px; --space-4:16px; --space-6:24px; --space-8:32px;
  --fs-sm:13px; --fs-md:15px; --fs-lg:18px; --fs-xl:24px; --fs-timer:72px;
}
```
Priority colors: High red, Medium amber, Low green — used for group headers, chips, and left border of task rows. Rank colors: 1 gold, 2 silver, 3 bronze.

## 2. Shared components

- **Top navigation bar** (authenticated pages): logo left; links `Dashboard · Tasks · Teams · Library · Profile` center/right; notification bell with unread badge; avatar. Active link highlighted. On mobile collapses to a hamburger menu. A global **Start Focus** button is on the Tasks page only.
- **Button**: primary (filled), secondary (outline), danger (red filled). 40px height, radius 8px, disabled state, loading spinner.
- **Card**: white surface, radius 12px, shadow, padding 16–24px.
- **Task row**: checkbox (square, 22px), title, priority chip, due date; done = check mark, strike-through title, muted color. Left border 4px in priority color.
- **Priority group**: header "High / Medium / Low" with count, colored dot, then rows. Order always High → Medium → Low.
- **Priority chip**: pill with soft background and strong text color.
- **Modal / dialog**: used for confirmations and for choosing Pomodoro vs Normal.
- **Toast**: top-right, auto-dismiss 4 s, success/error variants.
- **Empty state**: icon, one sentence, one primary button.
- **Loading skeletons** for lists and charts.
- **Form fields**: label above, inline error text under the field in red; validate on blur and on submit.
- **Avatar**: circle with picture or initials.
- **Rank badge**: 1/2/3 circle in gold/silver/bronze with a crown or medal icon; ranks 4+ plain number.

## 3. Screens

### 3.1 Splash (`index.html`)
Centered logo, app name, tagline "Study together. Stay focused.", big **Get Started** button → `/login`. If a valid token exists, skip to dashboard.

### 3.2 Login / Sign up (Razor Pages `/login`, `/register`; split layout: brand panel + form card)
- Login: email, password, "Forgot password?" link, Log in button, "No account? Sign up".
- Sign up: full name, email, password (strength hint), confirm password, Create account. After submit → screen "Check your email" with Resend button.
- `verify.html?token=`: shows success or "link expired" with resend.
- `forgot-password.html`: email → generic confirmation. `reset-password.html?token=`: new password + confirm.
- Splash flow rule: Get Started → Login (with link to Sign up). Returning users with a token go straight in.

### 3.3 Dashboard (`dashboard.html`) — first page after login
Layout: greeting row; 2-column grid on desktop, 1 column on mobile.
```
┌ Top nav ───────────────────────────────────────────────┐
│ Hello, <name>                    [Daily 3/5] [Weekly 9/20]│
│ ┌ Goals chart (bars per day, this week) ┐ ┌ My teams ──┐ │
│ │  ▇   ▅ ▇     ▃                         │ │ column chart│ │
│ │ Sat Sun Mon Tue ...                    │ │ per team    │ │
│ └────────────────────────────────────────┘ └─────────────┘ │
│ ┌ Today's tasks (top 5) ┐  ┌ Library: 12 items [Add items]┐ │
└────────────────────────────────────────────────────────────┘
```
- Goals card: progress rings or bars for daily and weekly (done / target) and an "Edit goals" dialog (two number inputs).
- Weekly bar chart (Chart.js): one bar per day, highlight the day with the most finished tasks.
- My teams: Chart.js column chart, one column per team, height = my total completed in that team. No teams → message "You are not in any team" with **Create Team** and **Join a Team** buttons → `teams.html`.
- Library card: count and **Add items** button → `library.html` (empty: "Your library is empty").

### 3.4 Tasks (`tasks.html`)
- Top: page title, **Start Focus** primary button (disabled if no open tasks, with tooltip).
- **Add task** form (inline card): title, priority select (High/Medium/Low), due date (default today), Add.
- Task list grouped High / Medium / Low; filter tabs `Today · Upcoming · Done · All`. Row actions: edit, delete (confirm).
- Empty state: "No tasks yet" + focus on the add form.

### 3.5 Start Focus dialog and Solo session (`focus.html?sessionId=`)
- Dialog on Start Focus: choose **Pomodoro timer** or **Normal clock** (two big option cards; Pomodoro shows editable minutes: focus, break, long break). Continue → creates session → `focus.html`.
- Session page layout:
```
┌ Timer card ───────────────────────────────┐
│ Phase: Focus (Pomodoro 2 of 4)             │
│            24:31                           │
│ [Pause] [Skip break]   [End session]       │
└────────────────────────────────────────────┘
┌ Tasks ─────────────────────────┐
│ High (2)   ☐ Task A   ☑ Task B  │
│ Medium (1) ☐ Task C             │
│ Low (0)                         │
│ [+ Add task]                    │
└─────────────────────────────────┘
```
- Ticking a checkbox shows a check mark and a short "check" animation, the title gets struck through, and a counter "3 of 5 done" updates.
- Pomodoro: when focus ends, a modal/toast "Time for a break" with the break countdown; sound optional. Normal clock: Start/Pause/Resume/Stop only.
- Add task during session: inline form, task appears in its priority group.
- When all tasks are done: congratulations modal (confetti optional) with buttons **Add more tasks**, **Finish session**, **Back to dashboard**. Finishing updates goals.

### 3.6 Teams list (`teams.html`)
- If the user has teams: grid of team cards: team name, member count, role chip, **Enter Team Room** button, and a green "Session running" badge when active (button text becomes **Enter Session**).
- Actions at top: **Create Team**, **Join a Team**.
- If no teams: empty state with Create Team and Join a Team buttons.
- **Create Team** dialog: team name (unique check on submit), study mode radio (Pomodoro / Normal). After creation → team room.
- **Join a Team** dialog with two tabs: *Search by name* (input, results list with **Request to join**; "Team not found" message when empty) and *Use invite link* (paste link or token, Join).
- Pending state: card "Request sent — waiting for the owner".

### 3.7 Team room (`team-room.html?teamId=`)
Header: back arrow (to teams list), team name, study mode chip, session status (Start Session / Enter Session button), red **Leave Team** button. Owner-only area: invite link with **Copy link**, **Access** toggle (Open / Closed with explanation text), pending requests list with Accept / Reject.
Body (desktop 3 columns, mobile stacked tabs):
```
┌ Members & leaderboard ──┐ ┌ Chat ───────────────┐ ┌ Shared tasks ┐
│ 🥇 Sara   42            │ │ messages…           │ │ ☐ …          │
│ 🥈 Omar   37            │ │ [type message][Send]│ │ [+ add]      │
│ 🥉 Lina   30            │ └─────────────────────┘ └──────────────┘
│ 4  Hana   22            │
│ Last session winner: Sara│
└─────────────────────────┘
```
- Members listed highest cumulative total first; ranks 1–3 with gold/silver/bronze badges; others numbered; equal totals share a rank.
- When a team session starts, a banner appears at the top of every page ("Sara started a session in <Team> — Enter session").

### 3.8 Session room (`session-room.html?sessionId=`)
```
┌ Big timer (center, 72px) · phase · host badge ──────────────┐
├ Participant boxes (grid, one per participant) ──────────────┤
│ ┌ Sara (you) ───────┐ ┌ Omar ─────────────┐ ┌ Lina ──────┐ │
│ │ High  ☐ … ☑ …     │ │ High …            │ │ …          │ │
│ │ Medium …          │ │ Medium …          │ │            │ │
│ │ Low …  [+ add]    │ │ (read only)       │ │ (read only)│ │
│ └───────────────────┘ └───────────────────┘ └────────────┘ │
├ Shared team box (large, everyone edits) ────────────────────┤
├ Chat (collapsible side panel) ──────────────────────────────┤
└ [Leave session]                         [Close session] (host only)
```
- Each participant has one box with their name and avatar, split into three priority sections. Only the owner of the box sees add/tick controls; other boxes are read-only (controls disabled, no hover affordance). Changes appear live for everyone.
- The current user's box is first and highlighted.
- Timer: Pomodoro shows phase (Focus / Break / Long break) and cycle; host sees Pause/Resume and Skip break.
- **Close session** (red, host only) opens a confirmation; after closing, a **results modal** lists participants ranked by tasks completed this session (1/2/3 badges) and "Leaderboard updated". Then redirect to team room.
- **Leave session** returns to team room; leaving does not close the session.
- If the host leaves, a toast "<Name> is now the host".
- Reconnect handling: banner "Reconnecting…" and automatic state refresh.

### 3.9 Library (`library.html`)
- Header with **Add item** button. Add dialog: name field, file picker (drag and drop zone), shows allowed types and 20 MB limit, progress bar.
- Items as cards or table: icon by type, name, size, date; actions: open/download, rename, delete (confirm).
- Empty state: "Your library is empty" + Add item.

### 3.10 Profile (`profile.html`)
- Avatar with **Change picture**; name (editable), email (read only), email-notification toggle.
- **Change password** card: current, new, confirm.
- **Log out** button. **Delete account** danger zone: confirmation dialog requiring password and typing "DELETE".

### 3.11 Notifications
Bell dropdown listing latest notifications (session started, join request, request accepted/rejected), unread bold, **Mark all as read**. Clicking one navigates to the related team room or session.

## 4. Interaction and UX rules
- Every destructive action asks for confirmation.
- Every list has loading, empty, and error states.
- Buttons show a spinner and are disabled during requests.
- Forms: inline validation messages; do not clear inputs on error.
- Keyboard: Enter submits forms; Esc closes dialogs; checkboxes reachable by Tab; visible focus ring.
- Accessibility: semantic HTML, labels on inputs, `aria-live="polite"` for timer phase changes and toasts, color contrast ≥ 4.5:1, priority is never shown by color alone (also text chip).
- Responsive breakpoints: ≤640px (mobile, single column, hamburger nav), 641–1024px (tablet, 2 columns), >1024px (desktop).
- Animations ≤ 200 ms; respect `prefers-reduced-motion`.

## 5. Page-to-API map
| Page | Main calls |
|---|---|
| dashboard | GET /dashboard, PUT /goals/{type} |
| tasks | GET/POST/PUT/PATCH/DELETE /tasks, POST /sessions |
| focus | GET /sessions/{id}, POST /sessions/{id}/tasks, PATCH …/check, POST …/timer, POST …/close |
| teams | GET /teams, POST /teams, GET /teams/search, POST /teams/{id}/join-request, POST /teams/invite/{token}/join |
| team-room | GET /teams/{id}, /requests, /messages, /tasks, PUT /access, POST /leave, TeamHub |
| session-room | GET /sessions/{id}, SessionHub |
| library | /library endpoints |
| profile | /profile endpoints, POST /auth/change-password |
