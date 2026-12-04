-- Focus Flow - SQL Server schema (run once on an empty database "FocusFlowDb")
-- Conventions: PascalCase, INT IDENTITY keys (Users.UserId and every user reference is NVARCHAR(450)), UTC datetimes (DATETIME2), soft rules enforced by CHECK/UNIQUE.

CREATE TABLE Users (
    UserId          NVARCHAR(450) NOT NULL PRIMARY KEY,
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
    UserId      NVARCHAR(450)           NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    TokenHash   NVARCHAR(128) NOT NULL,
    TokenType   NVARCHAR(10)  NOT NULL CHECK (TokenType IN ('Verify','Reset')),
    ExpiresAt   DATETIME2     NOT NULL,
    IsUsed      BIT           NOT NULL DEFAULT 0
);
CREATE INDEX IX_UserTokens_Hash ON UserTokens(TokenHash);

CREATE TABLE Tasks (
    TaskId       INT IDENTITY(1,1) PRIMARY KEY,
    UserId       NVARCHAR(450)           NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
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
    UserId       NVARCHAR(450) NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
    GoalType     NVARCHAR(6) NOT NULL CHECK (GoalType IN ('Daily','Weekly')),
    TargetTasks  INT NOT NULL CHECK (TargetTasks > 0),
    StartDate    DATE NOT NULL DEFAULT CAST(SYSUTCDATETIME() AS DATE),
    CONSTRAINT UQ_Goals_User_Type UNIQUE (UserId, GoalType)
);

CREATE TABLE LibraryItems (
    ItemId      INT IDENTITY(1,1) PRIMARY KEY,
    UserId      NVARCHAR(450) NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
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
    OwnerId     NVARCHAR(450)           NOT NULL REFERENCES Users(UserId),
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
    UserId         NVARCHAR(450) NOT NULL REFERENCES Users(UserId),
    Role           NVARCHAR(6) NOT NULL CHECK (Role IN ('Owner','Member')),
    JoinedAt       DATETIME2   NOT NULL DEFAULT SYSUTCDATETIME(),
    TotalCompleted INT         NOT NULL DEFAULT 0,
    CONSTRAINT UQ_TeamMembers UNIQUE (TeamId, UserId)
);
CREATE INDEX IX_TeamMembers_User ON TeamMembers(UserId);

CREATE TABLE TeamInvitations (
    InvitationId INT IDENTITY(1,1) PRIMARY KEY,
    TeamId       INT NOT NULL REFERENCES Teams(TeamId) ON DELETE CASCADE,
    UserId       NVARCHAR(450) NOT NULL REFERENCES Users(UserId),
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
    SenderId   NVARCHAR(450) NOT NULL REFERENCES Users(UserId),
    Content    NVARCHAR(1000) NOT NULL,
    SentAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_TeamMessages_Team_Sent ON TeamMessages(TeamId, SentAt);

CREATE TABLE FocusSessions (
    SessionId          INT IDENTITY(1,1) PRIMARY KEY,
    StartedBy          NVARCHAR(450) NOT NULL REFERENCES Users(UserId),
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
    HostUserId         NVARCHAR(450) NULL REFERENCES Users(UserId),                     -- Team Owner or Acting Host
    StartedAt          DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    EndedAt            DATETIME2 NULL
);
CREATE UNIQUE INDEX UX_FocusSessions_OneActivePerTeam ON FocusSessions(TeamId) WHERE Status = 'Active' AND TeamId IS NOT NULL;

CREATE TABLE SessionParticipants (
    ParticipantId  INT IDENTITY(1,1) PRIMARY KEY,
    SessionId      INT NOT NULL REFERENCES FocusSessions(SessionId) ON DELETE CASCADE,
    UserId         NVARCHAR(450) NOT NULL REFERENCES Users(UserId),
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
    UserId         NVARCHAR(450) NOT NULL REFERENCES Users(UserId) ON DELETE CASCADE,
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
    AdminUserId NVARCHAR(450) NULL,                 -- nullable snapshot, no FK so logs survive account deletion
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
    UserId      NVARCHAR(450) NULL,                 -- nullable snapshot, no FK so events survive account deletion
    Email       NVARCHAR(256) NULL,
    EventType   NVARCHAR(32) NOT NULL CHECK (EventType IN ('LoginSuccess','LoginFailed','PasswordResetRequested','PasswordResetCompleted','OAuthSuccess','OAuthFailure')),
    Provider    NVARCHAR(32) NULL,
    IpAddress   NVARCHAR(64) NULL,
    CreatedAt   DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);
CREATE INDEX IX_AuthEvents_CreatedAt ON AuthEvents(CreatedAt);
CREATE INDEX IX_AuthEvents_EventType ON AuthEvents(EventType);
CREATE INDEX IX_AuthEvents_Provider ON AuthEvents(Provider);

CREATE TABLE PageVisits (
    PageVisitId BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserId      NVARCHAR(450) NULL,                 -- nullable; FK SetNull so visit history survives account deletion
    Path        NVARCHAR(300) NOT NULL,
    IpHash      NVARCHAR(64) NULL,                  -- SHA-256 hash only; raw IP is never persisted
    CountryCode NVARCHAR(2) NULL,
    CountryName NVARCHAR(100) NULL,
    Region      NVARCHAR(120) NULL,
    City        NVARCHAR(120) NULL,
    DeviceType  NVARCHAR(20) NULL,
    Browser     NVARCHAR(30) NULL,
    Referrer    NVARCHAR(500) NULL,
    VisitedAt   DATETIME2 NOT NULL,
    CONSTRAINT FK_PageVisits_Users_UserId FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE SET NULL
);
CREATE INDEX IX_PageVisits_VisitedAt ON PageVisits(VisitedAt);
CREATE INDEX IX_PageVisits_CountryCode ON PageVisits(CountryCode);
CREATE INDEX IX_PageVisits_UserId ON PageVisits(UserId);
CREATE INDEX IX_PageVisits_IpHash ON PageVisits(IpHash);

CREATE TABLE Reports (
    ReportId         INT IDENTITY(1,1) PRIMARY KEY,
    ReporterId       NVARCHAR(450) NOT NULL,         -- snapshot, no FK so reports survive account deletion
    TargetType       NVARCHAR(32) NOT NULL,
    TargetId         INT NOT NULL,
    Reason           NVARCHAR(200) NOT NULL,
    Details          NVARCHAR(2000) NULL,
    Status           NVARCHAR(16) NOT NULL DEFAULT 'Open' CHECK (Status IN ('Open','Resolved','Dismissed')),
    ResolutionNote   NVARCHAR(2000) NULL,
    ResolvedByUserId NVARCHAR(450) NULL,
    CreatedAt        DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ResolvedAt       DATETIME2 NULL
);
CREATE INDEX IX_Reports_Status ON Reports(Status);
CREATE INDEX IX_Reports_CreatedAt ON Reports(CreatedAt);
CREATE INDEX IX_Reports_Target ON Reports(TargetType, TargetId);
