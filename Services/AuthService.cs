using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using MovieRankingSystem.Models;

namespace MovieRankingSystem.Services;

public class AuthService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private static readonly SemaphoreSlim FileLock = new(1, 1);

    private readonly PasswordHasher<ApplicationUser> _passwordHasher = new();
    private readonly string _localUsersPath;

    public AuthService(IWebHostEnvironment environment)
    {
        _localUsersPath = Path.Combine(environment.ContentRootPath, "Data", "users.json");
    }

    public async Task<AuthResult> RegisterAsync(RegisterViewModel model)
    {
        var normalizedEmail = NormalizeEmail(model.Email);

        await FileLock.WaitAsync();
        try
        {
            var users = await ReadLocalUsersUnsafeAsync();
            if (users.Any(user => user.Email == normalizedEmail))
            {
                return new AuthResult
                {
                    ErrorMessage = "An account with this email already exists."
                };
            }

            var user = new ApplicationUser
            {
                Id = users.Count == 0 ? 1 : users.Max(item => item.Id) + 1,
                FullName = model.FullName.Trim(),
                Email = normalizedEmail
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);
            users.Add(user);

            await WriteLocalUsersUnsafeAsync(users);

            return new AuthResult
            {
                Succeeded = true,
                User = user
            };
        }
        finally
        {
            FileLock.Release();
        }
    }

    public async Task<AuthResult> LoginAsync(LoginViewModel model)
    {
        var normalizedEmail = NormalizeEmail(model.Email);

        await FileLock.WaitAsync();
        try
        {
            var users = await ReadLocalUsersUnsafeAsync();
            var user = users.FirstOrDefault(item => item.Email == normalizedEmail);

            if (user is null)
            {
                return new AuthResult
                {
                    ErrorMessage = "No account found for this email. Please register first."
                };
            }

            var verificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);
            if (verificationResult == PasswordVerificationResult.Failed)
            {
                return new AuthResult
                {
                    ErrorMessage = "Invalid email or password."
                };
            }

            return new AuthResult
            {
                Succeeded = true,
                User = user
            };
        }
        finally
        {
            FileLock.Release();
        }
    }

    private async Task<List<ApplicationUser>> ReadLocalUsersUnsafeAsync()
    {
        EnsureLocalStoreDirectory();

        if (!File.Exists(_localUsersPath))
        {
            return new List<ApplicationUser>();
        }

        var json = await File.ReadAllTextAsync(_localUsersPath);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<ApplicationUser>();
        }

        return JsonSerializer.Deserialize<List<ApplicationUser>>(json, JsonOptions) ?? new List<ApplicationUser>();
    }

    private async Task WriteLocalUsersUnsafeAsync(List<ApplicationUser> users)
    {
        EnsureLocalStoreDirectory();
        var json = JsonSerializer.Serialize(users, JsonOptions);
        await File.WriteAllTextAsync(_localUsersPath, json);
    }

    private void EnsureLocalStoreDirectory()
    {
        var directory = Path.GetDirectoryName(_localUsersPath);
        if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }
}
