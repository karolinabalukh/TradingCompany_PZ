using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Localization;
using Moq;
using NUnit.Framework;
using shopBL;
using shopDTO;
using shopMVC.Controllers;
using shopMVC.Interfaces;
using shopMVC.Models;
using shopMVC.Localization;

namespace shopMVC_Tests
{
    [TestFixture]
    public class AccountControllerTests
    {
        private Mock<IAuthService> _authService = null!;
        private Mock<IWebUserSession> _userSession = null!;
        private Mock<IStringLocalizer<SharedResource>> _localizer = null!;

        private FakeLogger<AccountController> _logger = null!;
        private AccountController _controller = null!;

        [SetUp]
        public void SetUp()
        {
            _authService =
                new Mock<IAuthService>(MockBehavior.Strict);

            _userSession =
                new Mock<IWebUserSession>(MockBehavior.Strict);

            _logger = new FakeLogger<AccountController>();

            _localizer =
                new Mock<IStringLocalizer<SharedResource>>();

            _localizer
                .Setup(localizer => localizer[It.IsAny<string>()])
                .Returns((string key) =>
                    new LocalizedString(key, key));

            _localizer
                .Setup(localizer => localizer[
                    It.IsAny<string>(),
                    It.IsAny<object[]>()])
                .Returns((string key, object[] args) =>
                    new LocalizedString(
                        key, string.Format(key, args)));

            var context = new DefaultHttpContext();

            var tempDataProvider =
                new Mock<ITempDataProvider>();

            tempDataProvider
                .Setup(provider => provider.LoadTempData(context))
                .Returns(new Dictionary<string, object>());

            _controller = new AccountController(
                _authService.Object,
                _userSession.Object,
                _logger,
                _localizer.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = context,
                    RouteData = new RouteData(),
                    ActionDescriptor =
                        new ControllerActionDescriptor()
                },

                TempData = new TempDataDictionary(
                    context,
                    tempDataProvider.Object)
            };

            _controller.Url =
                new UrlHelper(_controller.ControllerContext);
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
        }



        [Test]
        public void Register_Get_ReturnsEmptyForm()
        {
            var result = _controller.Register();

            Assert.That(result, Is.TypeOf<ViewResult>());
            var model = ((ViewResult)result).Model;
            Assert.That(model, Is.TypeOf<RegisterViewModel>());
            Assert.That(
                ((RegisterViewModel)model!).Login,
                Is.Empty);

            _authService.VerifyNoOtherCalls();
            _userSession.VerifyNoOtherCalls();
        }




        [TestCase(nameof(RegisterViewModel.Login),
            "Введіть логін.")]
        [TestCase(nameof(RegisterViewModel.FirstName),
            "Введіть ім’я.")]
        [TestCase(nameof(RegisterViewModel.LastName),
            "Введіть прізвище.")]
        [TestCase(nameof(RegisterViewModel.Email),
            "Введіть email.")]
        [TestCase(nameof(RegisterViewModel.Password),
            "Введіть пароль.")]
        [TestCase(nameof(RegisterViewModel.ConfirmPassword),
            "Паролі не збігаються.")]
        [TestCase(nameof(RegisterViewModel.SecretWord),
            "Введіть ключове слово.")]
        [TestCase(nameof(RegisterViewModel.CardNumber),
            "Введіть номер картки.")]
        public void Register_InvalidModel_ReturnsFormWithoutCallingService(
            string field,
            string message)
        {
            var model = NewRegistration();
            _controller.ModelState.AddModelError(
                field, message);

            var result = _controller.Register(model);

  
            AssertReturnedForm(result, model);
            Assert.That(
                _controller.ModelState[field]!
                    .Errors.Single().ErrorMessage,
                Is.EqualTo(message));
            Assert.That(
                _controller.TempData.ContainsKey("StatusMessage"),
                Is.False);

            _authService.VerifyNoOtherCalls();
            _userSession.VerifyNoOtherCalls();
        }

