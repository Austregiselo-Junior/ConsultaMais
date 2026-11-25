using ASoftwareVersaoFisioterapiaAPI.DTOs.Authorization;
using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ASoftwareVersaoFisioterapiaAPI.Services.Token
{
    public class TokenService : ITokenService
    {
        private readonly JwtSettings _settings;

        public TokenService(IConfiguration configuration)
        {
            _settings = configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();
        }

        public int ExpiresInMinutes => _settings.ExpiraEmMinutos;

        public string GenerateToken(UsuarioLogadoDTO usuario, string jti, DateTime expiraEm)
        {
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, usuario.IdUsuario.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, jti),
                new Claim(JwtRegisteredClaimNames.Name, usuario.Nome),
                new Claim(JwtRegisteredClaimNames.Email, usuario.Email)
            };

            var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));

            var token = new JwtSecurityToken(
                issuer: _settings.Issuer,
                audience: _settings.Audience,
                claims: claims,
                expires: expiraEm,
                signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
