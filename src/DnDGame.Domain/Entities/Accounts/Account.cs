using DnDGame.Domain.Common;

namespace DnDGame.Domain.Entities.Accounts;

/// <summary>
/// A login account: the credentials a person uses to authenticate. Deliberately
/// linked to the player's character after character creation.
/// </summary>
public class Account : BaseEntity
{
    public bool IsActive { get; set; } = true;

    public int? CharacterId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// The hashed (never plaintext) password, produced by
    /// Microsoft.AspNetCore.Identity.PasswordHasher&lt;Account&gt;.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