        [Test]
        public void Register_Success_ForwardsDataAndRedirectsToLogin()
        {
            var model = NewRegistration();

            UserDTO? capturedUser = null;
            BankCardDTO? capturedCard = null;

            _authService
                .Setup(service => service.RegisterGuest(
                    It.IsAny<UserDTO>(),
                    It.IsAny<BankCardDTO>(),
                    model.Password,
                    model.ConfirmPassword))
                .Callback<UserDTO, BankCardDTO, string, string>(
                    (user, card, password, confirm) =>
                    {
                        capturedUser = user;
                        capturedCard = card;
                    });

            var result = _controller.Register(model);

            Assert.That(
                result,
                Is.TypeOf<RedirectToActionResult>());
            Assert.That(
                ((RedirectToActionResult)result).ActionName,
                Is.EqualTo("Login"));
            Assert.That(
                _controller.TempData["StatusMessage"],
                Is.EqualTo(
                    "Обліковий запис створено. Увійдіть зі своїм логіном і паролем."));
            Assert.That(capturedUser, Is.Not.Null);
            Assert.That(capturedCard, Is.Not.Null);
            Assert.That(capturedUser!.Login,
                Is.EqualTo(model.Login));
            Assert.That(capturedUser.FirstName,
                Is.EqualTo(model.FirstName));
            Assert.That(capturedUser.LastName,
                Is.EqualTo(model.LastName));
            Assert.That(capturedUser.Email,
                Is.EqualTo(model.Email));
            Assert.That(capturedUser.SecretWord,
                Is.EqualTo(model.SecretWord));
            Assert.That(capturedUser.Phone,
                Is.EqualTo(model.Phone));
            Assert.That(capturedUser.Address,
                Is.EqualTo(model.Address));
            Assert.That(capturedUser.Gender,
                Is.EqualTo(model.Gender));
            Assert.That(capturedCard!.Number,
                Is.EqualTo("4111111111111111"));
            _authService.Verify(
                service => service.RegisterGuest(
                    It.IsAny<UserDTO>(),
                    It.IsAny<BankCardDTO>(),
                    model.Password,
                    model.ConfirmPassword),
                Times.Once);
            _authService.VerifyNoOtherCalls();
            _userSession.VerifyNoOtherCalls();
        }

        [Test]
        public void Register_BusinessErrors_ReturnsAllMessages()
        {
            var model = NewRegistration();
            var errors = new List<string>
            {
                "Користувач з таким логіном вже існує.",
                "Невірний формат номеру картки."
            };
            _authService
                .Setup(service => service.RegisterGuest(
                    It.IsAny<UserDTO>(),
                    It.IsAny<BankCardDTO>(),
                    model.Password,
                    model.ConfirmPassword))
                .Throws(new BusinessRuleException(errors));

 
            var result = _controller.Register(model);

            AssertReturnedForm(result, model);
            Assert.That(
                GlobalErrors(),
                Is.EqualTo(errors));
            Assert.That(
                _controller.TempData.ContainsKey("StatusMessage"),
                Is.False);
            _authService.Verify(
                service => service.RegisterGuest(
                    It.IsAny<UserDTO>(),
                    It.IsAny<BankCardDTO>(),
                    model.Password,
                    model.ConfirmPassword),
                Times.Once);
            _authService.VerifyNoOtherCalls();
            _userSession.VerifyNoOtherCalls();
        }

        [Test]
        public void Register_Success_LogsInformation()
        {
            var model = NewRegistration();
            _authService
                .Setup(service => service.RegisterGuest(
                    It.IsAny<UserDTO>(),
                    It.IsAny<BankCardDTO>(),
                    model.Password,
                    model.ConfirmPassword));

            _controller.Register(model);

            var record = _logger.LatestRecord;
            Assert.That(
                record.Level,
                Is.EqualTo(LogLevel.Information));
            Assert.That(
                record.GetStructuredStateValue("Login"),
                Is.EqualTo(model.Login));
            Assert.That(
                record.Message,
                Does.Not.Contain(model.Password));
            Assert.That(
                record.Message,
                Does.Not.Contain(model.SecretWord));
            Assert.That(
                record.Message,
                Does.Not.Contain(model.CardNumber));
            Assert.That(
                record.Message,
                Does.Not.Contain(
                    model.CardNumber.Replace(" ", "")));
        }

        


