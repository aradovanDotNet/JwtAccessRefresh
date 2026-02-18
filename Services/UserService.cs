using JwtAccessRefresh.Models;

namespace JwtAccessRefresh.Services;

// In-memory user store — mirrors Spring's UserDetailsServiceImpl + UserRepository.
// In a production application this would be backed by a database (e.g. EF Core + SQLite/PostgreSQL).
public class UserService
{
    private readonly List<ApplicationUser> _users;

    public UserService()
    {
        // Pre-seeded users — passwords are BCrypt-hashed.
        // Plain-text credentials:
        //   admin  / admin123
        //   user   / user123
        _users = new List<ApplicationUser>
        {
            new ApplicationUser
            {
                Id = 1,
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                Roles = new List<string> { "ADMIN", "USER" }
            },
            new ApplicationUser
            {
                Id = 2,
                Username = "user",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("user123"),
                Roles = new List<string> { "USER" }
            }
        };
    }

    // Find a user by username
    public ApplicationUser? FindByUsername(string username)
        => _users.FirstOrDefault(u =>
               u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));

    // Validate username + plain-text password against the stored BCrypt hash
    public bool ValidateCredentials(string username, string password)
    {
        var user = FindByUsername(username);
        if (user is null) return false;
        return BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
    }
}
