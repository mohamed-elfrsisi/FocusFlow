using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace FocusFlow.BLL.Services.Implementations.Accounts;

public class OAuthService : IOAuthService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private static readonly ProviderDefinition Google = new(
        "google",
        "Google",
        "https://accounts.google.com/o/oauth2/v2/auth",
        "https://oauth2.googleapis.com/token",
        "https://www.googleapis.com/oauth2/v3/userinfo",
        "openid email profile");

    private static readonly ProviderDefinition LinkedIn = new(
        "linkedin",
        "LinkedIn",
        "https://www.linkedin.com/oauth/v2/authorization",
        "https://www.linkedin.com/oauth/v2/accessToken",
        "https://api.linkedin.com/v2/userinfo",
        "openid profile email");

    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly OAuthOptions _options;
    private readonly JwtOptions _jwtOptions;
    private readonly ILogger<OAuthService> Logger;
    private readonly PasswordHasher<User> _hasher = new();

    public OAuthService(
        IUnitOfWork uow,
        IClock clock,
        IOptions<OAuthOptions> options,
        IOptions<JwtOptions> jwtOptions,
        ILogger<OAuthService> logger)
    {
        _uow = uow;
        _clock = clock;
        _options = options.Value;
        _jwtOptions = jwtOptions.Value;
        Logger = logger;
    }

    public string BuildAuthorizationUrl(string provider, string? returnUrl = null)
    {
        var definition = GetDefinition(provider);
        var options = GetProviderOptions(definition.Key);
        EnsureConfigured(definition, options);

        var query = new Dictionary<string, string>
        {
            ["client_id"] = options.ClientId,
            ["redirect_uri"] = options.RedirectUri,
            ["response_type"] = "code",
            ["scope"] = definition.Scope,
            ["state"] = CreateState(definition.Key, NormalizeReturnUrl(returnUrl))
        };

        if (definition.Key == Google.Key)
        {
            query["access_type"] = "online";
            query["prompt"] = "select_account";
        }

        var encoded = string.Join("&", query.Select(pair =>
            $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));

        return $"{definition.AuthorizationEndpoint}?{encoded}";
    }

    public async Task<OAuthCallbackResult> HandleCallbackAsync(
        string provider,
        string code,
        string? state,
        CancellationToken cancellationToken = default)
    {
        var definition = GetDefinition(provider);
        var options = GetProviderOptions(definition.Key);
        EnsureConfigured(definition, options);

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ValidationException("The sign-in request was cancelled or missing an authorization code.");
        }

        var payload = ValidateState(definition.Key, state);
        var accessToken = await ExchangeCodeAsync(definition, options, code, cancellationToken);
        var profile = await GetProfileAsync(definition, accessToken, cancellationToken);

        var externalLogin = await _uow.ExternalLogins.Query()
            .Include(login => login.User)
            .FirstOrDefaultAsync(login => login.Provider == definition.Key && login.ProviderKey == profile.ProviderKey, cancellationToken);

        var user = externalLogin?.User;
        if (user is null)
        {
            user = await _uow.Users.GetByEmailAsync(profile.Email, cancellationToken);
            if (user is null)
            {
                user = new User
                {
                    FullName = profile.FullName,
                    Email = profile.Email,
                    EmailVerified = true,
                    EmailVerifiedAt = _clock.UtcNow,
                    EmailNotificationsEnabled = true,
                    CreatedAt = _clock.UtcNow
                };
                user.PasswordHash = _hasher.HashPassword(user, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
                await _uow.Users.AddAsync(user, cancellationToken);
                await _uow.SaveChangesAsync(cancellationToken);
            }
            else if (!user.EmailVerified)
            {
                user.EmailVerified = true;
                user.EmailVerifiedAt = _clock.UtcNow;
            }

            await _uow.ExternalLogins.AddAsync(new ExternalLogin
            {
                UserId = user.UserId,
                Provider = definition.Key,
                ProviderKey = profile.ProviderKey,
                CreatedAt = _clock.UtcNow
            }, cancellationToken);
            await _uow.SaveChangesAsync(cancellationToken);
        }

        user.LastLoginAt = _clock.UtcNow;
        user.LastActiveAt = _clock.UtcNow;
        await _uow.SaveChangesAsync(cancellationToken);

        var auth = new AuthResponse(ProfileMapper.ToUserDto(user));

        return new OAuthCallbackResult(auth, BuildSuccessRedirect(payload.ReturnUrl));
    }

    public string BuildErrorRedirect(string message)
    {
        var text = message.StartsWith(":(", StringComparison.Ordinal)
            ? message[2..].Trim()
            : message;
        return AppendFragment(_options.AfterLoginUrl, "error", text);
    }

    private async Task<string> ExchangeCodeAsync(
        ProviderDefinition definition,
        OAuthProviderOptions options,
        string code,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, definition.TokenEndpoint)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["code"] = code,
                ["client_id"] = options.ClientId,
                ["client_secret"] = options.ClientSecret,
                ["redirect_uri"] = options.RedirectUri,
                ["grant_type"] = "authorization_code"
            })
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await Http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            Logger.LogWarning("{Provider} token exchange failed with status {Status}.", definition.DisplayName, (int)response.StatusCode);
            throw new UnauthorizedException($"{definition.DisplayName} sign-in failed. Please try again.");
        }

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var token = GetString(document.RootElement, "access_token");
        if (string.IsNullOrWhiteSpace(token))
        {
            Logger.LogWarning("{Provider} token response did not contain an access token.", definition.DisplayName);
            throw new UnauthorizedException($"{definition.DisplayName} sign-in failed. Please try again.");
        }

        return token;
    }

    private async Task<OAuthProfile> GetProfileAsync(
        ProviderDefinition definition,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, definition.UserInfoEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await Http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            Logger.LogWarning("{Provider} user info request failed with status {Status}.", definition.DisplayName, (int)response.StatusCode);
            throw new UnauthorizedException($"{definition.DisplayName} did not return your profile. Please try again.");
        }

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var root = document.RootElement;

        var providerKey = GetString(root, "sub");
        var email = GetString(root, "email");
        if (string.IsNullOrWhiteSpace(providerKey) || string.IsNullOrWhiteSpace(email))
        {
            throw new UnauthorizedException($"{definition.DisplayName} did not return a usable account. Please try again.");
        }

        if (!GetBool(root, "email_verified"))
        {
            throw new ForbiddenException($"Your email address is not verified with {definition.DisplayName}.");
        }

        var normalizedEmail = InputValidator.NormalizeEmail(InputValidator.Email(email));
        var name = GetString(root, "name");
        if (string.IsNullOrWhiteSpace(name))
        {
            var givenName = GetString(root, "given_name");
            var familyName = GetString(root, "family_name");
            name = string.Join(" ", new[] { givenName, familyName }.Where(part => !string.IsNullOrWhiteSpace(part)));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length < 2)
        {
            name = normalizedEmail.Split('@')[0];
        }

        return new OAuthProfile(
            providerKey,
            normalizedEmail,
            InputValidator.RequiredText(name, "Full name", 2, 100));
    }

    private ProviderDefinition GetDefinition(string provider)
    {
        return (provider ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "google" => Google,
            "linkedin" => LinkedIn,
            _ => throw new ValidationException("Unsupported sign-in provider.")
        };
    }

    private OAuthProviderOptions GetProviderOptions(string provider)
        => provider == Google.Key ? _options.Google : _options.LinkedIn;

    private static void EnsureConfigured(ProviderDefinition definition, OAuthProviderOptions options)
    {
        if (!options.Enabled)
        {
            throw new ForbiddenException($"{definition.DisplayName} sign-in is not enabled.");
        }

        if (string.IsNullOrWhiteSpace(options.ClientId) ||
            string.IsNullOrWhiteSpace(options.ClientSecret) ||
            string.IsNullOrWhiteSpace(options.RedirectUri))
        {
            throw new ValidationException($"{definition.DisplayName} sign-in is not configured.");
        }
    }

    private string CreateState(string provider, string? returnUrl)
    {
        var payload = new OAuthState(
            provider,
            returnUrl,
            DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds(),
            Guid.NewGuid().ToString("N"));

        var encodedPayload = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(payload));
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_jwtOptions.Key));
        var signature = Base64UrlEncode(hmac.ComputeHash(Encoding.UTF8.GetBytes(encodedPayload)));
        return $"{encodedPayload}.{signature}";
    }

    private OAuthState ValidateState(string provider, string? state)
    {
        if (string.IsNullOrWhiteSpace(state))
        {
            throw new ValidationException("The sign-in request is missing its security state. Please try again.");
        }

        var parts = state.Split('.');
        if (parts.Length != 2)
        {
            throw new ValidationException("The sign-in request is invalid. Please try again.");
        }

        OAuthState? payload;
        try
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_jwtOptions.Key));
            var expected = hmac.ComputeHash(Encoding.UTF8.GetBytes(parts[0]));
            if (!CryptographicOperations.FixedTimeEquals(Base64UrlDecode(parts[1]), expected))
            {
                throw new ValidationException("The sign-in request is invalid. Please try again.");
            }

            payload = JsonSerializer.Deserialize<OAuthState>(Base64UrlDecode(parts[0]));
        }
        catch (FormatException)
        {
            throw new ValidationException("The sign-in request is invalid. Please try again.");
        }
        catch (JsonException)
        {
            throw new ValidationException("The sign-in request is invalid. Please try again.");
        }

        if (payload is null || !string.Equals(payload.Provider, provider, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("The sign-in request is invalid. Please try again.");
        }

        if (payload.ExpiresAt < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        {
            throw new ValidationException("The sign-in request expired. Please try again.");
        }

        return payload;
    }

    private string BuildSuccessRedirect(string? returnUrl)
    {
        var redirect = _options.AfterLoginUrl.Split('#')[0];
        return string.IsNullOrWhiteSpace(returnUrl)
            ? redirect
            : $"{redirect}#next={Uri.EscapeDataString(returnUrl)}";
    }

    private static string AppendFragment(string url, string key, string value)
    {
        var separator = url.Contains('#') ? "&" : "#";
        return $"{url}{separator}{key}={Uri.EscapeDataString(value)}";
    }

    private static string? NormalizeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl) ||
            !returnUrl.StartsWith('/') ||
            returnUrl.StartsWith("//") ||
            returnUrl.StartsWith("/\\") ||
            returnUrl.Any(char.IsControl))
        {
            return null;
        }

        return returnUrl;
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }

    private static bool GetBool(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return false;
        }

        return property.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String => bool.TryParse(property.GetString(), out var value) && value,
            _ => false
        };
    }

    private static string Base64UrlEncode(byte[] bytes)
        => Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded = (padded.Length % 4) switch
        {
            2 => padded + "==",
            3 => padded + "=",
            _ => padded
        };
        return Convert.FromBase64String(padded);
    }

    private sealed record ProviderDefinition(
        string Key,
        string DisplayName,
        string AuthorizationEndpoint,
        string TokenEndpoint,
        string UserInfoEndpoint,
        string Scope);

    private sealed record OAuthState(string Provider, string? ReturnUrl, long ExpiresAt, string Nonce);

    private sealed record OAuthProfile(string ProviderKey, string Email, string FullName);
}
