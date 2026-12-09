using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public class BasicAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public BasicAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            UserManager<ApplicationUser> userManager)
            : base(options, logger, encoder)
        {
            _userManager = userManager;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("Authorization", out var authHeaderValues))
                return AuthenticateResult.NoResult();

            if (!AuthenticationHeaderValue.TryParse(authHeaderValues.ToString(), out var header)
                || !header.Scheme.Equals("Basic", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(header.Parameter))
            {
                return AuthenticateResult.NoResult();
            }

            string email;
            string password;
            try
            {
                var bytes = Convert.FromBase64String(header.Parameter);
                var decoded = Encoding.UTF8.GetString(bytes);
                var idx = decoded.IndexOf(':');
                if (idx <= 0)
                    return AuthenticateResult.Fail("Geçersiz kimlik bilgisi formatı.");

                email = decoded[..idx];
                password = decoded[(idx + 1)..];
            }
            catch
            {
                return AuthenticateResult.Fail("Authorization başlığı çözümlenemedi.");
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null || !await _userManager.CheckPasswordAsync(user, password))
                return AuthenticateResult.Fail("E-posta veya şifre hatalı.");

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName ?? email),
                new Claim(ClaimTypes.Email, user.Email ?? email)
            };

            var roles = await _userManager.GetRolesAsync(user);
            foreach (var role in roles)
                claims.Add(new Claim(ClaimTypes.Role, role));

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }
    }
}
