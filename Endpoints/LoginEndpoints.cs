using Colonia.LoginApi.Models;
using Colonia.LoginApi.Services;
using Dapper;
using Microsoft.AspNetCore.Http; // por StatusCodes
using MySqlConnector;

namespace Colonia.LoginApi.Endpoints
{
    public static class LoginEndpoints
    {
        // POCO fuerte para evitar problemas con dynamic/DapperRow
        private sealed class UserRow
        {
            public long   user_id        { get; init; }
            public byte   role_id        { get; init; }
            public string email          { get; init; } = default!;
            public string password_hash  { get; init; } = default!;
            public string status         { get; init; } = default!;
        }

        public static IEndpointRouteBuilder MapLoginEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapPost("/auth/login", async (LoginRequest req, MySqlConnection conn, JwtService jwt, IConfiguration cfg) =>
            {
                var email = (req.Email ?? string.Empty).Trim().ToLowerInvariant();

                const string sql = @"SELECT user_id, role_id, email, password_hash, status
                                     FROM users WHERE email=@email LIMIT 1";

                var user = await conn.QuerySingleOrDefaultAsync<UserRow>(sql, new { email });
                if (user is null)
                    return Results.NotFound(new { message = "mail no registrado" });

                // Estado
                if (!string.Equals(user.status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
                    return Results.Json(new { message = "verifica el mail" }, statusCode: StatusCodes.Status403Forbidden);

                // Password de la cuenta
                if (string.IsNullOrEmpty(req.Password) || !BCrypt.Net.BCrypt.Verify(req.Password, user.password_hash))
                    return Results.Unauthorized(); // 401

                // --- Promoción opcional por claves (no obligatorias para entrar) ---
                byte role    = user.role_id;
                byte newRole = role;

                var monSecret   = cfg["Registration:MonitorSecret"];
                var coordSecret = cfg["Registration:CoordinatorSecret"];

                bool coordProvided = !string.IsNullOrWhiteSpace(req.CoordinatorCode);
                bool monProvided   = !string.IsNullOrWhiteSpace(req.MonitorCode);

                // Si se provee alguna clave y es incorrecta -> 403 (feedback claro)
                if (coordProvided && req.CoordinatorCode != coordSecret)
                    return Results.Json(new { message = "clave de coordinador inválida" }, statusCode: StatusCodes.Status403Forbidden);
                if (monProvided && req.MonitorCode != monSecret)
                    return Results.Json(new { message = "clave de monitor inválida" }, statusCode: StatusCodes.Status403Forbidden);

                // Promover según claves válidas (coordinador tiene prioridad)
                if (coordProvided && req.CoordinatorCode == coordSecret)
                {
                    newRole = 3; // COORDINATOR
                }
                else if (monProvided && req.MonitorCode == monSecret)
                {
                    // si ya es 3, queda; si es 1, sube a 2
                    newRole = role < 3 ? (byte)2 : role;
                }

                if (newRole != role)
                {
                    await conn.ExecuteAsync("UPDATE users SET role_id=@r WHERE user_id=@id",
                        new { r = newRole, id = user.user_id });
                    role = newRole;
                }

                // OK → token con rol final
                var token = jwt.CreateLoginToken(user.user_id, role, user.email, user.status);
                return Results.Ok(new LoginResponse(user.user_id, role, user.email, user.status, token));
            })
            .WithName("Login")
            .Produces<LoginResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

            return app;
        }
    }
}
