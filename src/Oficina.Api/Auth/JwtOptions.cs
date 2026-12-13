using System.ComponentModel.DataAnnotations;

namespace Oficina.Api.Auth;

public class JwtOptions
{
    public const string Section = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Required, MinLength(32)]
    public string Key { get; init; } = string.Empty;

    [Range(5, 1440)]
    public int ExpiresMinutes { get; init; } = 480;
}
