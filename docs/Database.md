# Database.md — Focus Flow database design

Engine: **SQL Server**. Database name: `FocusFlowDb`. Access: EF Core in the DAL. The authoritative DDL is [`schema.sql`](schema.sql) (string user ids); section 7 below is kept as a legacy int-id reference.
Source ERD: `focusflow_erd.drawio` / `focusflow_erd.png` (Chen notation). This file is the relational mapping of that ERD.

## 1. Core tables (18)

| Table | Purpose | Key | Foreign keys |
|---|---|---|---|
| Users | Accounts, role and activity metadata | UserId | none |
| UserTokens | Email verification and password reset tokens | TokenId | UserId |
| Tasks | Personal tasks | TaskId | UserId |
| Goals | Daily / weekly goal (number of tasks), one row per type per user | GoalId | UserId |
| LibraryItems | Uploaded files metadata | ItemId | UserId |
| Teams | Study teams | TeamId | OwnerId |
| TeamMembers | Users in teams (M:N `member_of`), holds cumulative score | TeamMemberId | TeamId, UserId |
| TeamInvitations | Join requests (from search or from a Closed invite link) | InvitationId | TeamId, UserId |
| TeamTasks | Shared team box tasks | TeamTaskId | TeamId |
| TeamMessages | Team chat | MessageId | TeamId, SenderId |
| FocusSessions | Solo and team sessions (`TeamId` NULL = solo) | SessionId | StartedBy, TeamId, HostUserId |
| SessionParticipants | Who joined a session, result of the session | ParticipantId | SessionId, UserId |
| SessionTasks | Tasks in a participant box (M:N `works_on`) | (ParticipantId, TaskId) | ParticipantId, TaskId |
| Notifications | In-app notifications (and email flag) | NotificationId | UserId |
| AuditLogs | Every admin action (read-only history) | AuditLogId | none (snapshot ids) |
| EmailLogs | Delivery outcome of every outbound email | EmailLogId | none |
| AuthEvents | Login, reset and OAuth security events | AuthEventId | none (nullable snapshot id) |
| Reports | Content reports for moderation | ReportId | none (snapshot ids) |

## 2. Relationships

- Users 1—N Tasks, Goals, LibraryItems, Notifications, UserTokens, TeamMessages(sender), SessionParticipants, FocusSessions(started by), Teams(owner).
- Users M—N Teams through TeamMembers.
- Teams 1—N TeamInvitations, TeamTasks, TeamMessages, FocusSessions.
- FocusSessions 1—N SessionParticipants.
- SessionParticipants M—N Tasks through SessionTasks.
- AuditLogs, EmailLogs, AuthEvents and Reports keep **snapshot ids/emails and no foreign keys** so history survives account deletion.

## 3. Business rules enforced in data

1. One active team session per team (filtered unique index `UX_FocusSessions_OneActivePerTeam`).
2. A user appears once per team (`UQ_TeamMembers`) and once per session (`UQ_SessionParticipants`).
3. Only one Pending invitation per (team, user).
4. Team names are unique, compared case-insensitively (default SQL Server collation is case-insensitive; keep it).
5. Email is unique.
6. Exactly one Goals row per (user, type).
7. `Teams.OwnerId` must always have a TeamMembers row with `Role = 'Owner'` (enforced in BLL).
8. A **solo** session creates exactly one SessionParticipants row for the starter. Team sessions create a row when each member enters.
9. `Users.Role` is `User` or `Admin`; self-registration and OAuth always insert `User`.
10. `Users.IsActive = 0` means suspended. The server rejects every authenticated request from a suspended account.
11. Only an active admin may promote. The target must be active and email-verified.
12. At least one **active** admin must remain after any demotion; suspended admins do not count.
13. Every role change inserts an AuditLogs row in the same transaction.

## 4. Rules the BLL must implement on writes