        [TestCase(null)]
        [TestCase("/Home/Privacy")]
        public void Login_Get_PreservesReturnUrl(
            string? returnUrl)
        {
            var result = _controller.Login(returnUrl);
            Assert.That(result, Is.TypeOf<ViewResult>());

            var model = ((ViewResult)result).Model;
            Assert.That(model, Is.TypeOf<LoginViewModel>());
            Assert.That(
                ((LoginViewModel)model!).ReturnUrl,
                Is.EqualTo(returnUrl));
            _authService.VerifyNoOtherCalls();
            _userSession.VerifyNoOtherCalls();
        }

        [TestCase(nameof(LoginViewModel.Login),
            "Введіть логін.")]
        [TestCase(nameof(LoginViewModel.Password),
            "Введіть пароль.")]
        public async Task Login_InvalidModel_ReturnsFormWithoutCallingServices(
            string field,
            string message)
        {
            var model = NewLogin();
            _controller.ModelState.AddModelError(
                field, message);

            var result = await _controller.Login(model);

            AssertReturnedForm(result, model);
            Assert.That(
                _controller.ModelState[field]!
                    .Errors.Single().ErrorMessage,
                Is.EqualTo(message));
            Assert.That(
                _controller.TempData.ContainsKey("StatusMessage"),
                Is.False);
            _authService.VerifyNoOtherCalls();
            _userSession.VerifyNoOtherCalls();
        }


        [TestCase("unknown_user", "Password123!")]
        [TestCase("test_user", "WrongPassword!")]
        public async Task Login_RejectedCredentials_ReturnsGenericError(
            string login,
            string password)
        {
            var model = new LoginViewModel
            {
                Login = login,
                Password = password
            };
            _authService
                .Setup(service => service.ValidateCredentials(
                    login, password))
                .Returns((UserDTO?)null);

            var result = await _controller.Login(model);

            AssertReturnedForm(result, model);

            Assert.That(
                GlobalErrors(),
                Is.EqualTo(new[]
                {
                    "Неправильний логін або пароль."
                }));

            Assert.That(
                _controller.TempData.ContainsKey("StatusMessage"),
                Is.False);

            _authService.Verify(
                service => service.ValidateCredentials(
                    login, password),
                Times.Once);

            _authService.VerifyNoOtherCalls();
            _userSession.VerifyNoOtherCalls();
        }


        [TestCase(false)]
        [TestCase(true)]
        public async Task Login_Success_ForwardsRememberMeAndRedirectsHome(
            bool rememberMe)
        {

            var model = NewLogin();
            model.RememberMe = rememberMe;
            var user = ArrangeSuccessfulLogin(model);

            var result = await _controller.Login(model);

            AssertHomeRedirect(result);

            Assert.That(
                _controller.TempData["StatusMessage"],
                Is.EqualTo("Вітаємо, Тетяна!"));

            VerifySuccessfulLogin(model, user);
        }

        [TestCase("/Home/Privacy")]
        [TestCase("~/Home/Privacy")]
        public async Task Login_LocalReturnUrl_ReturnsLocalRedirect(
            string returnUrl)
        {
            var model = NewLogin();
            model.ReturnUrl = returnUrl;
            var user = ArrangeSuccessfulLogin(model);

            var result = await _controller.Login(model);

            Assert.That(
                result,
                Is.TypeOf<LocalRedirectResult>());
            Assert.That(
                ((LocalRedirectResult)result).Url,
                Is.EqualTo(returnUrl));

            VerifySuccessfulLogin(model, user);
        }

        [TestCase("https://example.com/sign-in")]
        [TestCase("//example.com/sign-in")]
        public async Task Login_ExternalReturnUrl_RedirectsHome(
            string returnUrl)
        {
            var model = NewLogin();
            model.ReturnUrl = returnUrl;
            var user = ArrangeSuccessfulLogin(model);

            var result = await _controller.Login(model);

            AssertHomeRedirect(result);
            VerifySuccessfulLogin(model, user);
        }

