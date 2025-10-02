using Colonia.LoginApi.Models;
using Colonia.LoginApi.Services;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using System.Net;

namespace Colonia.LoginApi.Endpoints
{
    public static class RegisterEndpoints
    {
        private static string GetVerifyBase(HttpRequest http, IConfiguration cfg)
        {
            var frontBase = cfg.GetSection("App")["FrontBaseUrl"];
            var origin = http.Headers["Origin"].FirstOrDefault();
            return (frontBase ?? origin ?? $"{http.Scheme}://{http.Host}").TrimEnd('/');
        }

        public static IEndpointRouteBuilder MapRegisterEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapPost("/auth/register", async (RegisterRequestDto req, MySqlConnection conn, HttpRequest http,
                                                JwtService jwt, EmailSender mailer, IConfiguration cfg, ILoggerFactory log) =>
            {
                var email = req.Email.Trim().ToLowerInvariant();

                // 1) Email único
                var exists = await conn.ExecuteScalarAsync<int>(
                    "SELECT 1 FROM users WHERE email=@email LIMIT 1", new { email });
                if (exists == 1)
                    return Results.Conflict(new { message = "mail ya registrado" });

                // 2) Crear usuario SIEMPRE como PARENT (1) y INACTIVE
                var hash = BCrypt.Net.BCrypt.HashPassword(req.Password);

                var userId = await conn.ExecuteScalarAsync<long>(
                    @"INSERT INTO users (role_id, first_name, last_name, email, phone, password_hash, status)
                      VALUES (1,@first_name,@last_name,@email,@phone,@hash,'INACTIVE');
                      SELECT LAST_INSERT_ID();",
                    new
                    {
                        first_name = req.FirstName,
                        last_name  = req.LastName,
                        email,
                        phone      = req.Phone,
                        hash
                    });

                // 3) Enviar verificación
                var verifyToken = jwt.CreateVerifyToken(userId, email);
                var verifyUrl = $"{GetVerifyBase(http, cfg)}/verify.html?token={WebUtility.UrlEncode(verifyToken)}";

                try
                {
                    mailer.Send(email, "Verificá tu email — Colonia Vacaciones",
                        $@"<p>Hola {WebUtility.HtmlEncode(req.FirstName)},</p>
                           <p>Verificá tu cuenta:</p>
                           <p><a href=""{verifyUrl}"">Verificar cuenta</a></p>");
                }
                catch (Exception ex)
                {
                    log.CreateLogger("Email").LogError(ex, "Error enviando verificación a {Email}", email);
                }

                return Results.Ok(new RegisterResponseDto(userId, email, verifyUrl));
            })
            .WithName("Register")
            .Produces<RegisterResponseDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status409Conflict);

            return app;
        }
    }
}