| Event | Data changes |
|---|---|
| Sign up | Insert Users (EmailVerified=0, Role=User, IsActive=1), insert UserTokens (Verify, 24h). |
| Verify email | Mark token used, set EmailVerified=1 and EmailVerifiedAt=now. |
| Forgot / reset password | Insert UserTokens (Reset, 1h). On reset update PasswordHash, mark token used. |
| Login | Set LastLoginAt and LastActiveAt; write AuthEvent (Success/Failed). |
| OAuth create/link | Insert Users/ExternalLogins (EmailVerified=1, EmailVerifiedAt=now when first verified), Role=User. |
| Tick a task in a session | Set SessionTasks.IsChecked/CheckedAt and Tasks.IsDone/CompletedAt (untick reverses both). |
| Create team | Insert Teams (random JoinToken, AccessMode default Closed) and TeamMembers(Owner). |
| Join via Open link | Insert TeamMembers(Member). |
| Join via Closed link or search | Insert TeamInvitations(Pending) and a Notification (JoinRequest) for the owner. |
| Owner accepts | Invitation Accepted + RespondedAt, insert TeamMembers, Notification RequestAccepted. Reject: Status Rejected + Notification. |
| Start team session | Insert FocusSessions (HostUserId = team owner), insert Notifications (SessionStarted) for every other member, send emails, set IsEmailed. |
| Enter session | Insert SessionParticipants (or clear LeftAt if rejoining). |
| Leave session | Set LeftAt. If leaver is HostUserId, set HostUserId to the earliest-joined participant still present (LeftAt NULL). |
| Close session (Owner or Acting Host) | Status=Closed, EndedAt. For each participant: `TasksCompleted = count(SessionTasks where IsChecked)`; compute `SessionRank` with competition ranking (equal counts share a rank, next rank skips); `TeamMembers.TotalCompleted += TasksCompleted`. All in one transaction. |
| Leave team | Delete TeamMembers row. If leaver is Owner: transfer ownership to the earliest `JoinedAt` remaining member (update Teams.OwnerId and both Roles); if none remain, delete the team. |
| Promote / demote | Update Users.Role and insert AuditLogs inside one transaction. Demotion is rejected with `last_admin` when no other active admin remains. |
| Suspend / activate | Update Users.IsActive and insert AuditLogs inside one transaction. An admin cannot suspend themselves or the last active admin. |
| Delete account | In one transaction and this order: SessionTasks and SessionParticipants of the user, TeamMessages by user, TeamInvitations by user, handle owned teams (transfer or delete), TeamMembers, Notifications, LibraryItems (also delete files from disk), Goals, UserTokens, Tasks, then Users. Admin actions that reference the account keep their AuditLogs snapshot. |

## 5. Derived data (no extra tables)

- **Dashboard chart**: `SELECT CAST(CompletedAt AS DATE) AS Day, COUNT(*) FROM Tasks WHERE UserId=@u AND IsDone=1 AND CompletedAt >= @weekStart GROUP BY CAST(CompletedAt AS DATE)`.
- **Goal progress**: completed tasks today / daily target; completed tasks this week / weekly target (week starts Saturday; make it a config value).
- **Cumulative leaderboard**: `TeamMembers ORDER BY TotalCompleted DESC`, rank computed with `DENSE_RANK`-style competition ranking in the BLL (equal totals share rank).
- **Last session winner**: participant with max `TasksCompleted` in the most recent Closed session of the team.
- **Progress per team (dashboard column chart)**: `TeamMembers.TotalCompleted` of the user for each team.
- **Analytics** (see `API.md` and the admin analytics spec): all timestamps are UTC; day/hour buckets use `Admin:TimeZone` (default `Africa/Cairo`); range is `[from 00:00 local, to+1 00:00 local)` converted to UTC with `AnalyticsTime.LocalMidnightToUtc` so the DST gap is handled.

## 6. Seed data

The optional administrator is seeded from configuration (`Admin:Email`, `Admin:Password`, `Admin:TimeZone`) by `AdminSeeder`. If either credential is empty the seeder is skipped. No password is ever hardcoded in source or checked into `appsettings.json`; configure via environment variables or user-secrets. Existing data is never deleted by seeding.

## 7. Legacy SQL reference (int-id)

> Superseded. Use [`schema.sql`](schema.sql) for the current string-id schema. This block is retained only to describe the original design.

