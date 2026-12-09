namespace FocusFlow.PL.Hubs.Groups;

public static class TeamGroups
{
    public static string Team(int teamId) => $"team-{teamId}";
    public static string User(string userId) => $"user-{userId}";
}
