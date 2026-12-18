# FocusFlow: running it from zero on Linux

Every key and command below was checked against this codebase (net10.0, EF Core 10.0.16, SQL Server).
Nothing here needs npm, Redis, or any external service.

---

## 1. Prerequisites

**.NET SDK, 10.0.4xx.**
`global.json` pins `10.0.403` and uses the default `latestPatch` policy, so 10.0.403 or any later 10.0.4xx patch works (10.0.405 was used to verify this tree). An SDK from a different band, such as 10.0.100, is refused with "SDK not found".

```bash
dotnet --list-sdks
```

If it is missing, either install it from https://learn.microsoft.com/dotnet/core/install/linux, or:

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0
export PATH="$HOME/.dotnet:$PATH"
```

**Docker**, for SQL Server. **Optional:** the EF CLI, only for migrations.

```bash
dotnet tool install --global dotnet-ef --version 10.*
export PATH="$PATH:$HOME/.dotnet/tools"
```

---

## 2. Unpack

```bash
unzip focusflow-full-ready.zip -d ~/FocusFlow
cd ~/FocusFlow
```

The archive has no `.git` directory, so it is not yet a repository. To put it under version control:

```bash
git init
git add .
git commit -m "FocusFlow with suspended-account, message menu and resx localization"
git remote add origin https://github.com/mohamed-elfrsisi/FocusFlow.git
git push -u origin main
```

---

## 3. Start SQL Server

```bash
docker run -d --name focusflow-sql \
  -e "ACCEPT_EULA=Y" \
  -e "MSSQL_SA_PASSWORD=Str0ng!Passw0rd" \
  -p 1433:1433 \
  mcr.microsoft.com/mssql/server:2022-latest
```

The SA password must be at least 8 characters and use 3 of: uppercase, lowercase, digit, symbol. If it does not, the container exits immediately.

Wait for `docker logs focusflow-sql` to print "SQL Server is now ready for client connections" (roughly 20 seconds on a first run).

---

## 4. Create appsettings.Development.json

This file is not in the archive on purpose: it holds your machine's connection string.

```bash
cp FocusFlow.PL/appsettings.Example.json FocusFlow.PL/appsettings.Development.json
```

Then edit `FocusFlow.PL/appsettings.Development.json` and set the connection string. The key name the code reads is exactly `Default` (`DataAccessExtensions` throws `ConnectionStrings:Default is not configured.` at startup if it is missing):

```json
"ConnectionStrings": {
  "Default": "Server=localhost,1433;Database=FocusFlowDb;User Id=sa;Password=Str0ng!Passw0rd;TrustServerCertificate=True;Encrypt=False"
}
```

`TrustServerCertificate=True` is needed because the container uses a self-signed certificate.

The rest of `appsettings.Example.json` is already complete for this codebase and can be copied as is. It ships Google and LinkedIn sign-in disabled and leaves the mail, AI and admin keys empty, so nothing outside SQL Server is needed to boot; section 7 covers what each optional key does.

---

## 5. Restore and build

```bash
dotnet restore FocusFlow.sln
dotnet build FocusFlow.sln
```

Expected: `Build succeeded. 0 Warning(s) 0 Error(s)`. `FocusFlow.PL` sets `TreatWarningsAsErrors`, so a warning is a failed build. The Razor pages are compiled at build time, so a broken `.cshtml` fails here rather than at runtime.

---

## 6. Create the database

Run this from the solution root. The app does not migrate on startup, so the database stays empty until you run it.

```bash
dotnet ef database update --project FocusFlow.DAL --startup-project FocusFlow.PL
```

- `--project FocusFlow.DAL` is where the migrations live.
- `--startup-project FocusFlow.PL` is where `Program.cs` and the configuration are.

There are 9 migrations. To see them:

```bash
dotnet ef migrations list --project FocusFlow.DAL --startup-project FocusFlow.PL
```

Expected output, in order: `InitialCreate`, `InitialAdminDash`, `AdminModeration`, `AddAudienceAnalytics`, `AddNicknameAndCommunity`, `AddTaskQuadrant`, `AddChatAttachments`, `AddDirectMessageInteractions`, `AddUserBlocks`.

---

## 7. Secrets and optional keys

You can put these in `appsettings.Development.json` instead of user secrets. User secrets are only loaded when the environment is `Development`, and the secret id (`focusflow-web`) belongs to the PL project, so the flag is `--project FocusFlow.PL`:

```bash
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 64)" --project FocusFlow.PL
dotnet user-secrets set "Admin:Email" "admin@example.com" --project FocusFlow.PL
dotnet user-secrets set "Admin:Password" "Str0ng!Passw0rd" --project FocusFlow.PL
dotnet user-secrets set "App:SupportEmail" "support@example.com" --project FocusFlow.PL
dotnet user-secrets set "Ai:ApiKey" "<your key>" --project FocusFlow.PL
dotnet user-secrets list --project FocusFlow.PL
```

Only these keys are read by the code. Nothing else is required to boot.

| Key | What the code does |
| --- | --- |
| `ConnectionStrings:Default` | **Required in every environment.** Missing means the app throws during startup. |
| `Jwt:Key` | Signing key for access tokens, must be at least 32 characters. In Development an empty value is auto-generated once and saved to `FocusFlow.PL/uploads/.dev-jwt-key`. Outside Development an empty or short key stops startup. |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiryDays` | Defaults `FocusFlow`, `FocusFlow`, `7`. Fine as shipped. |
| `Smtp:Host` | Empty means no mail is sent: every message is written as an `.html` file to `FocusFlow.PL/uploads/dev-emails` instead. Fill Host/Port/User/Password/From/UseStartTls to send real mail. |
| `App:BaseUrl` | `http://localhost:5080`. It is the CORS origin and the base for OAuth redirect URIs, so it must match the URL you actually browse. |
| `App:SupportEmail` | Address shown on the suspended-account page. Empty means the page says "contact your Focus Flow administrator" instead. |
| `App:WeekStartsOn`, `App:MaxUploadMb`, `App:DefaultPomodoro` | Defaults are `Saturday`, `20`, 25/5/15 minutes. |
| `Admin:Email` + `Admin:Password` | Read once at startup. If either is empty the seeder logs "Admin seeding skipped" and does nothing. With both set, that account is created as an active, verified admin, or an existing account with that email is promoted. The password must be 8 to 128 characters with at least one letter and one digit. |
| `Admin:TimeZone` | `Africa/Cairo`. |
| `Ai:ApiKey` | Empty, or `Ai:Enabled: false`, makes every AI call return "not available". The rest of the app is unaffected. |
| `Ai:Model`, `Ai:BaseUrl`, `Ai:FallbackModels` | Any OpenAI-compatible endpoint. Defaults point at Gemini's OpenAI-compatible API. |
| `OAuth:Google:*`, `OAuth:LinkedIn:*` | The Google and LinkedIn buttons are always drawn on the sign-in page; without credentials a click just returns an error. `Enabled: false` gives "sign-in is not enabled", `Enabled: true` with an empty ClientId/ClientSecret/RedirectUri gives "sign-in is not configured". The example file ships both disabled. Redirect URIs must be `http://localhost:5080/api/auth/oauth/google/callback` and `.../linkedin/callback`. |
| `Audience:HashSalt` | Salt for the hashed visitor id. Empty is fine locally; set a real value in production. |
| `Audience:GeoIp:*` | Country lookup for the admin audience page through `https://ipwho.is/`. Set `Enabled: false` to keep it offline. |
| `Uploads:Root` | `uploads`, resolved against the content root. Created automatically. |
| `Community:*` | Voice limits, message length, ICE servers and the spam thresholds. The built-in defaults apply if you leave them out. `Community:Spam:ProfanityWords` is a code-side default list; only add it if you want to extend it. |

