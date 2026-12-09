namespace FocusFlow.BLL.DTOs.Accounts;

public record ResetPasswordRequest(string Token, string NewPassword);
