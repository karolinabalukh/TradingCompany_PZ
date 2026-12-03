using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using shopDTO;
using shopMVC.Interfaces;

namespace shopMVC.Security
{
    public class CookieUserSession : IWebUserSession
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly TimeProvider _timeProvider;

        public CookieUserSession(
            IHttpContextAccessor httpContextAccessor,
            TimeProvider timeProvider)
        {
            _httpContextAccessor = httpContextAccessor;
            _timeProvider = timeProvider;
        }

        private HttpContext HttpContext =>
            _httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException(
                "Відсутній поточний HTTP-запит.");

        public Task SignInAsync(UserDTO user, bool isPersistent)
        {
            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.UserId.ToString(CultureInfo.InvariantCulture)),

                new Claim(ClaimTypes.Name, user.Login),

                new Claim(ClaimTypes.GivenName, user.FirstName)
            };

            if (!string.IsNullOrWhiteSpace(user.Role))
            {
                claims.Add(new Claim(ClaimTypes.Role, user.Role));
            }

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            var properties = new AuthenticationProperties
            {
                IsPersistent = isPersistent
            };

            if (isPersistent)
            {
                properties.ExpiresUtc =
                    _timeProvider.GetUtcNow().AddDays(14);
            }

            return HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                properties);
        }

        public Task SignOutAsync()
        {
            return HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}