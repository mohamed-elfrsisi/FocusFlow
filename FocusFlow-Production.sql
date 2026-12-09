IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [AuditLogId] int NOT NULL IDENTITY,
        [AdminUserId] nvarchar(450) NULL,
        [AdminEmail] nvarchar(256) NOT NULL,
        [Action] nvarchar(100) NOT NULL,
        [TargetType] nvarchar(50) NOT NULL,
        [TargetId] nvarchar(100) NULL,
        [Details] nvarchar(2000) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([AuditLogId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [AuthEvents] (
        [AuthEventId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NULL,
        [Email] nvarchar(256) NULL,
        [EventType] nvarchar(32) NOT NULL,
        [Provider] nvarchar(32) NULL,
        [IpAddress] nvarchar(64) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_AuthEvents] PRIMARY KEY ([AuthEventId]),
        CONSTRAINT [CK_AuthEvents_EventType] CHECK ([EventType] IN ('LoginSuccess','LoginFailed','PasswordResetRequested','PasswordResetCompleted','OAuthSuccess','OAuthFailure'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [EmailLogs] (
        [EmailLogId] int NOT NULL IDENTITY,
        [ToEmail] nvarchar(256) NOT NULL,
        [Subject] nvarchar(300) NOT NULL,
        [Type] nvarchar(50) NOT NULL,
        [Status] nvarchar(20) NOT NULL DEFAULT ('Sent'),
        [Error] nvarchar(2000) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_EmailLogs] PRIMARY KEY ([EmailLogId]),
        CONSTRAINT [CK_EmailLogs_Status] CHECK ([Status] IN ('Sent','Failed'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [Reports] (
        [ReportId] int NOT NULL IDENTITY,
        [ReporterId] nvarchar(450) NOT NULL,
        [TargetType] nvarchar(32) NOT NULL,
        [TargetId] int NOT NULL,
        [Reason] nvarchar(200) NOT NULL,
        [Details] nvarchar(2000) NULL,
        [Status] nvarchar(16) NOT NULL DEFAULT ('Open'),
        [ResolutionNote] nvarchar(2000) NULL,
        [ResolvedByUserId] nvarchar(450) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [ResolvedAt] datetime2 NULL,
        CONSTRAINT [PK_Reports] PRIMARY KEY ([ReportId]),
        CONSTRAINT [CK_Reports_Status] CHECK ([Status] IN ('Open','Resolved','Dismissed'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [UserId] nvarchar(450) NOT NULL,
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [PasswordHash] nvarchar(512) NOT NULL,
        [EmailVerified] bit NOT NULL DEFAULT CAST(0 AS bit),
        [EmailVerifiedAt] datetime2 NULL,
        [Role] nvarchar(10) NOT NULL DEFAULT ('User'),
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [LastLoginAt] datetime2 NULL,
        [LastActiveAt] datetime2 NULL,
        [ProfileImage] nvarchar(500) NULL,
        [EmailNotificationsEnabled] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Users] PRIMARY KEY ([UserId]),
        CONSTRAINT [UQ_Users_Email] UNIQUE ([Email]),
        CONSTRAINT [CK_Users_Role] CHECK ([Role] IN ('User','Admin'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [ExternalLogins] (
        [ExternalLoginId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [Provider] nvarchar(32) NOT NULL,
        [ProviderKey] nvarchar(256) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ExternalLogins] PRIMARY KEY ([ExternalLoginId]),
        CONSTRAINT [FK_ExternalLogins_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [Goals] (
        [GoalId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [GoalType] nvarchar(6) NOT NULL,
        [TargetTasks] int NOT NULL,
        [StartDate] date NOT NULL DEFAULT (CAST(SYSUTCDATETIME() AS DATE)),
        CONSTRAINT [PK_Goals] PRIMARY KEY ([GoalId]),
        CONSTRAINT [UQ_Goals_User_Type] UNIQUE ([UserId], [GoalType]),
        CONSTRAINT [CK_Goals_GoalType] CHECK ([GoalType] IN ('Daily','Weekly')),
        CONSTRAINT [CK_Goals_TargetTasks] CHECK ([TargetTasks] > 0),
        CONSTRAINT [FK_Goals_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [LibraryItems] (
        [ItemId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ItemName] nvarchar(150) NOT NULL,
        [FilePath] nvarchar(500) NOT NULL,
        [FileType] nvarchar(20) NOT NULL,
        [FileSize] bigint NOT NULL,
        [UploadedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_LibraryItems] PRIMARY KEY ([ItemId]),
        CONSTRAINT [FK_LibraryItems_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [Notifications] (
        [NotificationId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [NotifType] nvarchar(20) NOT NULL,
        [Message] nvarchar(300) NOT NULL,
        [ReferenceId] int NULL,
        [IsRead] bit NOT NULL DEFAULT CAST(0 AS bit),
        [IsEmailed] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([NotificationId]),
        CONSTRAINT [CK_Notifications_NotifType] CHECK ([NotifType] IN ('SessionStarted','JoinRequest','RequestAccepted','RequestRejected','Announcement')),
        CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [Tasks] (
        [TaskId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Priority] nvarchar(6) NOT NULL,
        [DueDate] date NOT NULL,
        [IsDone] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CompletedAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Tasks] PRIMARY KEY ([TaskId]),
        CONSTRAINT [CK_Tasks_Priority] CHECK ([Priority] IN ('High','Medium','Low')),
        CONSTRAINT [FK_Tasks_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [Teams] (
        [TeamId] int NOT NULL IDENTITY,
        [TeamName] nvarchar(80) NOT NULL,
        [OwnerId] nvarchar(450) NOT NULL,
        [StudyMode] nvarchar(10) NOT NULL,
        [JoinToken] nvarchar(64) NOT NULL,
        [AccessMode] nvarchar(6) NOT NULL DEFAULT ('Closed'),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Teams] PRIMARY KEY ([TeamId]),
        CONSTRAINT [UQ_Teams_Name] UNIQUE ([TeamName]),
        CONSTRAINT [UQ_Teams_Token] UNIQUE ([JoinToken]),
        CONSTRAINT [CK_Teams_AccessMode] CHECK ([AccessMode] IN ('Open','Closed')),
        CONSTRAINT [CK_Teams_StudyMode] CHECK ([StudyMode] IN ('Pomodoro','Normal')),
        CONSTRAINT [FK_Teams_Users_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [UserTokens] (
        [TokenId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [TokenHash] nvarchar(128) NOT NULL,
        [TokenType] nvarchar(10) NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [IsUsed] bit NOT NULL DEFAULT CAST(0 AS bit),
        CONSTRAINT [PK_UserTokens] PRIMARY KEY ([TokenId]),
        CONSTRAINT [CK_UserTokens_TokenType] CHECK ([TokenType] IN ('Verify','Reset')),
        CONSTRAINT [FK_UserTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [FocusSessions] (
        [SessionId] int NOT NULL IDENTITY,
        [StartedBy] nvarchar(450) NOT NULL,
        [TeamId] int NULL,
        [TimerMode] nvarchar(10) NOT NULL,
        [FocusMinutes] int NOT NULL DEFAULT 25,
        [BreakMinutes] int NOT NULL DEFAULT 5,
        [LongBreakMinutes] int NOT NULL DEFAULT 15,
        [Status] nvarchar(10) NOT NULL DEFAULT ('Active'),
        [CurrentPhase] nvarchar(10) NOT NULL DEFAULT ('Focus'),
        [PhaseStartedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CompletedFocusCycles] int NOT NULL DEFAULT 0,
        [IsPaused] bit NOT NULL DEFAULT CAST(0 AS bit),
        [PausedElapsedSeconds] int NOT NULL DEFAULT 0,
        [HostUserId] nvarchar(450) NULL,
        [StartedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [EndedAt] datetime2 NULL,
        CONSTRAINT [PK_FocusSessions] PRIMARY KEY ([SessionId]),
        CONSTRAINT [CK_FocusSessions_CurrentPhase] CHECK ([CurrentPhase] IN ('Focus','Break','LongBreak')),
        CONSTRAINT [CK_FocusSessions_Status] CHECK ([Status] IN ('Active','Closed')),
        CONSTRAINT [CK_FocusSessions_TimerMode] CHECK ([TimerMode] IN ('Pomodoro','Normal')),
        CONSTRAINT [FK_FocusSessions_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([TeamId]) ON DELETE CASCADE,
        CONSTRAINT [FK_FocusSessions_Users_HostUserId] FOREIGN KEY ([HostUserId]) REFERENCES [Users] ([UserId]),
        CONSTRAINT [FK_FocusSessions_Users_StartedBy] FOREIGN KEY ([StartedBy]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [TeamInvitations] (
        [InvitationId] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Source] nvarchar(6) NOT NULL,
        [Status] nvarchar(8) NOT NULL DEFAULT ('Pending'),
        [RequestedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [RespondedAt] datetime2 NULL,
        CONSTRAINT [PK_TeamInvitations] PRIMARY KEY ([InvitationId]),
        CONSTRAINT [CK_TeamInvitations_Source] CHECK ([Source] IN ('Search','Link')),
        CONSTRAINT [CK_TeamInvitations_Status] CHECK ([Status] IN ('Pending','Accepted','Rejected')),
        CONSTRAINT [FK_TeamInvitations_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([TeamId]) ON DELETE CASCADE,
        CONSTRAINT [FK_TeamInvitations_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [TeamMembers] (
        [TeamMemberId] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Role] nvarchar(6) NOT NULL,
        [JoinedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [TotalCompleted] int NOT NULL DEFAULT 0,
        CONSTRAINT [PK_TeamMembers] PRIMARY KEY ([TeamMemberId]),
        CONSTRAINT [UQ_TeamMembers] UNIQUE ([TeamId], [UserId]),
        CONSTRAINT [CK_TeamMembers_Role] CHECK ([Role] IN ('Owner','Member')),
        CONSTRAINT [FK_TeamMembers_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([TeamId]) ON DELETE CASCADE,
        CONSTRAINT [FK_TeamMembers_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [TeamMessages] (
        [MessageId] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [SenderId] nvarchar(450) NOT NULL,
        [Content] nvarchar(1000) NOT NULL,
        [SentAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_TeamMessages] PRIMARY KEY ([MessageId]),
        CONSTRAINT [FK_TeamMessages_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([TeamId]) ON DELETE CASCADE,
        CONSTRAINT [FK_TeamMessages_Users_SenderId] FOREIGN KEY ([SenderId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [TeamTasks] (
        [TeamTaskId] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Priority] nvarchar(6) NOT NULL,
        [IsDone] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CompletedAt] datetime2 NULL,
        CONSTRAINT [PK_TeamTasks] PRIMARY KEY ([TeamTaskId]),
        CONSTRAINT [CK_TeamTasks_Priority] CHECK ([Priority] IN ('High','Medium','Low')),
        CONSTRAINT [FK_TeamTasks_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([TeamId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [SessionParticipants] (
        [ParticipantId] int NOT NULL IDENTITY,
        [SessionId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [JoinedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [LeftAt] datetime2 NULL,
        [TasksCompleted] int NOT NULL DEFAULT 0,
        [SessionRank] int NULL,
        CONSTRAINT [PK_SessionParticipants] PRIMARY KEY ([ParticipantId]),
        CONSTRAINT [UQ_SessionParticipants] UNIQUE ([SessionId], [UserId]),
        CONSTRAINT [FK_SessionParticipants_FocusSessions_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [FocusSessions] ([SessionId]) ON DELETE CASCADE,
        CONSTRAINT [FK_SessionParticipants_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE TABLE [SessionTasks] (
        [ParticipantId] int NOT NULL,
        [TaskId] int NOT NULL,
        [IsChecked] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CheckedAt] datetime2 NULL,
        CONSTRAINT [PK_SessionTasks] PRIMARY KEY ([ParticipantId], [TaskId]),
        CONSTRAINT [FK_SessionTasks_SessionParticipants_ParticipantId] FOREIGN KEY ([ParticipantId]) REFERENCES [SessionParticipants] ([ParticipantId]) ON DELETE CASCADE,
        CONSTRAINT [FK_SessionTasks_Tasks_TaskId] FOREIGN KEY ([TaskId]) REFERENCES [Tasks] ([TaskId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_Action] ON [AuditLogs] ([Action]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_Admin] ON [AuditLogs] ([AdminUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_CreatedAt] ON [AuditLogs] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_Target] ON [AuditLogs] ([TargetType], [TargetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuthEvents_CreatedAt] ON [AuthEvents] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuthEvents_EventType] ON [AuthEvents] ([EventType]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuthEvents_Provider] ON [AuthEvents] ([Provider]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EmailLogs_CreatedAt] ON [EmailLogs] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EmailLogs_Status] ON [EmailLogs] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExternalLogins_UserId] ON [ExternalLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UQ_ExternalLogins_Provider_Key] ON [ExternalLogins] ([Provider], [ProviderKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_FocusSessions_HostUserId] ON [FocusSessions] ([HostUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_FocusSessions_StartedBy] ON [FocusSessions] ([StartedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_FocusSessions_OneActivePerTeam] ON [FocusSessions] ([TeamId]) WHERE [Status] = ''Active'' AND [TeamId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Library_User] ON [LibraryItems] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Notifications_User] ON [Notifications] ([UserId], [IsRead]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Reports_CreatedAt] ON [Reports] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Reports_Status] ON [Reports] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Reports_Target] ON [Reports] ([TargetType], [TargetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SessionParticipants_UserId] ON [SessionParticipants] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SessionTasks_TaskId] ON [SessionTasks] ([TaskId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Tasks_User_Completed] ON [Tasks] ([UserId], [CompletedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Tasks_User_Due] ON [Tasks] ([UserId], [DueDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TeamInvitations_UserId] ON [TeamInvitations] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_TeamInvitations_Pending] ON [TeamInvitations] ([TeamId], [UserId]) WHERE [Status] = ''Pending''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TeamMembers_User] ON [TeamMembers] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TeamMessages_SenderId] ON [TeamMessages] ([SenderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TeamMessages_Team_Sent] ON [TeamMessages] ([TeamId], [SentAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Teams_OwnerId] ON [Teams] ([OwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TeamTasks_TeamId] ON [TeamTasks] ([TeamId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Users_IsActive] ON [Users] ([IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Users_Role] ON [Users] ([Role]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserTokens_Hash] ON [UserTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserTokens_UserId] ON [UserTokens] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040114_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204040114_InitialCreate', N'11.0.0');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204040436_InitialAdminDash'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204040436_InitialAdminDash', N'11.0.0');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] DROP CONSTRAINT [CK_Reports_Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Teams] ADD [IsLocked] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Teams] ADD [IsOwnerless] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Teams] ADD [LockReason] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Teams] ADD [LockedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    DROP INDEX [IX_Reports_Target] ON [Reports];
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME(OBJECT_NAME([c].[default_object_id]))
    FROM [sys].[columns] [c]
    WHERE [c].[object_id] = OBJECT_ID(N'[Reports]') AND [c].[name] = N'TargetType';
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Reports] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Reports] ALTER COLUMN [TargetType] nvarchar(16) NOT NULL;
    CREATE INDEX [IX_Reports_Target] ON [Reports] ([TargetType], [TargetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME(OBJECT_NAME([c].[default_object_id]))
    FROM [sys].[columns] [c]
    WHERE [c].[object_id] = OBJECT_ID(N'[Reports]') AND [c].[name] = N'Status';
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Reports] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Reports] ADD DEFAULT ('Pending') FOR [Status];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] ADD [AdminDecision] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] ADD [AdminReason] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] ADD [MessageId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] ADD [ReportedUserId] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] ADD [ReviewedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] ADD [ReviewedByUserId] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] ADD [TeamId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE TABLE [MessageInspections] (
        [MessageInspectionId] int NOT NULL IDENTITY,
        [AdminUserId] nvarchar(450) NOT NULL,
        [ReportId] int NULL,
        [MessageId] int NOT NULL,
        [ReviewReason] nvarchar(500) NOT NULL,
        [AccessedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_MessageInspections] PRIMARY KEY ([MessageInspectionId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE TABLE [ModerationCases] (
        [ModerationCaseId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [TeamId] int NULL,
        [ReportId] int NULL,
        [Status] nvarchar(16) NOT NULL DEFAULT ('Open'),
        [Summary] nvarchar(2000) NOT NULL,
        [OpenedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [ClosedAt] datetime2 NULL,
        CONSTRAINT [PK_ModerationCases] PRIMARY KEY ([ModerationCaseId]),
        CONSTRAINT [CK_ModerationCases_Status] CHECK ([Status] IN ('Open','UnderReview','Resolved','Dismissed','Escalated')),
        CONSTRAINT [FK_ModerationCases_Reports_ReportId] FOREIGN KEY ([ReportId]) REFERENCES [Reports] ([ReportId]),
        CONSTRAINT [FK_ModerationCases_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([TeamId]),
        CONSTRAINT [FK_ModerationCases_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE TABLE [UserRestrictions] (
        [UserRestrictionId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [Type] nvarchar(16) NOT NULL,
        [Reason] nvarchar(2000) NOT NULL,
        [ReportId] int NULL,
        [IssuedByUserId] nvarchar(450) NOT NULL,
        [IssuedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [ExpiresAt] datetime2 NULL,
        [IsActive] bit NOT NULL,
        [RevokedAt] datetime2 NULL,
        [RevokedByUserId] nvarchar(450) NULL,
        CONSTRAINT [PK_UserRestrictions] PRIMARY KEY ([UserRestrictionId]),
        CONSTRAINT [CK_UserRestrictions_Type] CHECK ([Type] IN ('Suspension','Ban')),
        CONSTRAINT [FK_UserRestrictions_Reports_ReportId] FOREIGN KEY ([ReportId]) REFERENCES [Reports] ([ReportId]),
        CONSTRAINT [FK_UserRestrictions_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE TABLE [UserWarnings] (
        [UserWarningId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ModerationCaseId] int NOT NULL,
        [WarningNumber] int NOT NULL,
        [ViolationType] nvarchar(32) NOT NULL,
        [IsStrike] bit NOT NULL,
        [Reason] nvarchar(2000) NOT NULL,
        [EvidenceReference] nvarchar(500) NULL,
        [IssuedByUserId] nvarchar(450) NOT NULL,
        [IssuedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [Status] nvarchar(16) NOT NULL DEFAULT ('Active'),
        [CancellationReason] nvarchar(2000) NULL,
        [CancelledAt] datetime2 NULL,
        [ReportId] int NULL,
        CONSTRAINT [PK_UserWarnings] PRIMARY KEY ([UserWarningId]),
        CONSTRAINT [CK_UserWarnings_Status] CHECK ([Status] IN ('Active','Cancelled','Reversed')),
        CONSTRAINT [FK_UserWarnings_ModerationCases_ModerationCaseId] FOREIGN KEY ([ModerationCaseId]) REFERENCES [ModerationCases] ([ModerationCaseId]),
        CONSTRAINT [FK_UserWarnings_Reports_ReportId] FOREIGN KEY ([ReportId]) REFERENCES [Reports] ([ReportId]),
        CONSTRAINT [FK_UserWarnings_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE TABLE [ModerationAppeals] (
        [ModerationAppealId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [UserWarningId] int NULL,
        [UserRestrictionId] int NULL,
        [Reason] nvarchar(2000) NOT NULL,
        [Status] nvarchar(16) NOT NULL DEFAULT ('Pending'),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [ReviewedByUserId] nvarchar(450) NULL,
        [ReviewedAt] datetime2 NULL,
        [DecisionReason] nvarchar(2000) NULL,
        CONSTRAINT [PK_ModerationAppeals] PRIMARY KEY ([ModerationAppealId]),
        CONSTRAINT [CK_ModerationAppeals_Status] CHECK ([Status] IN ('Pending','UnderReview','Approved','Rejected')),
        CONSTRAINT [FK_ModerationAppeals_UserRestrictions_UserRestrictionId] FOREIGN KEY ([UserRestrictionId]) REFERENCES [UserRestrictions] ([UserRestrictionId]),
        CONSTRAINT [FK_ModerationAppeals_UserWarnings_UserWarningId] FOREIGN KEY ([UserWarningId]) REFERENCES [UserWarnings] ([UserWarningId]),
        CONSTRAINT [FK_ModerationAppeals_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_Reports_MessageId] ON [Reports] ([MessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_Reports_ReportedUser] ON [Reports] ([ReportedUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_Reports_ReporterId] ON [Reports] ([ReporterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_Reports_Team] ON [Reports] ([TeamId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    EXEC(N'ALTER TABLE [Reports] ADD CONSTRAINT [CK_Reports_Status] CHECK ([Status] IN (''Pending'',''UnderReview'',''Resolved'',''Dismissed'',''Escalated'',''Open''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_MessageInspections_AccessedAt] ON [MessageInspections] ([AccessedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_MessageInspections_Admin] ON [MessageInspections] ([AdminUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_MessageInspections_Report] ON [MessageInspections] ([ReportId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_ModerationAppeals_Status] ON [ModerationAppeals] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_ModerationAppeals_User] ON [ModerationAppeals] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_ModerationAppeals_UserRestrictionId] ON [ModerationAppeals] ([UserRestrictionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_ModerationAppeals_UserWarningId] ON [ModerationAppeals] ([UserWarningId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_ModerationCases_ReportId] ON [ModerationCases] ([ReportId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_ModerationCases_Status] ON [ModerationCases] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_ModerationCases_TeamId] ON [ModerationCases] ([TeamId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_ModerationCases_User] ON [ModerationCases] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_UserRestrictions_ReportId] ON [UserRestrictions] ([ReportId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_UserRestrictions_TypeActive] ON [UserRestrictions] ([Type], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_UserRestrictions_User] ON [UserRestrictions] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_UserWarnings_Case] ON [UserWarnings] ([ModerationCaseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_UserWarnings_ReportId] ON [UserWarnings] ([ReportId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_UserWarnings_Status] ON [UserWarnings] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    CREATE INDEX [IX_UserWarnings_User] ON [UserWarnings] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] ADD CONSTRAINT [FK_Reports_TeamMessages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [TeamMessages] ([MessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] ADD CONSTRAINT [FK_Reports_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([TeamId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] ADD CONSTRAINT [FK_Reports_Users_ReportedUserId] FOREIGN KEY ([ReportedUserId]) REFERENCES [Users] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    ALTER TABLE [Reports] ADD CONSTRAINT [FK_Reports_Users_ReporterId] FOREIGN KEY ([ReporterId]) REFERENCES [Users] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204050152_AdminModeration'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204050152_AdminModeration', N'11.0.0');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204053731_AddAudienceAnalytics'
)
BEGIN
    CREATE TABLE [PageVisits] (
        [PageVisitId] bigint NOT NULL IDENTITY,
        [UserId] nvarchar(450) NULL,
        [Path] nvarchar(300) NOT NULL,
        [IpHash] nvarchar(64) NULL,
        [CountryCode] nvarchar(2) NULL,
        [CountryName] nvarchar(100) NULL,
        [Region] nvarchar(120) NULL,
        [City] nvarchar(120) NULL,
        [DeviceType] nvarchar(20) NULL,
        [Browser] nvarchar(30) NULL,
        [Referrer] nvarchar(500) NULL,
        [VisitedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PageVisits] PRIMARY KEY ([PageVisitId]),
        CONSTRAINT [FK_PageVisits_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE SET NULL
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204053731_AddAudienceAnalytics'
)
BEGIN
    CREATE INDEX [IX_PageVisits_CountryCode] ON [PageVisits] ([CountryCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204053731_AddAudienceAnalytics'
)
BEGIN
    CREATE INDEX [IX_PageVisits_IpHash] ON [PageVisits] ([IpHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204053731_AddAudienceAnalytics'
)
BEGIN
    CREATE INDEX [IX_PageVisits_UserId] ON [PageVisits] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204053731_AddAudienceAnalytics'
)
BEGIN
    CREATE INDEX [IX_PageVisits_VisitedAt] ON [PageVisits] ([VisitedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204053731_AddAudienceAnalytics'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204053731_AddAudienceAnalytics', N'11.0.0');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    ALTER TABLE [Notifications] DROP CONSTRAINT [CK_Notifications_NotifType];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    ALTER TABLE [Users] ADD [Nickname] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    ALTER TABLE [TeamMembers] ADD [MutedUntil] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE TABLE [ChannelCategories] (
        [CategoryId] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [Name] nvarchar(60) NOT NULL,
        [Position] int NOT NULL DEFAULT 0,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ChannelCategories] PRIMARY KEY ([CategoryId]),
        CONSTRAINT [FK_ChannelCategories_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([TeamId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE TABLE [DirectConversations] (
        [ConversationId] int NOT NULL IDENTITY,
        [UserLowId] nvarchar(450) NOT NULL,
        [UserHighId] nvarchar(450) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [LastMessageAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_DirectConversations] PRIMARY KEY ([ConversationId]),
        CONSTRAINT [FK_DirectConversations_Users_UserHighId] FOREIGN KEY ([UserHighId]) REFERENCES [Users] ([UserId]),
        CONSTRAINT [FK_DirectConversations_Users_UserLowId] FOREIGN KEY ([UserLowId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE TABLE [Friendships] (
        [FriendshipId] int NOT NULL IDENTITY,
        [RequesterId] nvarchar(450) NOT NULL,
        [AddresseeId] nvarchar(450) NOT NULL,
        [Status] nvarchar(10) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [RespondedAt] datetime2 NULL,
        CONSTRAINT [PK_Friendships] PRIMARY KEY ([FriendshipId]),
        CONSTRAINT [CK_Friendships_Status] CHECK ([Status] IN ('Pending','Accepted','Declined')),
        CONSTRAINT [FK_Friendships_Users_AddresseeId] FOREIGN KEY ([AddresseeId]) REFERENCES [Users] ([UserId]),
        CONSTRAINT [FK_Friendships_Users_RequesterId] FOREIGN KEY ([RequesterId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE TABLE [PlatformSettings] (
        [PlatformSettingId] int NOT NULL IDENTITY,
        [Key] nvarchar(100) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [UpdatedByUserId] nvarchar(450) NULL,
        CONSTRAINT [PK_PlatformSettings] PRIMARY KEY ([PlatformSettingId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE TABLE [SpamIncidents] (
        [IncidentId] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [ChannelId] int NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Reason] nvarchar(20) NOT NULL,
        [Action] nvarchar(10) NOT NULL,
        [ContentSample] nvarchar(200) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_SpamIncidents] PRIMARY KEY ([IncidentId]),
        CONSTRAINT [FK_SpamIncidents_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([TeamId]) ON DELETE CASCADE,
        CONSTRAINT [FK_SpamIncidents_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE TABLE [TeamChannels] (
        [ChannelId] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [CategoryId] int NULL,
        [Name] nvarchar(60) NOT NULL,
        [Topic] nvarchar(250) NULL,
        [Type] nvarchar(10) NOT NULL,
        [Position] int NOT NULL DEFAULT 0,
        [CreatedById] nvarchar(450) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_TeamChannels] PRIMARY KEY ([ChannelId]),
        CONSTRAINT [CK_TeamChannels_Type] CHECK ([Type] IN ('Text','Voice')),
        CONSTRAINT [FK_TeamChannels_ChannelCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [ChannelCategories] ([CategoryId]),
        CONSTRAINT [FK_TeamChannels_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([TeamId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE TABLE [DirectMessages] (
        [DirectMessageId] int NOT NULL IDENTITY,
        [ConversationId] int NOT NULL,
        [SenderId] nvarchar(450) NOT NULL,
        [Content] nvarchar(2000) NOT NULL,
        [SentAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [ReadAt] datetime2 NULL,
        CONSTRAINT [PK_DirectMessages] PRIMARY KEY ([DirectMessageId]),
        CONSTRAINT [FK_DirectMessages_DirectConversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [DirectConversations] ([ConversationId]) ON DELETE CASCADE,
        CONSTRAINT [FK_DirectMessages_Users_SenderId] FOREIGN KEY ([SenderId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE TABLE [ChannelThreads] (
        [ThreadId] int NOT NULL IDENTITY,
        [ChannelId] int NOT NULL,
        [RootMessageId] int NOT NULL,
        [Title] nvarchar(100) NOT NULL,
        [CreatedById] nvarchar(450) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [LastActivityAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [IsArchived] bit NOT NULL DEFAULT CAST(0 AS bit),
        CONSTRAINT [PK_ChannelThreads] PRIMARY KEY ([ThreadId]),
        CONSTRAINT [FK_ChannelThreads_TeamChannels_ChannelId] FOREIGN KEY ([ChannelId]) REFERENCES [TeamChannels] ([ChannelId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ChannelThreads_Users_CreatedById] FOREIGN KEY ([CreatedById]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE TABLE [ChannelMessages] (
        [MessageId] int NOT NULL IDENTITY,
        [ChannelId] int NOT NULL,
        [ThreadId] int NULL,
        [SenderId] nvarchar(450) NOT NULL,
        [Content] nvarchar(2000) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [EditedAt] datetime2 NULL,
        [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
        CONSTRAINT [PK_ChannelMessages] PRIMARY KEY ([MessageId]),
        CONSTRAINT [FK_ChannelMessages_ChannelThreads_ThreadId] FOREIGN KEY ([ThreadId]) REFERENCES [ChannelThreads] ([ThreadId]),
        CONSTRAINT [FK_ChannelMessages_TeamChannels_ChannelId] FOREIGN KEY ([ChannelId]) REFERENCES [TeamChannels] ([ChannelId]) ON DELETE CASCADE,
        CONSTRAINT [FK_ChannelMessages_Users_SenderId] FOREIGN KEY ([SenderId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE TABLE [MessageReactions] (
        [ReactionId] int NOT NULL IDENTITY,
        [MessageId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Emoji] nvarchar(32) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_MessageReactions] PRIMARY KEY ([ReactionId]),
        CONSTRAINT [FK_MessageReactions_ChannelMessages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [ChannelMessages] ([MessageId]) ON DELETE CASCADE,
        CONSTRAINT [FK_MessageReactions_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Users_Nickname] ON [Users] ([Nickname]) WHERE [Nickname] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    EXEC(N'ALTER TABLE [Notifications] ADD CONSTRAINT [CK_Notifications_NotifType] CHECK ([NotifType] IN (''SessionStarted'',''JoinRequest'',''RequestAccepted'',''RequestRejected'',''Announcement'',''Mention'',''ThreadReply'',''DirectMessage'',''FriendRequest'',''FriendAccepted'',''SpamMuted''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_ChannelCategories_Team_Position] ON [ChannelCategories] ([TeamId], [Position]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_ChannelMessages_Channel_Thread_Id] ON [ChannelMessages] ([ChannelId], [ThreadId], [MessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_ChannelMessages_Sender_Created] ON [ChannelMessages] ([SenderId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_ChannelMessages_ThreadId] ON [ChannelMessages] ([ThreadId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_ChannelThreads_Channel_Activity] ON [ChannelThreads] ([ChannelId], [LastActivityAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_ChannelThreads_CreatedById] ON [ChannelThreads] ([CreatedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ChannelThreads_RootMessage] ON [ChannelThreads] ([RootMessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_DirectConversations_High] ON [DirectConversations] ([UserHighId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE UNIQUE INDEX [UX_DirectConversations_Pair] ON [DirectConversations] ([UserLowId], [UserHighId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_DirectMessages_Conversation_Id] ON [DirectMessages] ([ConversationId], [DirectMessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_DirectMessages_Sender_Sent] ON [DirectMessages] ([SenderId], [SentAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_Friendships_Addressee] ON [Friendships] ([AddresseeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Friendships_Pair] ON [Friendships] ([RequesterId], [AddresseeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_MessageReactions_UserId] ON [MessageReactions] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MessageReactions_Message_User_Emoji] ON [MessageReactions] ([MessageId], [UserId], [Emoji]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PlatformSettings_Key] ON [PlatformSettings] ([Key]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_SpamIncidents_Team_Created] ON [SpamIncidents] ([TeamId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_SpamIncidents_User_Team_Created] ON [SpamIncidents] ([UserId], [TeamId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_TeamChannels_CategoryId] ON [TeamChannels] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    CREATE INDEX [IX_TeamChannels_Team_Category_Position] ON [TeamChannels] ([TeamId], [CategoryId], [Position]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206055334_AddNicknameAndCommunity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206055334_AddNicknameAndCommunity', N'11.0.0');
END;

COMMIT;
GO