        [Test]
        public async Task Login_InvalidCredentials_LogsWarning()
        {
            var model = new LoginViewModel
            {
                Login = "test_user",
                Password = "WrongPassword123"
            };

            _authService
                .Setup(service => service.ValidateCredentials(
                    model.Login, model.Password))
                .Returns((UserDTO?)null);

            var result = await _controller.Login(model);

            Assert.That(result, Is.TypeOf<ViewResult>());

            var record = _logger.LatestRecord;

            Assert.That(
                record.Level,
                Is.EqualTo(LogLevel.Warning));

            Assert.That(
                record.GetStructuredStateValue("Login"),
                Is.EqualTo(model.Login));

            _userSession.Verify(
                session => session.SignInAsync(
                    It.IsAny<UserDTO>(),
                    It.IsAny<bool>()),
                Times.Never);
        }

        [Test]
        public async Task Login_InvalidCredentials_DoesNotLogPassword()
        {
            var model = new LoginViewModel
            {
                Login = "test_user",
                Password = "SecretPassword123"
            };
            _authService
                .Setup(service => service.ValidateCredentials(
                    model.Login, model.Password))
                .Returns((UserDTO?)null);

            await _controller.Login(model);

            var records = _logger.Collector.GetSnapshot();

            Assert.That(records, Is.Not.Empty);

            Assert.That(
                records.All(record =>
                    !record.Message.Contains(model.Password)),
                Is.True);
        }

        [Test]
        public async Task Login_ValidCredentials_LogsInformation()
        {
            var model = NewLogin();
            var user = ArrangeSuccessfulLogin(model);

            var result = await _controller.Login(model);

            AssertHomeRedirect(result);

            var record = _logger.LatestRecord;

            Assert.That(
                record.Level,
                Is.EqualTo(LogLevel.Information));
            Assert.That(
                record.GetStructuredStateValue("Login"),
                Is.EqualTo(user.Login));
            Assert.That(
                record.GetStructuredStateValue("UserId"),
                Is.EqualTo("7"));
            Assert.That(
                record.Message,
                Does.Not.Contain(model.Password));
        }

        [Test]
        public async Task Login_InvalidCredentials_ReturnsLocalizedError()
        {
            var model = NewLogin();

            const string key =
                "Неправильний логін або пароль.";

            const string translatedMessage =
                "Incorrect username or password.";

            _localizer
                .Setup(localizer => localizer[key])
                .Returns(new LocalizedString(
                    key, translatedMessage));

            _authService
                .Setup(service => service.ValidateCredentials(
                    model.Login, model.Password))
                .Returns((UserDTO?)null);


            var result = await _controller.Login(model);

            AssertReturnedForm(result, model);
            Assert.That(
                GlobalErrors(),
                Is.EqualTo(new[] { translatedMessage }));

            _userSession.VerifyNoOtherCalls();
        }



        [Test]
        public void RecoverPassword_Get_ReturnsEmptyForm()
        {
            var result = _controller.RecoverPassword();


            Assert.That(result, Is.TypeOf<ViewResult>());

            var model = ((ViewResult)result).Model;
            Assert.That(
                model,
                Is.TypeOf<PasswordRecoveryViewModel>());
            Assert.That(
                ((PasswordRecoveryViewModel)model!).Login,
                Is.Empty);
            _authService.VerifyNoOtherCalls();
            _userSession.VerifyNoOtherCalls();
        }


        [TestCase(nameof(PasswordRecoveryViewModel.Login),
            "Введіть логін.")]
        [TestCase(nameof(PasswordRecoveryViewModel.SecretWord),
            "Введіть ключове слово.")]
        [TestCase(nameof(PasswordRecoveryViewModel.NewPassword),
            "Введіть новий пароль.")]
        [TestCase(nameof(PasswordRecoveryViewModel.ConfirmPassword),
            "Паролі не збігаються.")]
        public void RecoverPassword_InvalidModel_ReturnsFormWithoutCallingService(
            string field,
            string message)
        {
            var model = NewRecovery();
            _controller.ModelState.AddModelError(
                field, message);

            var result = _controller.RecoverPassword(model);

            AssertReturnedForm(result, model);
            Assert.That(
                _controller.ModelState[field]!
                    .Errors.Single().ErrorMessage,
                Is.EqualTo(message));
            Assert.That(
                _controller.TempData.ContainsKey("StatusMessage"),
                Is.False);
            _authService.VerifyNoOtherCalls();
            _userSession.VerifyNoOtherCalls();
        }

