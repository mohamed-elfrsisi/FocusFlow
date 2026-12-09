namespace FocusFlow.PL.Hubs.Groups;

public static class CommunityGroups
{
    public static string Team(int teamId) => $"ct-{teamId}";
    public static string User(string userId) => $"cu-{userId}";
    public static string Voice(int channelId) => $"cv-{channelId}";
}
