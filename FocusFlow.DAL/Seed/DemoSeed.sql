/* ============================================================
   FocusFlow - full demo seed
   Target : SQL Server (FocusFlow_dev)
   Login  : every demo user has password  Demo123!
   Safety : runs in a transaction, cleans previous demo rows first.
   ============================================================ */

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Now datetime2 = SYSUTCDATETIME();
DECLARE @PasswordHash nvarchar(512) = N'AQAAAAIAAYagAAAAEFxmLNST9ngji9zUyMwxsclW663xE2b87hG2R/xtRClBAkx0MsjfpfdNdPBCXypSDQ==';

DECLARE @DemoEmails TABLE (Email nvarchar(256) NOT NULL PRIMARY KEY);
INSERT INTO @DemoEmails (Email) VALUES
    (N'alice@example.com'),
    (N'bob@example.com'),
    (N'carol@example.com'),
    (N'david@example.com'),
    (N'emma@example.com'),
    (N'frank@example.com'),
    (N'grace@example.com'),
    (N'henry@example.com');

DECLARE @DemoTeams TABLE (TeamName nvarchar(80) NOT NULL PRIMARY KEY);
INSERT INTO @DemoTeams (TeamName) VALUES
    (N'Pomodoro Pros'),
    (N'Quiet Study Room'),
    (N'Weekend Warriors');

BEGIN TRANSACTION;

/* ---------- 0. Clean previous demo data ---------- */
DELETE st
FROM SessionTasks st
JOIN SessionParticipants sp ON sp.ParticipantId = st.ParticipantId
JOIN Users u ON u.UserId = sp.UserId
WHERE u.Email IN (SELECT Email FROM @DemoEmails);

DELETE sp
FROM SessionParticipants sp
JOIN Users u ON u.UserId = sp.UserId
WHERE u.Email IN (SELECT Email FROM @DemoEmails);

DELETE fs
FROM FocusSessions fs
WHERE fs.StartedBy IN (SELECT UserId FROM Users WHERE Email IN (SELECT Email FROM @DemoEmails))
   OR fs.HostUserId IN (SELECT UserId FROM Users WHERE Email IN (SELECT Email FROM @DemoEmails));

DELETE tm
FROM TeamMessages tm
LEFT JOIN Teams t ON t.TeamId = tm.TeamId
WHERE t.TeamName IN (SELECT TeamName FROM @DemoTeams)
   OR tm.SenderId IN (SELECT UserId FROM Users WHERE Email IN (SELECT Email FROM @DemoEmails));

DELETE tt
FROM TeamTasks tt
JOIN Teams t ON t.TeamId = tt.TeamId
WHERE t.TeamName IN (SELECT TeamName FROM @DemoTeams);

DELETE ti
FROM TeamInvitations ti
JOIN Teams t ON t.TeamId = ti.TeamId
WHERE t.TeamName IN (SELECT TeamName FROM @DemoTeams)
   OR ti.UserId IN (SELECT UserId FROM Users WHERE Email IN (SELECT Email FROM @DemoEmails));

DELETE tmem
FROM TeamMembers tmem
JOIN Teams t ON t.TeamId = tmem.TeamId
WHERE t.TeamName IN (SELECT TeamName FROM @DemoTeams)
   OR tmem.UserId IN (SELECT UserId FROM Users WHERE Email IN (SELECT Email FROM @DemoEmails));

DELETE t
FROM Teams t
WHERE t.TeamName IN (SELECT TeamName FROM @DemoTeams)
   OR t.OwnerId IN (SELECT UserId FROM Users WHERE Email IN (SELECT Email FROM @DemoEmails));

DELETE n
FROM Notifications n
JOIN Users u ON u.UserId = n.UserId
WHERE u.Email IN (SELECT Email FROM @DemoEmails);

DELETE li
FROM LibraryItems li
JOIN Users u ON u.UserId = li.UserId
WHERE u.Email IN (SELECT Email FROM @DemoEmails);

