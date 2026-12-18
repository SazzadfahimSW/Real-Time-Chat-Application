using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using UserRegistration.Models;

namespace UserRegistration.Services
{
    public class JwtService
    {
        public static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);
        public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

        private readonly UserService _userService;
        private readonly byte[] _key;

        public JwtService(UserService userService, IConfiguration configuration)
        {
            _userService = userService;

            var key = configuration["JWTKey"]
                ?? throw new InvalidOperationException("JWTKey is not configured");

            _key = Encoding.UTF8.GetBytes(key);

            if (_key.Length < 32)
                throw new InvalidOperationException("JWTKey must be at least 32 bytes for HMAC-SHA256");
        }

        public async Task<Tokens?> AuthenticateAsync(LoginModel login)
        {
            var user = await _userService.ValidateLoginAsync(login);

            if (user is null) return null;

            return await IssueAsync(user, BuildClaims(user));
        }

        public async Task<Tokens?> RefreshAsync(Tokens? token)
        {
            if (token?.AccessToken is null || token.RefreshToken is null) return null;

            var principal = ReadExpiredToken(token.AccessToken);

            if (principal?.Identity?.Name is null) return null;

            var user = await _userService.FindByUserNameAsync(principal.Identity.Name);

            if (user?.refreshToken?.Token is null) return null;

            if (!CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(user.refreshToken.Token),
                    Encoding.UTF8.GetBytes(token.RefreshToken)))
            {
                return null;
            }

            if (user.refreshToken.ExpireDate <= DateTime.UtcNow) return null;

            return await IssueAsync(user, BuildClaims(user));
        }

        private async Task<Tokens> IssueAsync(User user, List<Claim> claims)
        {
            var refreshToken = GenerateRefreshToken();

            user.refreshToken ??= new RefreshToken();
            user.refreshToken.Token = refreshToken;
            user.refreshToken.ExpireDate = DateTime.UtcNow.Add(RefreshTokenLifetime);

            await _userService.UpdateAsync(user);

            return new Tokens
            {
                AccessToken = CreateAccessToken(claims),
                RefreshToken = refreshToken
            };
        }

        private static List<Claim> BuildClaims(User user) =>
        [
            new Claim("Id", user.Id ?? string.Empty),
            new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
            new Claim(ClaimTypes.Email, user.Email ?? string.Empty)
        ];

        private string CreateAccessToken(List<Claim> claims)
        {
            var handler = new JwtSecurityTokenHandler();

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.Add(AccessTokenLifetime),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(_key),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            return handler.WriteToken(handler.CreateToken(descriptor));
        }

        private ClaimsPrincipal? ReadExpiredToken(string token)
        {
            var parameters = new TokenValidationParameters
            {
                ValidateAudience = false,
                ValidateIssuer = false,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(_key),
                ValidateLifetime = false
            };

            try
            {
                var principal = new JwtSecurityTokenHandler()
                    .ValidateToken(token, parameters, out var securityToken);

                return securityToken is JwtSecurityToken ? principal : null;
            }
            catch (SecurityTokenException)
            {
                return null;
            }
        }

        public static string GenerateRefreshToken() =>
            Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }
}