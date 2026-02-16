using O2C.Core.Enums;

namespace O2C.Core.Dtos.Auth;

public record LoginRequest(string Email, string Password);

public record RegisterRequest(string Email, string Password, string FullName);

public record AuthResponse(string Token, string Email, string FullName, UserRole Role);

public record UserProfile(Guid Id, string Email, string FullName, UserRole Role);
