namespace FocusFlow.BLL.ViewModels;

public record MessageResponse(string Message);

public record SignupRequest(string FullName, string Email, string Password);
public record VerifyEmailRequest(string Token);
public record ResendVerificationRequest(string Email);
public record LoginRequest(string Email, string Password);
public record ForgotPasswordRequest(string Email);
public record ResetPasswordRequest(string Token, string NewPassword);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record UserDto(string UserId, string FullName, string Email, string? ProfileImageUrl, bool EmailVerified, string Role);
public record AuthResponse(UserDto User);
public record OAuthCallbackResult(AuthResponse Auth, string RedirectUrl);
