# UI update — Slack-style shell, Teams workspace, dashboards, favicons

Front-end only (Razor pages, CSS, JS). No C#, database or API changes.

## New files
- `FocusFlow.PL/Pages/Shared/_Favicons.cshtml`  – one favicon partial used by all four layouts
- `FocusFlow.PL/wwwroot/css/slack.css`          – rail, sidebar, workspace, dashboard styles
- `FocusFlow.PL/wwwroot/js/community/dm.js`     – direct messages in the main pane + sidebar DM list
- `FocusFlow.PL/wwwroot/js/community/home.js`   – team home overview pane

## Changed files
- Layouts: `_AppLayout`, `_AdminLayout`, `_AdminSimpleLayout`, `_AuthLayout` (favicon partial; app layout loads slack.css, `data-shell`)
- `app.js` (new shell: icon rail + sidebar, quick switcher Ctrl/Cmd+K, add-people dialog, friend links `?add=<userId>`)
- `Teams.cshtml`, `teams.js`, `community/main.js`, `sidebar.js`, `members.js`, `friends.js`, `friends-page.js`
- `Community.cshtml` now redirects to `/teams` (old links and notifications still work)
- `Dashboard.cshtml`, `dashboard.js`
- `Profile.cshtml`, `profile.js` (Your ID card), `TeamRoom.cshtml`, `team-room.js` (links to /teams)
- `aubergine.css` (flat admin cards, appended), `admin.js` (Apex charts forced to solid fill), `i18n.js` (Arabic strings)
