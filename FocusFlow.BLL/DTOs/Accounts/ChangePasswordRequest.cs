namespace FocusFlow.BLL.DTOs.Accounts;

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