---

## 8. Run

```bash
dotnet run --project FocusFlow.PL
```

That uses the `http` launch profile: `http://localhost:5080`, environment `Development`.

Or without the launch profile:

```bash
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5080 \
  dotnet run --project FocusFlow.PL --no-launch-profile
```

Check it is alive and talking to the database:

```bash
curl -s http://localhost:5080/health
```

`{"status":"Healthy","application":"responding","database":"reachable",...}` means the database is fine. A 503 with `"database":"unreachable"` means the connection string or the container is wrong.

---

## 9. First account

- **Register** at `/register`. With no SMTP configured the verification mail is not sent: open the newest `.html` file in `FocusFlow.PL/uploads/dev-emails` and click the verification link.
- **Or become the admin:** set `Admin:Email` and `Admin:Password`, restart, and sign in at `/login`. The admin console is at `/admin`.
- Arabic and English both work from the start; the toggle is in the app shell. The string table is `FocusFlow.PL/Resources/SharedResource.resx` plus `SharedResource.ar.resx`, served to the browser by `/api/i18n/{culture}`.

---

## 10. Gotchas

- **Do not delete `FocusFlow.PL/App_Data`.** It holds the data protection keys. Without them every auth cookie and OAuth state becomes invalid, which shows up as "correlation failed" or "the oauth state was missing".
- **npm is not needed.** The CSS under `wwwroot/css` is committed. `package.json` has a Tailwind script, but it reads `./Styles/site.css`, which is not in this repository, so `npm run css:build` would fail as is.
- **Logs** go to `FocusFlow.PL/logs/focusflow-<date>.log` and to the console.
- **The database is not migrated at startup** and the app will not create it for you. Section 6 is the only step that creates it.
- **Production** is separate: `.github/workflows/deploy.yml` publishes `FocusFlow.PL` and expects `appsettings.Production.json` from a repository secret. This file covers local Linux development.