```sql
-- Focus Flow - SQL Server schema (run once on an empty database "FocusFlowDb")
-- Conventions: PascalCase, INT IDENTITY keys, UTC datetimes (DATETIME2), soft rules enforced by CHECK/UNIQUE.

CREATE TABLE Users (
    UserId          INT IDENTITY(1,1) PRIMARY KEY,
    FullName        NVARCHAR(100)  NOT NULL,
    Email           NVARCHAR(256)  NOT NULL,
    PasswordHash    NVARCHAR(512)  NOT NULL,
    EmailVerified   BIT            NOT NULL DEFAULT 0,
    EmailVerifiedAt DATETIME2      NULL,
    Role            NVARCHAR(10)   NOT NULL DEFAULT 'User' CHECK (Role IN ('User','Admin')),
    IsActive        BIT            NOT NULL DEFAULT 1,
    LastLoginAt     DATETIME2      NULL,
    LastActiveAt    DATETIME2      NULL,
    ProfileImage    NVARCHAR(500)  NULL,
    EmailNotificationsEnabled BIT  NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2      NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Users_Email UNIQUE (Email)
);
CREATE INDEX IX_Users_Role ON Users(Role);
CREATE INDEX IX_Users_IsActive ON Users(IsActive);

CREATE TABLE UserTokens (
    TokenId     INT IDENTITY(1,1) PRIMARY KEY,
    UserId      INT           NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    TokenHash   NVARCHAR(128) NOT NULL,
    TokenType   NVARCHAR(10)  NOT NULL CHECK (TokenType IN ('Verify','Reset')),
    ExpiresAt   DATETIME2     NOT NULL,
    IsUsed      BIT           NOT NULL DEFAULT 0
);
CREATE INDEX IX_UserTokens_Hash ON UserTokens(TokenHash);

CREATE TABLE Tasks (
    TaskId       INT IDENTITY(1,1) PRIMARY KEY,
    UserId       INT           NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    Title        NVARCHAR(200) NOT NULL,
    Priority     NVARCHAR(6)   NOT NULL CHECK (Priority IN ('High','Medium','Low')),
    DueDate      DATE          NOT NULL,
    IsDone       BIT           NOT NULL DEFAULT 0,
    CompletedAt  DATETIME2     NULL,
    CreatedAt    DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Tasks_User_Due ON Tasks(UserId, DueDate);
CREATE INDEX IX_Tasks_User_Completed ON Tasks(UserId, CompletedAt);

CREATE TABLE Goals (
    GoalId       INT IDENTITY(1,1) PRIMARY KEY,
    UserId       INT NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    GoalType     NVARCHAR(6) NOT NULL CHECK (GoalType IN ('Daily','Weekly')),
    TargetTasks  INT NOT NULL CHECK (TargetTasks > 0),
    StartDate    DATE NOT NULL DEFAULT CAST(SYSUTCDATETIME() AS DATE),
    CONSTRAINT UQ_Goals_User_Type UNIQUE (UserId, GoalType)
);

CREATE TABLE LibraryItems (
    ItemId      INT IDENTITY(1,1) PRIMARY KEY,
    UserId      INT NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    ItemName    NVARCHAR(150) NOT NULL,
    FilePath    NVARCHAR(500) NOT NULL,
    FileType    NVARCHAR(20)  NOT NULL,
    FileSize    BIGINT        NOT NULL,
    UploadedAt  DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Library_User ON LibraryItems(UserId);

CREATE TABLE Teams (
    TeamId      INT IDENTITY(1,1) PRIMARY KEY,
    TeamName    NVARCHAR(80)  NOT NULL,
    OwnerId     INT           NOT NULL REFERENCES Users(UserId),
    StudyMode   NVARCHAR(10)  NOT NULL CHECK (StudyMode IN ('Pomodoro','Normal')),
    JoinToken   NVARCHAR(64)  NOT NULL,
    AccessMode  NVARCHAR(6)   NOT NULL DEFAULT 'Closed' CHECK (AccessMode IN ('Open','Closed')),
    CreatedAt   DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Teams_Name  UNIQUE (TeamName),
    CONSTRAINT UQ_Teams_Token UNIQUE (JoinToken)
);

CREATE TABLE TeamMembers (
    TeamMemberId   INT IDENTITY(1,1) PRIMARY KEY,
    TeamId         INT NOT NULL REFERENCES Teams(TeamId) ON DELETE CASCADE,
    UserId         INT NOT NULL REFERENCES Users(UserId),
    Role           NVARCHAR(6) NOT NULL CHECK (Role IN ('Owner','Member')),
    JoinedAt       DATETIME2   NOT NULL DEFAULT SYSUTCDATETIME(),
    TotalCompleted INT         NOT NULL DEFAULT 0,
    CONSTRAINT UQ_TeamMembers UNIQUE (TeamId, UserId)
);
CREATE INDEX IX_TeamMembers_User ON TeamMembers(UserId);

CREATE TABLE TeamInvitations (
    InvitationId INT IDENTITY(1,1) PRIMARY KEY,
    TeamId       INT NOT NULL REFERENCES Teams(TeamId) ON DELETE CASCADE,
    UserId       INT NOT NULL REFERENCES Users(UserId),
    Source       NVARCHAR(6) NOT NULL CHECK (Source IN ('Search','Link')),
    Status       NVARCHAR(8) NOT NULL DEFAULT 'Pending' CHECK (Status IN ('Pending','Accepted','Rejected')),
    RequestedAt  DATETIME2   NOT NULL DEFAULT SYSUTCDATETIME(),
    RespondedAt  DATETIME2   NULL
);
CREATE UNIQUE INDEX UX_TeamInvitations_Pending ON TeamInvitations(TeamId, UserId) WHERE Status = 'Pending';

CREATE TABLE TeamTasks (
    TeamTaskId  INT IDENTITY(1,1) PRIMARY KEY,
    TeamId      INT NOT NULL REFERENCES Teams(TeamId) ON DELETE CASCADE,
    Title       NVARCHAR(200) NOT NULL,
    Priority    NVARCHAR(6)   NOT NULL CHECK (Priority IN ('High','Medium','Low')),
    IsDone      BIT           NOT NULL DEFAULT 0,
    CreatedAt   DATETIME2     NOT NULL DEFAULT SYSUTCDATETIME(),
    CompletedAt DATETIME2     NULL
);

CREATE TABLE TeamMessages (
    MessageId  INT IDENTITY(1,1) PRIMARY KEY,
    TeamId     INT NOT NULL REFERENCES Teams(TeamId) ON DELETE CASCADE,
    SenderId   INT NOT NULL REFERENCES Users(UserId),
    Content    NVARCHAR(1000) NOT NULL,
    SentAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_TeamMessages_Team_Sent ON TeamMessages(TeamId, SentAt);

CREATE TABLE FocusSessions (
    SessionId          INT IDENTITY(1,1) PRIMARY KEY,
    StartedBy          INT NOT NULL REFERENCES Users(UserId),
    TeamId             INT NULL REFERENCES Teams(TeamId) ON DELETE CASCADE,   -- NULL = solo session
    TimerMode          NVARCHAR(10) NOT NULL CHECK (TimerMode IN ('Pomodoro','Normal')),
    FocusMinutes       INT NOT NULL DEFAULT 25,
    BreakMinutes       INT NOT NULL DEFAULT 5,
    LongBreakMinutes   INT NOT NULL DEFAULT 15,
    Status             NVARCHAR(10) NOT NULL DEFAULT 'Active' CHECK (Status IN ('Active','Closed')),
    CurrentPhase       NVARCHAR(10) NOT NULL DEFAULT 'Focus' CHECK (CurrentPhase IN ('Focus','Break','LongBreak')),
    PhaseStartedAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CompletedFocusCycles INT NOT NULL DEFAULT 0,
    IsPaused           BIT NOT NULL DEFAULT 0,
    PausedElapsedSeconds INT NOT NULL DEFAULT 0,
    HostUserId         INT NULL REFERENCES Users(UserId),                     -- Team Owner or Acting Host
    StartedAt          DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    EndedAt            DATETIME2 NULL
);
CREATE UNIQUE INDEX UX_FocusSessions_OneActivePerTeam ON FocusSessions(TeamId) WHERE Status = 'Active' AND TeamId IS NOT NULL;

CREATE TABLE SessionParticipants (
    ParticipantId  INT IDENTITY(1,1) PRIMARY KEY,
    SessionId      INT NOT NULL REFERENCES FocusSessions(SessionId) ON DELETE CASCADE,
    UserId         INT NOT NULL REFERENCES Users(UserId),
    JoinedAt       DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    LeftAt         DATETIME2 NULL,
    TasksCompleted INT NOT NULL DEFAULT 0,
    SessionRank    INT NULL,
    CONSTRAINT UQ_SessionParticipants UNIQUE (SessionId, UserId)
);

CREATE TABLE SessionTasks (
    ParticipantId INT NOT NULL REFERENCES SessionParticipants(ParticipantId) ON DELETE CASCADE,
    TaskId        INT NOT NULL REFERENCES Tasks(TaskId),
    IsChecked     BIT NOT NULL DEFAULT 0,
    CheckedAt     DATETIME2 NULL,
    CONSTRAINT PK_SessionTasks PRIMARY KEY (ParticipantId, TaskId)
);

CREATE TABLE Notifications (
    NotificationId INT IDENTITY(1,1) PRIMARY KEY,
    UserId         INT NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    NotifType      NVARCHAR(20) NOT NULL CHECK (NotifType IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected','Announcement')),
    Message        NVARCHAR(300) NOT NULL,
    ReferenceId    INT NULL,          -- SessionId or TeamId depending on NotifType
    IsRead         BIT NOT NULL DEFAULT 0,
    IsEmailed      BIT NOT NULL DEFAULT 0,
    CreatedAt      DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_Notifications_User ON Notifications(UserId, IsRead);

-- Admin dashboard / observability -------------------------------------------------

CREATE TABLE AuditLogs (
    AuditLogId  INT IDENTITY(1,1) PRIMARY KEY,
    AdminUserId INT NULL,                 -- nullable snapshot, no FK so logs survive account deletion
    AdminEmail  NVARCHAR(256) NOT NULL,
    Action      NVARCHAR(100) NOT NULL,   -- e.g. user.promote, user.demote, user.suspend
    TargetType  NVARCHAR(50)  NOT NULL,
    TargetId    NVARCHAR(100) NULL,
    Details     NVARCHAR(2000) NULL,
    CreatedAt   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_AuditLogs_CreatedAt ON AuditLogs(CreatedAt);
CREATE INDEX IX_AuditLogs_Admin ON AuditLogs(AdminUserId);
CREATE INDEX IX_AuditLogs_Action ON AuditLogs(Action);
CREATE INDEX IX_AuditLogs_Target ON AuditLogs(TargetType, TargetId);

CREATE TABLE EmailLogs (
    EmailLogId INT IDENTITY(1,1) PRIMARY KEY,
    ToEmail    NVARCHAR(256) NOT NULL,
    Subject    NVARCHAR(300) NOT NULL,
    Type       NVARCHAR(50)  NOT NULL,   -- Verification, PasswordReset, SessionStarted, ...
    Status     NVARCHAR(20)  NOT NULL DEFAULT 'Sent' CHECK (Status IN ('Sent','Failed')),
    Error      NVARCHAR(2000) NULL,
    CreatedAt  DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_EmailLogs_CreatedAt ON EmailLogs(CreatedAt);
CREATE INDEX IX_EmailLogs_Status ON EmailLogs(Status);

CREATE TABLE AuthEvents (
    AuthEventId INT IDENTITY(1,1) PRIMARY KEY,
    UserId      INT NULL,                 -- nullable snapshot, no FK so events survive account deletion
    Email       NVARCHAR(256) NULL,
    EventType   NVARCHAR(32) NOT NULL CHECK (EventType IN ('LoginSuccess','LoginFailed','PasswordResetRequested','PasswordResetCompleted','OAuthSuccess','OAuthFailure')),
    Provider    NVARCHAR(32) NULL,
    IpAddress   NVARCHAR(64) NULL,
    CreatedAt   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_AuthEvents_CreatedAt ON AuthEvents(CreatedAt);
CREATE INDEX IX_AuthEvents_EventType ON AuthEvents(EventType);
CREATE INDEX IX_AuthEvents_Provider ON AuthEvents(Provider);

CREATE TABLE Reports (
    ReportId         INT IDENTITY(1,1) PRIMARY KEY,
    ReporterId       INT NOT NULL,         -- snapshot, no FK so reports survive account deletion
    TargetType       NVARCHAR(32) NOT NULL,
    TargetId         INT NOT NULL,
    Reason           NVARCHAR(200) NOT NULL,
    Details          NVARCHAR(2000) NULL,
    Status           NVARCHAR(16) NOT NULL DEFAULT 'Open' CHECK (Status IN ('Open','Resolved','Dismissed')),
    ResolutionNote   NVARCHAR(2000) NULL,
    ResolvedByUserId INT NULL,
    CreatedAt        DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ResolvedAt       DATETIME2 NULL
);
CREATE INDEX IX_Reports_Status ON Reports(Status);
CREATE INDEX IX_Reports_CreatedAt ON Reports(CreatedAt);
CREATE INDEX IX_Reports_Target ON Reports(TargetType, TargetId);
```

