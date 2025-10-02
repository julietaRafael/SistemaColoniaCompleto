using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Colonia.LoginApi.Services
{
    public sealed class JwtService
    {
        public string Issuer { get; }
        public string Audience { get; }
        public SymmetricSecurityKey SigningKey { get; }
        public TokenValidationParameters ValidationParams { get; }

        public JwtService(IConfiguration cfg)
        {
            var s = cfg.GetSection("Jwt");
            Issuer = s["Issuer"]!;
            Audience = s["Audience"]!;
            var key = s.GetValue<string>("Key") ?? throw new InvalidOperationException("Jwt:Key no configurada");
            SigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            ValidationParams = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ValidIssuer = Issuer,
                ValidAudience = Audience,
                IssuerSigningKey = SigningKey,
                ClockSkew = TimeSpan.FromMinutes(2)
            };
        }

        public string CreateLoginToken(long userId, byte roleId, string email, string status)
        {
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim("role_id", roleId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, email),
                new Claim("status", status)
            };
            var creds = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(Issuer, Audience, claims,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddHours(8),
                signingCredentials: creds);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public string CreateVerifyToken(long userId, string email)
        {
            var claims = new[]
            {
                new Claim("purpose", "email-verify"),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, email),
            };
            var creds = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(Issuer, Audience, claims,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddHours(24),
                signingCredentials: creds);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public ClaimsPrincipal Validate(string token) =>
            new JwtSecurityTokenHandler().ValidateToken(token, ValidationParams, out _);
    }
}