DELETE t
FROM Tasks t
JOIN Users u ON u.UserId = t.UserId
WHERE u.Email IN (SELECT Email FROM @DemoEmails);

DELETE g
FROM Goals g
JOIN Users u ON u.UserId = g.UserId
WHERE u.Email IN (SELECT Email FROM @DemoEmails);

DELETE ut
FROM UserTokens ut
JOIN Users u ON u.UserId = ut.UserId
WHERE u.Email IN (SELECT Email FROM @DemoEmails);

DELETE u
FROM Users u
WHERE u.Email IN (SELECT Email FROM @DemoEmails);

/* ---------- 1. Users ---------- */
DECLARE @u1 nvarchar(450), @u2 nvarchar(450), @u3 nvarchar(450), @u4 nvarchar(450),
        @u5 nvarchar(450), @u6 nvarchar(450), @u7 nvarchar(450), @u8 nvarchar(450);

SET @u1 = CONVERT(nvarchar(450), NEWID());
INSERT INTO Users (UserId, FullName, Email, PasswordHash, EmailVerified, ProfileImage, EmailNotificationsEnabled, CreatedAt)
VALUES (@u1, N'Alice Johnson', N'alice@example.com', @PasswordHash, 1, N'/uploads/profiles/alice.png', 1, DATEADD(day, -45, @Now));

SET @u2 = CONVERT(nvarchar(450), NEWID());
INSERT INTO Users (UserId, FullName, Email, PasswordHash, EmailVerified, ProfileImage, EmailNotificationsEnabled, CreatedAt)
VALUES (@u2, N'Bob Smith', N'bob@example.com', @PasswordHash, 1, N'/uploads/profiles/bob.png', 1, DATEADD(day, -40, @Now));

SET @u3 = CONVERT(nvarchar(450), NEWID());
INSERT INTO Users (UserId, FullName, Email, PasswordHash, EmailVerified, ProfileImage, EmailNotificationsEnabled, CreatedAt)
VALUES (@u3, N'Carol White', N'carol@example.com', @PasswordHash, 1, N'/uploads/profiles/carol.png', 1, DATEADD(day, -35, @Now));

SET @u4 = CONVERT(nvarchar(450), NEWID());
INSERT INTO Users (UserId, FullName, Email, PasswordHash, EmailVerified, ProfileImage, EmailNotificationsEnabled, CreatedAt)
VALUES (@u4, N'David Brown', N'david@example.com', @PasswordHash, 0, NULL, 1, DATEADD(day, -20, @Now));

SET @u5 = CONVERT(nvarchar(450), NEWID());
INSERT INTO Users (UserId, FullName, Email, PasswordHash, EmailVerified, ProfileImage, EmailNotificationsEnabled, CreatedAt)
VALUES (@u5, N'Emma Davis', N'emma@example.com', @PasswordHash, 1, N'/uploads/profiles/emma.png', 1, DATEADD(day, -18, @Now));

SET @u6 = CONVERT(nvarchar(450), NEWID());
INSERT INTO Users (UserId, FullName, Email, PasswordHash, EmailVerified, ProfileImage, EmailNotificationsEnabled, CreatedAt)
VALUES (@u6, N'Frank Miller', N'frank@example.com', @PasswordHash, 1, NULL, 0, DATEADD(day, -15, @Now));

SET @u7 = CONVERT(nvarchar(450), NEWID());
INSERT INTO Users (UserId, FullName, Email, PasswordHash, EmailVerified, ProfileImage, EmailNotificationsEnabled, CreatedAt)
VALUES (@u7, N'Grace Lee', N'grace@example.com', @PasswordHash, 1, N'/uploads/profiles/grace.png', 1, DATEADD(day, -10, @Now));

SET @u8 = CONVERT(nvarchar(450), NEWID());
INSERT INTO Users (UserId, FullName, Email, PasswordHash, EmailVerified, ProfileImage, EmailNotificationsEnabled, CreatedAt)
VALUES (@u8, N'Henry Wilson', N'henry@example.com', @PasswordHash, 1, NULL, 1, DATEADD(day, -5, @Now));

