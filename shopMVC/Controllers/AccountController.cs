using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Localization;
using System.Security.Claims;
using shopBL;
using shopMVC.Models;
using shopMVC.Interfaces;
using shopMVC.Localization;

namespace shopMVC.Controllers
{
    [ResponseCache(
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;
        private readonly IWebUserSession _userSession;
        private readonly ILogger<AccountController> _logger;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public AccountController(
            IAuthService authService,
            IWebUserSession userSession,
            ILogger<AccountController> logger,
            IStringLocalizer<SharedResource> localizer)
        {
            _authService = authService;
            _userSession = userSession;
            _logger = logger;
            _localizer = localizer;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogDebug(
                    "Registration form validation failed");

                return View(model);
            }

            try
            {
                _authService.RegisterGuest(
                    model.ToUserDto(),
                    model.ToCardDto(),
                    model.Password,
                    model.ConfirmPassword);

                _logger.LogInformation(
                    "User {Login} registered successfully",
                    model.Login);

                TempData["StatusMessage"] =
                    _localizer[
                        "Обліковий запис створено. Увійдіть зі своїм логіном і паролем."
                    ].Value;

                return RedirectToAction(nameof(Login));
            }
            catch (BusinessRuleException exception)
            {
                _logger.LogWarning(
                    "Registration rejected by business rules");

                foreach (var error in exception.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        _localizer[error].Value);
                }

                return View(model);
            }
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            return View(new LoginViewModel
            {
                ReturnUrl = returnUrl
            });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogDebug(
                    "Login form validation failed");

                return View(model);
            }

            var user = _authService.ValidateCredentials(
                model.Login,
                model.Password);

            if (user == null)
            {
                _logger.LogWarning(
                    "Failed login attempt for {Login}",
                    model.Login);

                ModelState.AddModelError(
                    string.Empty,
                    _localizer[
                        "Неправильний логін або пароль."
                    ].Value);

                return View(model);
            }

            await _userSession.SignInAsync(
                user,
                model.RememberMe);

            _logger.LogInformation(
                "User {Login} (id {UserId}) signed in",
                user.Login,
                user.UserId);

            TempData["StatusMessage"] =
                _localizer[
                    "Вітаємо, {0}!",
                    user.FirstName
                ].Value;

            if (Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl!);
            }

            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult RecoverPassword()
        {
            return View(new PasswordRecoveryViewModel());
        }


        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RecoverPassword(
            PasswordRecoveryViewModel model)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogDebug(
                    "Password recovery form validation failed");

                return View(model);
            }

            try
            {
                bool success = _authService.RecoverPassword(
                    model.Login,
                    model.SecretWord,
                    model.NewPassword);

                if (!success)
                {
                    _logger.LogWarning(
                        "Failed password recovery for {Login}",
                        model.Login);

                    ModelState.AddModelError(
                        string.Empty,
                        _localizer[
                            "Неправильний логін або ключове слово."
                        ].Value);

                    return View(model);
                }

                _logger.LogInformation(
                    "Password reset successfully for {Login}",
                    model.Login);

                TempData["StatusMessage"] =
                    _localizer[
                        "Пароль змінено. Увійдіть з новим паролем."
                    ].Value;

                return RedirectToAction(nameof(Login));
            }
            catch (BusinessRuleException ex)
            {
                _logger.LogWarning(
                    "Password recovery rejected by business rules");

                foreach (var error in ex.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        _localizer[error].Value);
                }

                return View(model);
            }
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var login = User?.Identity?.Name;

            var userId = User?.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            await _userSession.SignOutAsync();

            _logger.LogInformation(
                "User {Login} (id {UserId}) signed out",
                login,
                userId);

            TempData["StatusMessage"] =
                _localizer["Ви вийшли із системи."].Value;

            return RedirectToAction("Index", "Home");
        }
    }
}