namespace Oficina.Api.Contracts;

public record LoginRequest(string Email, string Password);

public record LoginResponse(string Token, DateTime ExpiresAt, string Name, string Role);

public record MeResponse(Guid Id, string Name, string Email, string Role);
