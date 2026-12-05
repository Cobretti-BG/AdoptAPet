namespace AdoptAPet.IntegrationTests.Authentication
{
    using Microsoft.AspNetCore.Authentication;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Options;
    
    using System.Security.Claims;
    using System.Text.Encodings.Web;
    
    using GCommon;

    public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "TestScheme";
        public const string AdminSchemeName = "TestAdminScheme";
        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {

            List<Claim> claims =
            [
                new Claim(ClaimTypes.NameIdentifier,"integration-test-user"),

                new Claim(ClaimTypes.Name,"integration-test-user@example.com")
            ];

            // Only the administrator test scheme receives this role.
            if (Scheme.Name == AdminSchemeName)
            {
                claims.Add(new Claim(ClaimTypes.Role, ApplicationRoles.Administrator));
            }

            ClaimsIdentity identity = new ClaimsIdentity(claims, SchemeName);

            ClaimsPrincipal principal = new ClaimsPrincipal(identity);

            AuthenticationTicket ticket = new AuthenticationTicket(principal, SchemeName);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}