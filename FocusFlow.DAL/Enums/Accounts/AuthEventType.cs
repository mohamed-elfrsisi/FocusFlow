namespace FocusFlow.DAL.Enums.Accounts;

public enum AuthEventType
{
    LoginSuccess,
    LoginFailed,
    PasswordResetRequested,
    PasswordResetCompleted,
    OAuthSuccess,
    OAuthFailure
}
