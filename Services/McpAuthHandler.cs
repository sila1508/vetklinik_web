using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetClinic.Data;
using VetClinic.Models;

namespace VetClinic.Services
{
    public class McpBearerAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "McpBearer";

        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public McpBearerAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager)
            : base(options, logger, encoder)
        {
            _db = db;
            _userManager = userManager;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? token = null;

            if (Request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                var value = authHeader.ToString();
                if (value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    token = value["Bearer ".Length..].Trim();
            }

            if (string.IsNullOrEmpty(token) && Request.Headers.TryGetValue("X-Api-Key", out var apiKeyHeader))
            {
                token = apiKeyHeader.ToString().Trim();
            }

            if (string.IsNullOrEmpty(token))
                return AuthenticateResult.NoResult();

            var user = await _db.Users.FirstOrDefaultAsync(u => u.McpApiToken == token);
            if (user == null)
                return AuthenticateResult.Fail("Geçersiz MCP erişim anahtarı.");

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
                new(ClaimTypes.Email, user.Email ?? string.Empty)
            };

            var roles = await _userManager.GetRolesAsync(user);
            foreach (var role in roles)
                claims.Add(new Claim(ClaimTypes.Role, role));

            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);

            return AuthenticateResult.Success(ticket);
        }
    }
}
