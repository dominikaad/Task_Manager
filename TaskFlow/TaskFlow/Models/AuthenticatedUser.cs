namespace TaskFlow.Models;

public sealed class AuthenticatedUser
{
    public long Id { get; init; }
    public string Username { get; set; } = string.Empty;
    public bool IsFirstAccount { get; init; }
}