/* ---------- 2. Goals ---------- */
INSERT INTO Goals (UserId, GoalType, TargetTasks, StartDate) VALUES
    (@u1, N'Daily', 6, CAST(DATEADD(day, -14, @Now) AS date)),
    (@u1, N'Weekly', 30, CAST(DATEADD(day, -14, @Now) AS date)),
    (@u2, N'Daily', 4, CAST(DATEADD(day, -14, @Now) AS date)),
    (@u2, N'Weekly', 20, CAST(DATEADD(day, -14, @Now) AS date)),
    (@u3, N'Daily', 5, CAST(DATEADD(day, -12, @Now) AS date)),
    (@u3, N'Weekly', 25, CAST(DATEADD(day, -12, @Now) AS date)),
    (@u4, N'Daily', 3, CAST(DATEADD(day, -10, @Now) AS date)),
    (@u4, N'Weekly', 15, CAST(DATEADD(day, -10, @Now) AS date)),
    (@u5, N'Daily', 4, CAST(DATEADD(day, -8, @Now) AS date)),
    (@u5, N'Weekly', 20, CAST(DATEADD(day, -8, @Now) AS date)),
    (@u6, N'Daily', 2, CAST(DATEADD(day, -6, @Now) AS date)),
    (@u6, N'Weekly', 10, CAST(DATEADD(day, -6, @Now) AS date)),
    (@u7, N'Daily', 5, CAST(DATEADD(day, -5, @Now) AS date)),
    (@u7, N'Weekly', 25, CAST(DATEADD(day, -5, @Now) AS date)),
    (@u8, N'Daily', 3, CAST(DATEADD(day, -3, @Now) AS date)),
    (@u8, N'Weekly', 15, CAST(DATEADD(day, -3, @Now) AS date));

/* ---------- 3. Library items ---------- */
INSERT INTO LibraryItems (UserId, ItemName, FilePath, FileType, FileSize, UploadedAt) VALUES
    (@u1, N'Algebra Notes.pdf', N'/uploads/library/alice/algebra-notes.pdf', N'pdf', 245760, DATEADD(day, -10, @Now)),
    (@u1, N'JavaScript Cheatsheet.md', N'/uploads/library/alice/js-cheatsheet.md', N'md', 4096, DATEADD(day, -4, @Now)),
    (@u2, N'Physics Formulas.pdf', N'/uploads/library/bob/physics-formulas.pdf', N'pdf', 512000, DATEADD(day, -9, @Now)),
    (@u3, N'History Timeline.pdf', N'/uploads/library/carol/history-timeline.pdf', N'pdf', 800000, DATEADD(day, -8, @Now)),
    (@u4, N'SQL Joins.png', N'/uploads/library/david/sql-joins.png', N'png', 128000, DATEADD(day, -6, @Now)),
    (@u5, N'Essay Draft.docx', N'/uploads/library/emma/essay-draft.docx', N'docx', 65536, DATEADD(day, -5, @Now)),
    (@u6, N'React Notes.md', N'/uploads/library/frank/react-notes.md', N'md', 8192, DATEADD(day, -4, @Now)),
    (@u7, N'Chemistry Lab Report.pdf', N'/uploads/library/grace/chemistry-lab-report.pdf', N'pdf', 300000, DATEADD(day, -3, @Now)),
    (@u8, N'C# Basics.pdf', N'/uploads/library/henry/csharp-basics.pdf', N'pdf', 220000, DATEADD(day, -2, @Now));