        [Test]
        public void RecoverPassword_RejectedCredentials_ReturnsError()
        {
            var model = NewRecovery();
            _authService
                .Setup(service => service.RecoverPassword(
                    model.Login,
                    model.SecretWord,
                    model.NewPassword))
                .Returns(false);

            var result = _controller.RecoverPassword(model);

            AssertReturnedForm(result, model);
            Assert.That(
                GlobalErrors(),
                Is.EqualTo(new[]
                {
                    "Неправильний логін або ключове слово."
                }));
            Assert.That(
                _controller.TempData.ContainsKey("StatusMessage"),
                Is.False);

            VerifyRecoveryCall(model);
        }

        [Test]
        public void RecoverPassword_Success_RedirectsToLoginWithMessage()
        {
            var model = NewRecovery();
            _authService
                .Setup(service => service.RecoverPassword(
                    model.Login,
                    model.SecretWord,
                    model.NewPassword))
                .Returns(true);

            var result = _controller.RecoverPassword(model);


            Assert.That(
                result,
                Is.TypeOf<RedirectToActionResult>());
            Assert.That(
                ((RedirectToActionResult)result).ActionName,
                Is.EqualTo("Login"));
            Assert.That(
                _controller.TempData["StatusMessage"],
                Is.EqualTo(
                    "Пароль змінено. Увійдіть з новим паролем."));
            VerifyRecoveryCall(model);
        }

        [Test]
        public void RecoverPassword_BusinessErrors_ReturnsAllMessages()
        {
            var model = NewRecovery();
            var errors = new List<string>
            {
                "Пароль не відповідає вимогам.",
                "Виберіть інший пароль."
            };
            _authService
                .Setup(service => service.RecoverPassword(
                    model.Login,
                    model.SecretWord,
                    model.NewPassword))
                .Throws(new BusinessRuleException(errors));

            
            var result = _controller.RecoverPassword(model);

           
            AssertReturnedForm(result, model);
            Assert.That(
                GlobalErrors(),
                Is.EqualTo(errors));
            Assert.That(
                _controller.TempData.ContainsKey("StatusMessage"),
                Is.False);
            VerifyRecoveryCall(model);
        }



        [TestCase(true, LogLevel.Information)]
        [TestCase(false, LogLevel.Warning)]
        public void RecoverPassword_LogsCorrectLevelWithoutSecrets(
            bool success,
            LogLevel expectedLevel)
        {
            var model = NewRecovery();
            _authService
                .Setup(service => service.RecoverPassword(
                    model.Login,
                    model.SecretWord,
                    model.NewPassword))
                .Returns(success);

            _controller.RecoverPassword(model);

            var record = _logger.LatestRecord;
            Assert.That(
                record.Level,
                Is.EqualTo(expectedLevel));
            Assert.That(
                record.GetStructuredStateValue("Login"),
                Is.EqualTo(model.Login));
            Assert.That(
                record.Message,
                Does.Not.Contain(model.SecretWord));
            Assert.That(
                record.Message,
                Does.Not.Contain(model.NewPassword));
        }


        [Test]
        public async Task Logout_AuthenticatedContext_CallsSignOutAndRedirectsHome()
        {
            SetAuthenticatedUser();
            _userSession
                .Setup(session => session.SignOutAsync())
                .Returns(Task.CompletedTask);

            var result = await _controller.Logout();

            AssertHomeRedirect(result);
            Assert.That(
                _controller.TempData["StatusMessage"],
                Is.EqualTo("Ви вийшли із системи."));
            _userSession.Verify(
                session => session.SignOutAsync(),
                Times.Once);
            _userSession.VerifyNoOtherCalls();
            _authService.VerifyNoOtherCalls();
        }

