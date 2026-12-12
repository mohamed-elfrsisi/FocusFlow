using FocusFlow.BLL.Localization;

namespace FocusFlow.BLL.Services.Implementations.Accounts;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly ITokenService _tokens;
    private readonly IEmailQueue _emailQueue;
    private readonly AppOptions _appOptions;
    private readonly IPlatformSettingsService? _platformSettings;
    private readonly PasswordHasher<User> _hasher = new();

    public AuthService(
        IUnitOfWork uow,
        IClock clock,
        ITokenService tokens,
        IEmailQueue emailQueue,
        IOptions<AppOptions> appOptions,
        IPlatformSettingsService? platformSettings = null)
    {
        _uow = uow;
        _clock = clock;
        _tokens = tokens;
        _emailQueue = emailQueue;
        _appOptions = appOptions.Value;
        _platformSettings = platformSettings;
    }

    /// <summary>
    /// Creates a new user account and sends an email verification message.
    /// </summary>
    public async Task<MessageResponse> SignupAsync(SignupRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_platformSettings is not null)
            {
                var settings = await _platformSettings.GetAsync(cancellationToken);
                if (!settings.AllowPublicRegistration)
                {
                    throw new ForbiddenException("Public registration is currently disabled by an administrator.", "registration_disabled");
                }
            }
            var fullName = InputValidator.RequiredText(request.FullName, "Full name", 2, 100);
            var email = InputValidator.NormalizeEmail(InputValidator.Email(request.Email));
            InputValidator.Password(request.Password);

            if (await _uow.Users.GetByEmailAsync(email, cancellationToken) is not null)
            {
                throw new ConflictException("An account with this email already exists.", "email_taken");
            }

            var now = _clock.UtcNow;
            var user = new User
            {
                FullName = fullName,
                Email = email,
                EmailVerified = false,
                EmailNotificationsEnabled = true,
                CreatedAt = now
            };
            user.PasswordHash = _hasher.HashPassword(user, request.Password);

            await _uow.ExecuteInTransactionAsync(async ct =>
            {
                await _uow.Users.AddAsync(user, ct);
                await _uow.SaveChangesAsync(ct);

                var rawToken = _tokens.CreateSecureToken();
                await _uow.UserTokens.AddAsync(new UserToken
                {
                    UserId = user.UserId,
                    TokenHash = _tokens.HashToken(rawToken),
                    TokenType = TokenType.Verify,
                    ExpiresAt = now.AddHours(24),
                    IsUsed = false
                }, ct);
                await _uow.SaveChangesAsync(ct);
                SendVerificationEmail(user, rawToken);
            }, cancellationToken);

            return new MessageResponse(CultureText.T("Account created. Check your email to verify your account.", "تم إنشاء الحساب. تحقق من بريدك الإلكتروني لتوثيق حسابك."));
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Marks the user's email address as verified using the supplied token.
    /// </summary>
    public async Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Token))
            {
                throw new ValidationException("Verification token is required.", new { field = "token" });
            }

            var token = await _uow.UserTokens.GetByHashAsync(_tokens.HashToken(request.Token), TokenType.Verify, cancellationToken);
            if (token is null || token.IsUsed || token.ExpiresAt <= _clock.UtcNow)
            {
                throw new ValidationException("This verification link is invalid or has expired.");
            }

            token.IsUsed = true;
            token.User.EmailVerified = true;
            token.User.EmailVerifiedAt = _clock.UtcNow;
            await _uow.SaveChangesAsync(cancellationToken);
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Sends a new email verification message to the user.
    /// </summary>
    public async Task<MessageResponse> ResendVerificationAsync(ResendVerificationRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var email = InputValidator.NormalizeEmail(InputValidator.Email(request.Email));
            var user = await _uow.Users.GetByEmailAsync(email, cancellationToken);
            if (user is not null && !user.EmailVerified)
            {
                var rawToken = _tokens.CreateSecureToken();
                await _uow.UserTokens.AddAsync(new UserToken
                {
                    UserId = user.UserId,
                    TokenHash = _tokens.HashToken(rawToken),
                    TokenType = TokenType.Verify,
                    ExpiresAt = _clock.UtcNow.AddHours(24),
                    IsUsed = false
                }, cancellationToken);
                await _uow.SaveChangesAsync(cancellationToken);
                SendVerificationEmail(user, rawToken);
            }

            return new MessageResponse(CultureText.T("If the account exists and is not verified, a new verification email has been sent.", "إذا كان الحساب موجودًا وغير موثق، فقد تم إرسال رسالة تحقق جديدة."));
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Checks the login details and returns a JWT access token.
    /// </summary>
    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var email = InputValidator.NormalizeEmail(InputValidator.Email(request.Email));
            var user = await _uow.Users.GetByEmailAsync(email, cancellationToken);
            if (user is null)
            {
                throw new UnauthorizedException("Invalid email or password.");
            }

            var verification = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password ?? string.Empty);
            if (verification == PasswordVerificationResult.Failed)
            {
                throw new UnauthorizedException("Invalid email or password.");
            }

            if (!user.EmailVerified)
            {
                throw new ForbiddenException("Please verify your email before logging in.", "email_not_verified");
            }

            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _hasher.HashPassword(user, request.Password ?? string.Empty);
            }

            user.LastLoginAt = _clock.UtcNow;
            user.LastActiveAt = _clock.UtcNow;
            await _uow.SaveChangesAsync(cancellationToken);

            return new AuthResponse(ProfileMapper.ToUserDto(user));
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Starts the password reset flow by emailing a reset link.
    /// </summary>
    public async Task<MessageResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var email = InputValidator.NormalizeEmail(InputValidator.Email(request.Email));
            var user = await _uow.Users.GetByEmailAsync(email, cancellationToken);
            if (user is not null)
            {
                var rawToken = _tokens.CreateSecureToken();
                await _uow.UserTokens.AddAsync(new UserToken
                {
                    UserId = user.UserId,
                    TokenHash = _tokens.HashToken(rawToken),
                    TokenType = TokenType.Reset,
                    ExpiresAt = _clock.UtcNow.AddHours(1),
                    IsUsed = false
                }, cancellationToken);
                await _uow.SaveChangesAsync(cancellationToken);

                var link = $"{_appOptions.BaseUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(rawToken)}";
                _emailQueue.Enqueue(new EmailJob(
                    user.Email,
                    "Reset your Focus Flow password",
                    EmailTemplates.ResetPassword(user.FullName, link)));
            }

            return new MessageResponse(CultureText.T("If an account exists for that email, a password reset link has been sent.", "إذا كان هناك حساب بهذا البريد، فقد تم إرسال رابط إعادة تعيين كلمة المرور."));
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Sets a new password using a valid reset token.
    /// </summary>
    public async Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            InputValidator.Password(request.NewPassword);
            if (string.IsNullOrWhiteSpace(request.Token))
            {
                throw new ValidationException("Reset token is required.", new { field = "token" });
            }

            var token = await _uow.UserTokens.GetByHashAsync(_tokens.HashToken(request.Token), TokenType.Reset, cancellationToken);
            if (token is null || token.IsUsed || token.ExpiresAt <= _clock.UtcNow)
            {
                throw new ValidationException("This password reset link is invalid or has expired.");
            }

            token.IsUsed = true;
            token.User.PasswordHash = _hasher.HashPassword(token.User, request.NewPassword);

            var otherTokens = _uow.UserTokens.Query()
                .Where(t => t.UserId == token.UserId && t.TokenType == TokenType.Reset && !t.IsUsed && t.TokenId != token.TokenId)
                .ToList();
            foreach (var other in otherTokens)
            {
                other.IsUsed = true;
            }

            await _uow.SaveChangesAsync(cancellationToken);
            return new MessageResponse(CultureText.T("Your password has been reset. You can now log in.", "تمت إعادة تعيين كلمة المرور. يمكنك تسجيل الدخول الآن."));
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Changes the password for a signed-in user after checking the current password.
    /// </summary>
    public async Task<MessageResponse> ChangePasswordAsync(string userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _uow.Users.GetByIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("User not found.");

            var verification = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword ?? string.Empty);
            if (verification == PasswordVerificationResult.Failed)
            {
                throw new ValidationException("Current password is incorrect.", new { field = "currentPassword" });
            }

            InputValidator.Password(request.NewPassword);
            user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
            await _uow.SaveChangesAsync(cancellationToken);
            return new MessageResponse(CultureText.T("Password changed.", "تم تغيير كلمة المرور."));
        }
        catch (AppException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (ex.Message.StartsWith(":(", System.StringComparison.Ordinal))
            {
                throw;
            }

            throw new System.Exception($":( {ex.Message}", ex);
        }
    }

    private void SendVerificationEmail(User user, string rawToken)
    {
        var link = $"{_appOptions.BaseUrl.TrimEnd('/')}/verify?token={Uri.EscapeDataString(rawToken)}";
        _emailQueue.Enqueue(new EmailJob(
            user.Email,
            "Verify your Focus Flow email",
            EmailTemplates.Verification(user.FullName, link)));
    }
}