/* ---------- 4. Tasks ---------- */
DECLARE @at1 int, @at2 int, @at3 int, @at4 int;
DECLARE @bt1 int, @bt2 int, @bt3 int, @bt4 int;
DECLARE @ct1 int, @ct2 int, @ct3 int;
DECLARE @dt1 int, @dt2 int;
DECLARE @et1 int, @et2 int, @et3 int;
DECLARE @ft1 int, @ft2 int;
DECLARE @gt1 int, @gt2 int;
DECLARE @ht1 int, @ht2 int;

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u1, N'Finish calculus worksheet', N'High', CAST(DATEADD(day, 1, @Now) AS date), 0, NULL, DATEADD(day, -1, @Now));
SET @at1 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u1, N'Read 20 pages of history', N'Medium', CAST(DATEADD(day, 2, @Now) AS date), 1, DATEADD(day, -1, @Now), DATEADD(day, -3, @Now));
SET @at2 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u1, N'Review algebra notes', N'Low', CAST(DATEADD(day, 3, @Now) AS date), 0, NULL, DATEADD(day, -2, @Now));
SET @at3 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u1, N'Submit physics lab report', N'High', CAST(DATEADD(day, 5, @Now) AS date), 0, NULL, DATEADD(day, -1, @Now));
SET @at4 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u2, N'Solve 10 SQL join exercises', N'High', CAST(DATEADD(day, 1, @Now) AS date), 1, DATEADD(day, -2, @Now), DATEADD(day, -4, @Now));
SET @bt1 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u2, N'Read chapter 4', N'Medium', CAST(DATEADD(day, 2, @Now) AS date), 0, NULL, DATEADD(day, -2, @Now));
SET @bt2 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u2, N'Update study plan', N'Low', CAST(DATEADD(day, 4, @Now) AS date), 0, NULL, DATEADD(day, -1, @Now));
SET @bt3 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u2, N'Practice flashcards', N'Medium', CAST(DATEADD(day, 3, @Now) AS date), 1, DATEADD(day, -1, @Now), DATEADD(day, -3, @Now));
SET @bt4 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u3, N'Write essay outline', N'High', CAST(DATEADD(day, 2, @Now) AS date), 0, NULL, DATEADD(day, -2, @Now));
SET @ct1 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u3, N'Revise chemistry notes', N'Medium', CAST(DATEADD(day, 4, @Now) AS date), 0, NULL, DATEADD(day, -1, @Now));
SET @ct2 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u3, N'Complete practice test', N'High', CAST(DATEADD(day, 6, @Now) AS date), 0, NULL, DATEADD(day, -1, @Now));
SET @ct3 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u4, N'Watch statistics lecture', N'Medium', CAST(DATEADD(day, 2, @Now) AS date), 0, NULL, DATEADD(day, -1, @Now));
SET @dt1 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u4, N'Finish problem set 2', N'High', CAST(DATEADD(day, 3, @Now) AS date), 1, DATEADD(day, -1, @Now), DATEADD(day, -3, @Now));
SET @dt2 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u5, N'Draft literature review', N'High', CAST(DATEADD(day, 3, @Now) AS date), 0, NULL, DATEADD(day, -2, @Now));
SET @et1 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u5, N'Annotate research paper', N'Medium', CAST(DATEADD(day, 5, @Now) AS date), 0, NULL, DATEADD(day, -1, @Now));
SET @et2 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u5, N'Update bibliography', N'Low', CAST(DATEADD(day, 7, @Now) AS date), 0, NULL, DATEADD(day, -1, @Now));
SET @et3 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u6, N'Build React todo app', N'High', CAST(DATEADD(day, 4, @Now) AS date), 0, NULL, DATEADD(day, -2, @Now));
SET @ft1 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u6, N'Read C# generics chapter', N'Medium', CAST(DATEADD(day, 6, @Now) AS date), 1, DATEADD(day, -2, @Now), DATEADD(day, -4, @Now));
SET @ft2 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u7, N'Prepare chemistry presentation', N'High', CAST(DATEADD(day, 3, @Now) AS date), 0, NULL, DATEADD(day, -2, @Now));
SET @gt1 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u7, N'Review lab safety notes', N'Low', CAST(DATEADD(day, 5, @Now) AS date), 1, DATEADD(day, -1, @Now), DATEADD(day, -3, @Now));
SET @gt2 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u8, N'Complete C# exercises', N'Medium', CAST(DATEADD(day, 2, @Now) AS date), 0, NULL, DATEADD(day, -1, @Now));
SET @ht1 = SCOPE_IDENTITY();