---

## Identifier change: `UserId` is now a string

`Users.UserId` is `nvarchar(450)` (a GUID string generated in code, `ValueGeneratedNever`), 450 chars matching ASP.NET Core Identity's key size so a later Identity adoption needs no key change.
Every column that references a user is `nvarchar(450)`: `ExternalLogins.UserId`, `UserTokens.UserId`, `Tasks.UserId`, `Goals.UserId`, `LibraryItems.UserId`, `Notifications.UserId`, `TeamMembers.UserId`, `TeamInvitations.UserId`, `SessionParticipants.UserId`, `Teams.OwnerId`, `TeamMessages.SenderId`, `FocusSessions.StartedBy`, `FocusSessions.HostUserId`, plus the snapshot columns `AuditLogs.AdminUserId`, `AuthEvents.UserId`, `Reports.ReporterId`, `Reports.ResolvedByUserId` (no FK, so history survives account deletion).
The previous int-based migrations were removed; create a fresh `InitialCreate` (see README setup notes). `Seed/DemoSeed.sql` and `docs/schema.sql` were updated for string ids.


---

## Admin & moderation tables (implemented)

The admin module extends `Reports` and adds the following tables. All user foreign keys are `nvarchar(450)` and use `ON DELETE NO ACTION` where moderation evidence must survive account deletion.

