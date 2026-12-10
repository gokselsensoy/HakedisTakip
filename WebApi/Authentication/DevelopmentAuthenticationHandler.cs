using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace WebApi.Authentication
{
    /// <summary>
    /// YALNIZCA yerel geliştirme için: her isteği sabit bir geliştirici kullanıcısıyla doğrular.
    /// Program.cs bu şemayı sadece Development ortamında ve Auth:UseDevelopmentAuth=true iken kaydeder.
    /// </summary>
    public class DevelopmentAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "Development";
        public const string UserName = "gelistirici";
        public static readonly Guid UserId = Guid.Parse("00000000-0000-0000-0000-00000000d3e7");

        public DevelopmentAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, UserId.ToString()),
                new Claim("uid", UserId.ToString()),
                new Claim(ClaimTypes.Name, UserName)
            };

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
        }
    }
}