INSERT INTO Tasks (UserId, Title, Priority, DueDate, IsDone, CompletedAt, CreatedAt)
VALUES (@u8, N'Read database chapter', N'High', CAST(DATEADD(day, 4, @Now) AS date), 0, NULL, DATEADD(day, -1, @Now));
SET @ht2 = SCOPE_IDENTITY();

/* ---------- 5. Teams ---------- */
DECLARE @t1 int, @t2 int, @t3 int;

INSERT INTO Teams (TeamName, OwnerId, StudyMode, JoinToken, AccessMode, CreatedAt)
VALUES (N'Pomodoro Pros', @u1, N'Pomodoro', N'POMODORO-PROS-2026', N'Open', DATEADD(day, -30, @Now));
SET @t1 = SCOPE_IDENTITY();

INSERT INTO Teams (TeamName, OwnerId, StudyMode, JoinToken, AccessMode, CreatedAt)
VALUES (N'Quiet Study Room', @u2, N'Normal', N'QUIET-STUDY-2026', N'Closed', DATEADD(day, -25, @Now));
SET @t2 = SCOPE_IDENTITY();

INSERT INTO Teams (TeamName, OwnerId, StudyMode, JoinToken, AccessMode, CreatedAt)
VALUES (N'Weekend Warriors', @u3, N'Pomodoro', N'WEEKEND-WARRIORS-2026', N'Closed', DATEADD(day, -15, @Now));
SET @t3 = SCOPE_IDENTITY();

/* ---------- 6. Team members ---------- */
INSERT INTO TeamMembers (TeamId, UserId, Role, JoinedAt, TotalCompleted) VALUES
    (@t1, @u1, N'Owner', DATEADD(day, -30, @Now), 18),
    (@t1, @u2, N'Member', DATEADD(day, -29, @Now), 12),
    (@t1, @u3, N'Member', DATEADD(day, -27, @Now), 9),
    (@t1, @u5, N'Member', DATEADD(day, -20, @Now), 7),
    (@t1, @u7, N'Member', DATEADD(day, -12, @Now), 5),
    (@t1, @u6, N'Member', DATEADD(day, -8, @Now), 3),
    (@t2, @u2, N'Owner', DATEADD(day, -25, @Now), 14),
    (@t2, @u4, N'Member', DATEADD(day, -22, @Now), 6),
    (@t2, @u6, N'Member', DATEADD(day, -18, @Now), 4),
    (@t2, @u5, N'Member', DATEADD(day, -17, @Now), 8),
    (@t2, @u8, N'Member', DATEADD(day, -9, @Now), 2),
    (@t2, @u7, N'Member', DATEADD(day, -7, @Now), 5),
    (@t3, @u3, N'Owner', DATEADD(day, -15, @Now), 10),
    (@t3, @u7, N'Member', DATEADD(day, -11, @Now), 5),
    (@t3, @u8, N'Member', DATEADD(day, -6, @Now), 2);

/* ---------- 7. Team invitations ---------- */
INSERT INTO TeamInvitations (TeamId, UserId, Source, Status, RequestedAt, RespondedAt) VALUES
    (@t1, @u6, N'Link', N'Accepted', DATEADD(day, -9, @Now), DATEADD(day, -8, @Now)),
    (@t2, @u1, N'Search', N'Pending', DATEADD(hour, -5, @Now), NULL),
    (@t2, @u7, N'Link', N'Accepted', DATEADD(day, -8, @Now), DATEADD(day, -7, @Now)),
    (@t3, @u4, N'Search', N'Rejected', DATEADD(day, -4, @Now), DATEADD(day, -3, @Now));

