namespace FocusFlow.BLL.Seed;

public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminSeeder");
        var options = provider.GetRequiredService<IOptions<AdminOptions>>().Value;

        if (string.IsNullOrWhiteSpace(options.Email) || string.IsNullOrWhiteSpace(options.Password))
        {
            logger.LogWarning("Admin seeding skipped: Admin:Email and Admin:Password are not configured.");
            return;
        }

        try
        {
            var email = InputValidator.NormalizeEmail(InputValidator.Email(options.Email));
            InputValidator.Password(options.Password);

            var uow = provider.GetRequiredService<IUnitOfWork>();
            var clock = provider.GetRequiredService<IClock>();
            var now = clock.UtcNow;

            var user = await uow.Users.GetByEmailAsync(email, cancellationToken);
            if (user is null)
            {
                user = new User
                {
                    FullName = "FocusFlow Admin",
                    Email = email,
                    EmailVerified = true,
                    EmailVerifiedAt = now,
                    Role = UserRole.Admin,
                    IsActive = true,
                    EmailNotificationsEnabled = false,
                    CreatedAt = now
                };
                user.PasswordHash = new PasswordHasher<User>().HashPassword(user, options.Password);

                await uow.Users.AddAsync(user, cancellationToken);
                await uow.AuditLogs.AddAsync(new AuditLog
                {
                    AdminEmail = email,
                    Action = "admin.seed",
                    TargetType = "User",
                    TargetId = null,
                    Details = "Seeded the initial administrator account.",
                    CreatedAt = now
                }, cancellationToken);

                await uow.SaveChangesAsync(cancellationToken);
                logger.LogInformation("Seeded administrator account {Email}.", email);
                return;
            }

            var changed = false;
            if (user.Role != UserRole.Admin)
            {
                user.Role = UserRole.Admin;
                changed = true;
            }

            if (!user.IsActive)
            {
                user.IsActive = true;
                changed = true;
            }

            if (!user.EmailVerified)
            {
                user.EmailVerified = true;
                user.EmailVerifiedAt ??= now;
                changed = true;
            }

            if (!changed)
            {
                logger.LogInformation("Administrator account {Email} already configured.", email);
                return;
            }

            await uow.AuditLogs.AddAsync(new AuditLog
            {
                AdminUserId = user.UserId,
                AdminEmail = email,
                Action = "admin.seed",
                TargetType = "User",
                TargetId = user.UserId.ToString(),
                Details = "Ensured the configured account is an active, verified administrator.",
                CreatedAt = now
            }, cancellationToken);

            await uow.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Updated administrator account {Email}.", email);
        }
        catch (System.Exception ex)
        {
            logger.LogError(ex, "Admin seeding failed. The API will continue without changing the admin account.");
        }
    }
}
