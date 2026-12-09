namespace FocusFlow.BLL.DTOs.Administration.Users;

public record AdminSuspendRequest(string Reason, int? Days);