/* ---------- 8. Team tasks ---------- */
INSERT INTO TeamTasks (TeamId, Title, Priority, IsDone, CreatedAt, CompletedAt) VALUES
    (@t1, N'Review chapter 3 together', N'High', 1, DATEADD(day, -6, @Now), DATEADD(day, -5, @Now)),
    (@t1, N'Practice 10 SQL joins', N'Medium', 0, DATEADD(day, -3, @Now), NULL),
    (@t2, N'Write essay outline', N'High', 0, DATEADD(day, -2, @Now), NULL),
    (@t2, N'Read 20 pages of history', N'Low', 1, DATEADD(day, -7, @Now), DATEADD(day, -6, @Now)),
    (@t3, N'Finish weekend practice test', N'High', 0, DATEADD(day, -2, @Now), NULL),
    (@t3, N'Share chemistry notes', N'Medium', 1, DATEADD(day, -5, @Now), DATEADD(day, -4, @Now));

/* ---------- 9. Team messages ---------- */
INSERT INTO TeamMessages (TeamId, SenderId, Content, SentAt) VALUES
    (@t1, @u1, N'Starting a Pomodoro in 10 minutes. Join me!', DATEADD(minute, -60, @Now)),
    (@t1, @u2, N'I am in. I need to finish two tasks.', DATEADD(minute, -55, @Now)),
    (@t1, @u3, N'Same here. See you in the room.', DATEADD(minute, -50, @Now)),
    (@t2, @u2, N'Quiet study session tonight at 8 PM.', DATEADD(hour, -3, @Now)),
    (@t2, @u4, N'Works for me. I will bring my notes.', DATEADD(hour, -2, @Now)),
    (@t3, @u3, N'Weekend plan: two Pomodoros and a practice test.', DATEADD(day, -1, @Now)),
    (@t3, @u7, N'I will prepare the chemistry notes.', DATEADD(hour, -20, @Now));

/* ---------- 10. Focus sessions ---------- */
DECLARE @s1 int, @s2 int, @s3 int, @s4 int;

INSERT INTO FocusSessions (StartedBy, TeamId, TimerMode, FocusMinutes, BreakMinutes, LongBreakMinutes, Status, CurrentPhase, PhaseStartedAt, CompletedFocusCycles, IsPaused, PausedElapsedSeconds, HostUserId, StartedAt, EndedAt)
VALUES (@u1, @t1, N'Pomodoro', 25, 5, 15, N'Active', N'Focus', DATEADD(minute, -20, @Now), 2, 0, 0, @u1, DATEADD(minute, -60, @Now), NULL);
SET @s1 = SCOPE_IDENTITY();

INSERT INTO FocusSessions (StartedBy, TeamId, TimerMode, FocusMinutes, BreakMinutes, LongBreakMinutes, Status, CurrentPhase, PhaseStartedAt, CompletedFocusCycles, IsPaused, PausedElapsedSeconds, HostUserId, StartedAt, EndedAt)
VALUES (@u2, NULL, N'Normal', 50, 10, 20, N'Closed', N'Focus', DATEADD(minute, -50, DATEADD(day, -2, @Now)), 0, 0, 0, @u2, DATEADD(minute, -50, DATEADD(day, -2, @Now)), DATEADD(day, -2, @Now));
SET @s2 = SCOPE_IDENTITY();

INSERT INTO FocusSessions (StartedBy, TeamId, TimerMode, FocusMinutes, BreakMinutes, LongBreakMinutes, Status, CurrentPhase, PhaseStartedAt, CompletedFocusCycles, IsPaused, PausedElapsedSeconds, HostUserId, StartedAt, EndedAt)
VALUES (@u2, @t2, N'Pomodoro', 25, 5, 15, N'Closed', N'Focus', DATEADD(minute, -40, DATEADD(day, -1, @Now)), 1, 0, 0, @u2, DATEADD(minute, -40, DATEADD(day, -1, @Now)), DATEADD(minute, -10, DATEADD(day, -1, @Now)));
SET @s3 = SCOPE_IDENTITY();

