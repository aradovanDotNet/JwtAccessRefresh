namespace JwtAccessRefresh.Models;

public class RefreshToken
{
    public int Id { get; set; }
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiryDate { get; set; }
    public string Username { get; set; } = string.Empty;
}