| Table | Purpose | Key columns |
|---|---|---|
| `Reports` | User-submitted report of a message, user or team | `ReporterId`, `ReportedUserId`, `MessageId`, `TeamId`, `TargetType`, `Reason`, `Status`, `AdminDecision`, `AdminReason`, `ReviewedByUserId`, `ResolvedByUserId`, timestamps |
| `ModerationCases` | One resolved case per confirmed violation | `UserId`, `TeamId?`, `ReportId?`, `Status`, `Summary`, `OpenedAt`, `ClosedAt` |
| `UserWarnings` | Numbered warning or strike | `UserId`, `ModerationCaseId`, `WarningNumber`, `ViolationType`, `IsStrike`, `Reason`, `EvidenceReference`, `Status`, `IssuedByUserId`, `IssuedAt` |
| `UserRestrictions` | Suspension or ban | `UserId`, `Type` (`Suspension`/`Ban`/`FeatureRestriction`), `Reason`, `ReportReference`, `IssuedByUserId`, `IssuedAt`, `ExpiresAt`, `IsActive`, `RevokedAt`, `RevokedByUserId` |
| `ModerationAppeals` | Appeal against a warning or restriction | `UserId`, `WarningId?`, `RestrictionId?`, `Reason`, `Status`, `ReviewedByUserId`, `ReviewedAt`, `DecisionReason` |
| `MessageInspections` | Audited access to reported message content | `AdminUserId`, `ReportId`, `MessageId`, `ReviewReason`, `AccessedAt` |

`Teams` gains `IsLocked`, `LockReason`, `LockedAt` and `IsOwnerless`. The `Reports` status check constraint now covers `Pending`, `UnderReview`, `Resolved`, `Dismissed`, `Escalated` and `Open`.

Migration: `20261204050152_AdminModeration`, applied after `InitialCreate` (string user ids) and the empty `InitialAdminDash` marker. `20261204053731_AddAudienceAnalytics` adds `PageVisits` for real audience/geography analytics. The obsolete int-id migration set was removed so a fresh database can be created without an identity-column conversion.
