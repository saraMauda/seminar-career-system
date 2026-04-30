using System.ComponentModel.DataAnnotations;

namespace IdentityService.Security;

public sealed class JwtOptions
{
    [Range(1, 1440)]
    public int AccessTokenMinutes { get; init; } = 15;

    [Range(1, 365)]
    public int RefreshTokenDays { get; init; } = 7;
}

