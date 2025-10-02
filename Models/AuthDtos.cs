// Colonia.LoginApi.Models/AuthDtos.cs
namespace Colonia.LoginApi.Models
{
    // LOGIN
    public sealed record LoginRequest(
        string Email,
        string Password,
        string? MonitorCode = null,
        string? CoordinatorCode = null
    );

    public sealed record LoginResponse(
        long   UserId,
        byte   RoleId,
        string Email,
        string Status,
        string Token
    );

    // REGISTER: sin elección de rol ni códigos (siempre PARENT)
    public sealed record RegisterRequestDto(
        string FirstName,
        string LastName,
        string Email,
        string Password,
        string? Phone
    );

    public sealed record RegisterResponseDto(
        long   UserId,
        string Email,
        string VerificationLink
    );
}
