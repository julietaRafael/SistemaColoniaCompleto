using Colonia.LoginApi.Services;
using Dapper;
using MySqlConnector;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Colonia.LoginApi.Endpoints
{
    public static class VerifyEndpoints
    {
        public static IEndpointRouteBuilder MapVerifyEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapGet("/verify", async (string? token, MySqlConnection conn, JwtService jwt) =>
            {
                if (string.IsNullOrWhiteSpace(token))
                    return Results.BadRequest(new { message = "Token requerido" });

                try
                {
                    // 1) Validar el token JWT usando el servicio
                    var principal = jwt.Validate(token);

                    // 2) Verificar que sea un token de verificación
                    var purposeClaim = principal.FindFirst("purpose");
                    if (purposeClaim?.Value != "email-verify")
                        return Results.BadRequest(new { message = "Este token no es válido para verificación" });

                    // 3) Extraer el user_id y email del token
                    var userIdClaim = principal.FindFirst(JwtRegisteredClaimNames.Sub) 
                                   ?? principal.FindFirst(ClaimTypes.NameIdentifier);
                    var emailClaim = principal.FindFirst(JwtRegisteredClaimNames.Email) 
                                  ?? principal.FindFirst(ClaimTypes.Email);

                    if (userIdClaim == null || !long.TryParse(userIdClaim.Value, out var userId))
                        return Results.BadRequest(new { message = "Token inválido" });

                    var email = emailClaim?.Value;

                    // 3) Buscar el usuario
                    var user = await conn.QuerySingleOrDefaultAsync<dynamic>(
                        "SELECT user_id, email, status, role_id FROM users WHERE user_id=@userId LIMIT 1",
                        new { userId });

                    if (user == null)
                        return Results.NotFound(new { message = "Usuario no encontrado" });

                    // 4) Verificar que el email coincida (seguridad adicional)
                    if (!string.IsNullOrEmpty(email) && 
                        !string.Equals(user.email, email, StringComparison.OrdinalIgnoreCase))
                        return Results.BadRequest(new { message = "Token no corresponde al usuario" });

                    // 5) Si ya está activo, informar pero no es error
                    if (string.Equals(user.status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
                    {
                        // Generar token de login para auto-login
                        var loginToken = jwt.CreateLoginToken(
                            (long)user.user_id, 
                            (byte)user.role_id, 
                            (string)user.email, 
                            (string)user.status);

                        return Results.Ok(new 
                        { 
                            message = "La cuenta ya estaba verificada",
                            alreadyActive = true,
                            token = loginToken
                        });
                    }

                    // 6) Activar la cuenta
                    var updated = await conn.ExecuteAsync(
                        "UPDATE users SET status='ACTIVE' WHERE user_id=@userId",
                        new { userId });

                    if (updated == 0)
                        return Results.Problem("No se pudo activar la cuenta");

                    // 7) Generar token de login para auto-login
                    var newLoginToken = jwt.CreateLoginToken(
                        (long)user.user_id, 
                        (byte)user.role_id, 
                        (string)user.email, 
                        "ACTIVE");

                    return Results.Ok(new 
                    { 
                        message = "Cuenta verificada exitosamente",
                        token = newLoginToken
                    });
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(new 
                    { 
                        message = "Token inválido o expirado",
                        error = ex.Message 
                    });
                }
            })
            .WithName("VerifyAccount")
            .AllowAnonymous()
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

            return app;
        }
    }
}