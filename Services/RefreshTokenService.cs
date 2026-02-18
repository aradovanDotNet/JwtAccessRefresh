using JwtAccessRefresh.Models;

namespace JwtAccessRefresh.Services;

// In-memory refresh token store — mirrors Spring's RefreshTokenService + RefreshTokenRepository.
public class RefreshTokenService
{
    private readonly IConfiguration _configuration;
    private readonly List<RefreshToken> _tokens = new();
    private int _nextId = 1;
    private readonly object _lock = new();

    public RefreshTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    // Create (or replace) a refresh token for the given username
    public RefreshToken CreateRefreshToken(string username)
    {
        var expirationMinutes = int.Parse(_configuration["Jwt:RefreshTokenExpirationMinutes"]!);

        var refreshToken = new RefreshToken
        {
            Id = _nextId++,
            Token = Guid.NewGuid().ToString(),
            ExpiryDate = DateTime.UtcNow.AddMinutes(expirationMinutes),
            Username = username
        };

        lock (_lock)
        {
            // Remove any existing refresh token for this user (one token per user)
            _tokens.RemoveAll(t => t.Username == username);
            _tokens.Add(refreshToken);
        }

        return refreshToken;
    }

    // Find a refresh token by its token string
    public RefreshToken? FindByToken(string token)
    {
        lock (_lock)
        {
            return _tokens.FirstOrDefault(t => t.Token == token);
        }
    }

    // Verify the token has not expired — throws if expired, returns token if valid
    public RefreshToken VerifyExpiration(RefreshToken token)
    {
        if (token.ExpiryDate < DateTime.UtcNow)
        {
            lock (_lock)
            {
                _tokens.Remove(token);
            }
            throw new InvalidOperationException(
                $"Refresh token '{token.Token}' has expired. Please log in again.");
        }
        return token;
    }

    // Delete all refresh tokens for the given username (used on logout)
    public void DeleteByUsername(string username)
    {
        lock (_lock)
        {
            _tokens.RemoveAll(t => t.Username == username);
        }
    }
}