INSERT INTO FocusSessions (StartedBy, TeamId, TimerMode, FocusMinutes, BreakMinutes, LongBreakMinutes, Status, CurrentPhase, PhaseStartedAt, CompletedFocusCycles, IsPaused, PausedElapsedSeconds, HostUserId, StartedAt, EndedAt)
VALUES (@u7, @t3, N'Pomodoro', 25, 5, 15, N'Closed', N'Break', DATEADD(minute, -50, DATEADD(hour, -6, @Now)), 1, 0, 0, @u7, DATEADD(hour, -6, @Now), DATEADD(hour, -5, @Now));
SET @s4 = SCOPE_IDENTITY();

/* ---------- 11. Session participants ---------- */
DECLARE @sp1 int, @sp2 int, @sp3 int, @sp4 int;
DECLARE @sp5 int, @sp6 int, @sp7 int;
DECLARE @sp8 int, @sp9 int, @sp10 int;
DECLARE @sp11 int, @sp12 int;

INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s1, @u1, DATEADD(minute, -60, @Now), NULL, 2, 1);
SET @sp1 = SCOPE_IDENTITY();

INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s1, @u2, DATEADD(minute, -58, @Now), NULL, 1, 2);
SET @sp2 = SCOPE_IDENTITY();

INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s1, @u3, DATEADD(minute, -55, @Now), DATEADD(minute, -5, @Now), 0, 3);
SET @sp3 = SCOPE_IDENTITY();

INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s1, @u5, DATEADD(minute, -54, @Now), DATEADD(minute, -10, @Now), 0, 4);
SET @sp4 = SCOPE_IDENTITY();

INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s2, @u2, DATEADD(minute, -50, DATEADD(day, -2, @Now)), DATEADD(day, -2, @Now), 1, 1);
SET @sp5 = SCOPE_IDENTITY();

INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s3, @u2, DATEADD(minute, -40, DATEADD(day, -1, @Now)), DATEADD(minute, -10, DATEADD(day, -1, @Now)), 1, 1);
SET @sp6 = SCOPE_IDENTITY();

INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s3, @u4, DATEADD(minute, -38, DATEADD(day, -1, @Now)), DATEADD(minute, -12, DATEADD(day, -1, @Now)), 0, 2);
SET @sp7 = SCOPE_IDENTITY();

INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s3, @u6, DATEADD(minute, -36, DATEADD(day, -1, @Now)), DATEADD(minute, -15, DATEADD(day, -1, @Now)), 0, 3);
SET @sp8 = SCOPE_IDENTITY();

INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s4, @u7, DATEADD(hour, -6, @Now), DATEADD(hour, -5, @Now), 1, 1);
SET @sp9 = SCOPE_IDENTITY();

INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s4, @u3, DATEADD(minute, -355, @Now), DATEADD(hour, -5, @Now), 0, 2);
SET @sp10 = SCOPE_IDENTITY();

INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s4, @u8, DATEADD(minute, -350, @Now), DATEADD(hour, -5, @Now), 0, 3);
SET @sp11 = SCOPE_IDENTITY();

/* Kept for symmetry / future data, not used in SessionTasks. */
INSERT INTO SessionParticipants (SessionId, UserId, JoinedAt, LeftAt, TasksCompleted, SessionRank)
VALUES (@s2, @u1, DATEADD(minute, -49, DATEADD(day, -2, @Now)), DATEADD(day, -2, @Now), 0, 2);
SET @sp12 = SCOPE_IDENTITY();

/* ---------- 12. Session tasks ---------- */
INSERT INTO SessionTasks (ParticipantId, TaskId, IsChecked, CheckedAt) VALUES
    (@sp1, @at1, 1, DATEADD(minute, -40, @Now)),
    (@sp1, @at2, 1, DATEADD(minute, -20, @Now)),
    (@sp1, @at3, 0, NULL),
    (@sp2, @bt1, 1, DATEADD(minute, -30, @Now)),
    (@sp3, @ct1, 0, NULL),
    (@sp6, @bt3, 1, DATEADD(minute, -20, DATEADD(day, -1, @Now))),
    (@sp9, @gt1, 1, DATEADD(minute, -330, @Now));

