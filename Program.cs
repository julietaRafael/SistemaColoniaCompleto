using System.IdentityModel.Tokens.Jwt;
using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.FileProviders;
using MySqlConnector;
using Colonia.LoginApi.Data;
using Colonia.LoginApi.Endpoints;
using Colonia.LoginApi.Services;

// No remapear nombres de claims (sub/email)
JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

var builder = WebApplication.CreateBuilder(args);

// CORS global (permite file:// => Origin:null y cualquier origen)
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin()
     .AllowAnyHeader()
     .AllowAnyMethod()
));

builder.Services.AddAuthorization();

// Servicios propios
var jwtSvc = new JwtService(builder.Configuration);
builder.Services.AddSingleton(jwtSvc);
builder.Services.AddSingleton<EmailSender>();
builder.Services.AddMySql(builder.Configuration);

// JWT Bearer
builder.Services.AddAuthentication(o =>
{
    o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    o.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(o =>
{
    o.TokenValidationParameters = jwtSvc.ValidationParams;
});

var app = builder.Build();

// ======= Archivos estáticos desde ./web =======
var webDir = Path.Combine(builder.Environment.ContentRootPath, "web");
Console.WriteLine($"[INFO] ContentRootPath: {builder.Environment.ContentRootPath}");
Console.WriteLine($"[INFO] Buscando directorio web en: {webDir}");
Console.WriteLine($"[INFO] Directorio existe: {Directory.Exists(webDir)}");

if (Directory.Exists(webDir))
{
    var files = Directory.GetFiles(webDir, "*.html");
    Console.WriteLine($"[INFO] Archivos HTML encontrados: {string.Join(", ", files.Select(Path.GetFileName))}");

    // ✅ RESTAURADO: Usar index.html como página por defecto
    app.UseDefaultFiles(new DefaultFilesOptions
    {
        FileProvider = new PhysicalFileProvider(webDir),
        RequestPath = ""
    });

    // Sirve todo el contenido estático de /web en la raíz
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(webDir),
        RequestPath = ""
    });

    Console.WriteLine("[INFO] Archivos estáticos configurados correctamente");
}
else
{
    Console.WriteLine("[WARNING] ⚠️ Directorio /web no encontrado. Los archivos HTML no se servirán.");
    Console.WriteLine("[WARNING] Crea la carpeta 'web' al mismo nivel que Program.cs");
}

// Middleware (IMPORTANTE: orden correcto)
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", timestamp = DateTime.UtcNow }))
   .AllowAnonymous();

// --- Endpoints de debug ---
app.MapGet("/db-ping", async (MySqlConnection conn) =>
{
    try { await conn.OpenAsync(); return Results.Ok("db ok"); }
    catch (Exception ex) { return Results.Problem(ex.Message); }
}).AllowAnonymous();

app.MapGet("/debug/smtp", () =>
{
    var s = builder.Configuration.GetSection("Smtp");
    static string Mask(string? v) => string.IsNullOrEmpty(v) ? "" : (v.Length <= 4 ? "***" : v[..2] + "***" + v[^2..]);
    return Results.Ok(new { Host = s["Host"], Port = s["Port"], User = s["User"], From = s["From"], Pass = Mask(s["Pass"]), UseStartTls = s["UseStartTls"] });
}).AllowAnonymous();

app.MapGet("/debug/app", () =>
{
    var appCfg = builder.Configuration.GetSection("App");
    return Results.Ok(new { FrontBaseUrl = appCfg["FrontBaseUrl"] });
}).AllowAnonymous();

app.MapPost("/debug/send-test", (string to, string subject, string body, EmailSender mailer) =>
{
    try { mailer.Send(to, subject, $"<p>{System.Net.WebUtility.HtmlEncode(body)}</p>"); return Results.Ok(new { ok = true }); }
    catch (Exception ex) { return Results.BadRequest(new { ok = false, error = ex.Message }); }
}).AllowAnonymous();

app.MapDelete("/debug/delete-user", async (string email, MySqlConnection conn, HttpRequest req) =>
{
    var cfgKey = builder.Configuration.GetSection("Debug")["Key"] ?? "1234";
    var hdrKey = req.Headers["X-Debug-Key"].FirstOrDefault();
    if (hdrKey != cfgKey) return Results.Unauthorized();

    var norm = email.Trim().ToLowerInvariant();
    var rows = await conn.ExecuteAsync("DELETE FROM users WHERE email=@email LIMIT 1", new { email = norm });
    return rows == 1 ? Results.Ok(new { deleted = norm }) : Results.NotFound(new { message = "No existe ese email" });
}).AllowAnonymous();

// Endpoints propios
app.MapLoginEndpoints();
app.MapRegisterEndpoints();
app.MapVerifyEndpoints();

Console.WriteLine("[INFO] Aplicación iniciada correctamente");
app.Run();