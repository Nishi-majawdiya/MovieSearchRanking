namespace MovieRankingSystem.Models;

public class AuthResult
{
    public bool Succeeded { get; set; }

    public string ErrorMessage { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; }
}
