# Focus Flow — project specification pack

Focus Flow is a gamified study web app: tasks with priorities, solo Pomodoro/normal focus sessions, daily/weekly goals, team study sessions with shared boxes, chat and a cumulative leaderboard, a file library, a profile, and a role-based admin area (users, moderation, analytics and audit).

Stack: HTML/CSS/JavaScript front end, ASP.NET Core Web API (DAL / BLL / PL), SQL Server, SignalR.

## File map
| File | Content |
|---|---|
| `Agent_Prompt.md` | The prompt to give to the AI agent that builds the system |
| `Requirements.md` | Confirmed decisions, user stories, FR/NFR "shall" statements |
| `Arch.md` | Architecture, solution layout, auth, timer, real time, security, conventions |
| `Database.md` | Tables, relationships, business rules on data, derived data, full SQL |
| `schema.sql` | Executable SQL Server schema |
| `API.md` | REST endpoints and SignalR hubs |
| `Design.md` | Design tokens, components, every screen, UX and accessibility rules |
| `BuildPlan.md` | Phased build order, checklist, definition of done, traceability table |
| `focusflow_erd.drawio` / `.png` | Chen-notation ERD |

## Reading order
README → Requirements → Arch → Database (+ schema.sql) → API → Design → BuildPlan.

## How to use with an AI agent
Put all files in the repository root, open the agent, paste the content of `Agent_Prompt.md`.

## Admin bootstrap
Set `Admin:Email`, `Admin:Password` and `Admin:TimeZone` through environment variables or `dotnet user-secrets` (for example `Admin__Email` and `Admin__Password`). On startup `AdminSeeder` creates or repairs that account as an active, verified admin. Leave the values empty to skip seeding. Never commit real credentials: `appsettings.json` ships them empty.