        [Test]
        public async Task Logout_AuthenticatedUser_LogsUserInformation()
        {
            SetAuthenticatedUser();
            _userSession
                .Setup(session => session.SignOutAsync())
                .Returns(Task.CompletedTask);


            await _controller.Logout();


            var record = _logger.LatestRecord;
            Assert.That(
                record.Level,
                Is.EqualTo(LogLevel.Information));
            Assert.That(
                record.GetStructuredStateValue("Login"),
                Is.EqualTo("test_user"));
            Assert.That(
                record.GetStructuredStateValue("UserId"),
                Is.EqualTo("7"));
            _userSession.Verify(
                session => session.SignOutAsync(),
                Times.Once);
        }








        private static RegisterViewModel NewRegistration()
        {
            return new RegisterViewModel
            {
                Login = "test_user",
                FirstName = "Тетяна",
                LastName = "Тестова",
                Email = "test@example.com",
                Phone = "+380501234567",
                Address = "Тестова адреса",
                Gender = "Female",
                SecretWord = "test_secret",
                Password = "Password123!",
                ConfirmPassword = "Password123!",
                CardNumber = "4111 1111 1111 1111"
            };
        }

        private static LoginViewModel NewLogin()
        {
            return new LoginViewModel
            {
                Login = "test_user",
                Password = "Password123!"
            };
        }

        private static PasswordRecoveryViewModel NewRecovery()
        {
            return new PasswordRecoveryViewModel
            {
                Login = "test_user",
                SecretWord = "test_secret",
                NewPassword = "NewPassword123!",
                ConfirmPassword = "NewPassword123!"
            };
        }

        private UserDTO ArrangeSuccessfulLogin(
            LoginViewModel model)
        {
            var user = new UserDTO
            {
                UserId = 7,
                Login = model.Login,
                FirstName = "Тетяна",
                LastName = "Тестова",
                Email = "test@example.com",
                Role = "Guest"
            };

            _authService
                .Setup(service => service.ValidateCredentials(
                    model.Login,
                    model.Password))
                .Returns(user);

            _userSession
                .Setup(session => session.SignInAsync(
                    user, model.RememberMe))
                .Returns(Task.CompletedTask);

            return user;
        }

        private void VerifySuccessfulLogin(
            LoginViewModel model,
            UserDTO user)
        {
            _authService.Verify(
                service => service.ValidateCredentials(
                    model.Login, model.Password),
                Times.Once);

            _userSession.Verify(
                session => session.SignInAsync(
                    user, model.RememberMe),
                Times.Once);

            _authService.VerifyNoOtherCalls();
            _userSession.VerifyNoOtherCalls();
        }

        private void VerifyRecoveryCall(
            PasswordRecoveryViewModel model)
        {
            _authService.Verify(
                service => service.RecoverPassword(
                    model.Login,
                    model.SecretWord,
                    model.NewPassword),
                Times.Once);

            _authService.VerifyNoOtherCalls();
            _userSession.VerifyNoOtherCalls();
        }

        private void SetAuthenticatedUser()
        {
            var identity = new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier, "7"),

                    new Claim(
                        ClaimTypes.Name, "test_user"),

                    new Claim(
                        ClaimTypes.GivenName, "Тетяна"),

                    new Claim(
                        ClaimTypes.Role, "Guest")
                },
                "TestAuthentication");

            _controller.HttpContext.User =
                new ClaimsPrincipal(identity);
        }

        private void AssertReturnedForm(
            IActionResult result,
            object model)
        {
            Assert.That(result, Is.TypeOf<ViewResult>());

            Assert.That(
                ((ViewResult)result).Model,
                Is.SameAs(model));

            Assert.That(
                _controller.ModelState.IsValid,
                Is.False);
        }

        private static void AssertHomeRedirect(
            IActionResult result)
        {
            Assert.That(
                result,
                Is.TypeOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(
                redirect.ControllerName,
                Is.EqualTo("Home"));

            Assert.That(
                redirect.ActionName,
                Is.EqualTo("Index"));
        }

        private string[] GlobalErrors()
        {
            return _controller.ModelState[string.Empty]?
                .Errors
                .Select(error => error.ErrorMessage)
                .ToArray()
                ?? Array.Empty<string>();
        }
    }
}