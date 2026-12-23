using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CreditFlow.Domain.Entities.Auth;
using Microsoft.IdentityModel.Tokens;
namespace CreditFlow.BussinesLogic.Helpers
{
    public class JwtTokenGenerator
    {
        private readonly string _key;
        private readonly int _expirationMinutes;
        public JwtTokenGenerator(string key, int expirationMinutes = 60) { _key = key; _expirationMinutes = expirationMinutes; }
        public string Generate(User user)
        {
            var role = user.Role == null ? string.Empty : user.Role.Name;
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim("UserId", user.Id.ToString()),
                new Claim("Username", user.Username),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, role),
                new Claim("tenant_id", user.TenantId.ToString())
            };
            var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_key)), SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(claims: claims, expires: DateTime.UtcNow.AddMinutes(_expirationMinutes), signingCredentials: credentials);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