/* ---------- 13. Notifications ---------- */
INSERT INTO Notifications (UserId, NotifType, Message, ReferenceId, IsRead, IsEmailed, CreatedAt) VALUES
    (@u2, N'SessionStarted', N'Alice started a Pomodoro session in Pomodoro Pros.', @s1, 0, 1, DATEADD(minute, -60, @Now)),
    (@u3, N'SessionStarted', N'Alice started a Pomodoro session in Pomodoro Pros.', @s1, 1, 1, DATEADD(minute, -60, @Now)),
    (@u6, N'SessionStarted', N'Alice started a Pomodoro session in Pomodoro Pros.', @s1, 1, 0, DATEADD(minute, -60, @Now)),
    (@u1, N'JoinRequest', N'Alice wants to join Quiet Study Room.', @t2, 0, 0, DATEADD(hour, -5, @Now)),
    (@u4, N'RequestRejected', N'Your request to join Weekend Warriors was rejected.', @t3, 1, 0, DATEADD(day, -3, @Now)),
    (@u7, N'RequestAccepted', N'You joined Quiet Study Room.', @t2, 1, 1, DATEADD(day, -7, @Now)),
    (@u8, N'SessionStarted', N'Grace started a Pomodoro session in Weekend Warriors.', @s4, 0, 1, DATEADD(hour, -6, @Now)),
    (@u5, N'SessionStarted', N'Grace started a Pomodoro session in Weekend Warriors.', @s4, 0, 1, DATEADD(hour, -6, @Now));

/* ---------- 14. User tokens ---------- */
INSERT INTO UserTokens (UserId, TokenHash, TokenType, ExpiresAt, IsUsed) VALUES
    (@u4, LOWER(CONVERT(nvarchar(128), HASHBYTES('SHA2_256', N'demo-verify-david'), 2)), N'Verify', DATEADD(hour, 24, @Now), 0),
    (@u5, LOWER(CONVERT(nvarchar(128), HASHBYTES('SHA2_256', N'demo-reset-emma'), 2)), N'Reset', DATEADD(hour, 2, @Now), 0),
    (@u3, LOWER(CONVERT(nvarchar(128), HASHBYTES('SHA2_256', N'demo-verify-carol'), 2)), N'Verify', DATEADD(day, -5, @Now), 1),
    (@u8, LOWER(CONVERT(nvarchar(128), HASHBYTES('SHA2_256', N'demo-reset-henry'), 2)), N'Reset', DATEADD(day, -1, @Now), 1);

COMMIT TRANSACTION;

/* ---------- 15. Verify row counts ---------- */
SELECT N'Users' AS TableName, COUNT(*) AS [Rows] FROM Users
UNION ALL SELECT N'Goals', COUNT(*) FROM Goals
UNION ALL SELECT N'LibraryItems', COUNT(*) FROM LibraryItems
UNION ALL SELECT N'Tasks', COUNT(*) FROM Tasks
UNION ALL SELECT N'Teams', COUNT(*) FROM Teams
UNION ALL SELECT N'TeamMembers', COUNT(*) FROM TeamMembers
UNION ALL SELECT N'TeamInvitations', COUNT(*) FROM TeamInvitations
UNION ALL SELECT N'TeamTasks', COUNT(*) FROM TeamTasks
UNION ALL SELECT N'TeamMessages', COUNT(*) FROM TeamMessages
UNION ALL SELECT N'FocusSessions', COUNT(*) FROM FocusSessions
UNION ALL SELECT N'SessionParticipants', COUNT(*) FROM SessionParticipants
UNION ALL SELECT N'SessionTasks', COUNT(*) FROM SessionTasks
UNION ALL SELECT N'Notifications', COUNT(*) FROM Notifications
UNION ALL SELECT N'UserTokens', COUNT(*) FROM UserTokens;
