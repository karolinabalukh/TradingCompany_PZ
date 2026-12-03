using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using Microsoft.Net.Http.Headers;
using Moq;
using NUnit.Framework;
using shopBL;
using shopDTO;
using shopMVC.Controllers;
using shopMVC.Models;

namespace shopMVC_Tests
{
    [TestFixture]
    public class HomeControllerTests
    {
        private Mock<IProductService> _productService = null!;
        private Mock<IMapper> _mapper = null!;

        private FakeLogger<HomeController> _logger = null!;
        private FakeTimeProvider _timeProvider = null!;

        private HomeController _controller = null!;

        [SetUp]
        public void SetUp()
        {
            _productService =
                new Mock<IProductService>(MockBehavior.Strict);

            _mapper =
                new Mock<IMapper>(MockBehavior.Strict);

            _logger = new FakeLogger<HomeController>();

            _timeProvider = new FakeTimeProvider(
                new DateTimeOffset(
                    2026, 12, 1, 12, 0, 0,
                    TimeSpan.Zero));

            _controller = new HomeController(
                _productService.Object,
                _mapper.Object,
                _logger,
                _timeProvider)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        TraceIdentifier = "test-request-123"
                    },

                    RouteData = new RouteData(),

                    ActionDescriptor =
                        new ControllerActionDescriptor()
                }
            };

            _controller.Url =
                new UrlHelper(_controller.ControllerContext);
        }

        [TearDown]
        public void TearDown()
        {
            _controller.Dispose();
        }



        [TestCase(0)]
        [TestCase(2)]
        public void Index_ReturnsMappedProducts(int count)
        {
            var products = Enumerable.Range(1, count)
                .Select(id => new ProductDTO
                {
                    ProductId = id,
                    ProductName = $"Товар {id}",
                    Price = 1000m * id,
                    QuantityInStock = id * 3
                })
                .ToList();

            var mappedProducts = products
                .Select(product => new ProductDisplayViewModel
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    Price = product.Price,
                    QuantityInStock = product.QuantityInStock
                })
                .ToList();

            _productService
                .Setup(service => service.GetAllProducts())
                .Returns(products);

            _mapper
                .Setup(mapper =>
                    mapper.Map<List<ProductDisplayViewModel>>(
                        It.Is<object>(source =>
                            ReferenceEquals(source, products))))
                .Returns(mappedProducts);

            var result = _controller.Index();

            Assert.That(result, Is.TypeOf<ViewResult>());

            Assert.That(
                ((ViewResult)result).Model,
                Is.SameAs(mappedProducts));

            _productService.Verify(
                service => service.GetAllProducts(),
                Times.Once);

            _mapper.Verify(
                mapper =>
                    mapper.Map<List<ProductDisplayViewModel>>(
                        It.Is<object>(source =>
                            ReferenceEquals(source, products))),
                Times.Once);

            _productService.VerifyNoOtherCalls();
            _mapper.VerifyNoOtherCalls();
        }

        [Test]
        public void Index_LogsProductCount()
        {
            var products = new List<ProductDTO>
            {
                new ProductDTO
                {
                    ProductId = 1,
                    ProductName = "Test product",
                    Price = 1000m,
                    QuantityInStock = 5
                }
            };

            var mappedProducts =
                new List<ProductDisplayViewModel>
                {
                    new ProductDisplayViewModel
                    {
                        ProductId = 1,
                        ProductName = "Test product",
                        Price = 1000m,
                        QuantityInStock = 5
                    }
                };

            _productService
                .Setup(service => service.GetAllProducts())
                .Returns(products);

            _mapper
                .Setup(mapper =>
                    mapper.Map<List<ProductDisplayViewModel>>(
                        It.IsAny<object>()))
                .Returns(mappedProducts);

            _controller.Index();

            var record = _logger.LatestRecord;

            Assert.That(
                record.Level,
                Is.EqualTo(LogLevel.Debug));

            Assert.That(
                record.GetStructuredStateValue("Count"),
                Is.EqualTo("1"));
        }



        [Test]
        public void Privacy_ReturnsViewWithoutCallingServices()
        {
            var result = _controller.Privacy();

            Assert.That(result, Is.TypeOf<ViewResult>());

            _productService.VerifyNoOtherCalls();
            _mapper.VerifyNoOtherCalls();
        }



        [Test]
        public void Error_WithoutActivity_UsesHttpContextTraceIdentifier()
        {
            var previousActivity = Activity.Current;

            try
            {
                Activity.Current = null;

                var result = _controller.Error();

                Assert.That(
                    result,
                    Is.TypeOf<ViewResult>());

                var model = ((ViewResult)result).Model;

                Assert.That(
                    model,
                    Is.TypeOf<ErrorViewModel>());

                Assert.That(
                    ((ErrorViewModel)model!).RequestId,
                    Is.EqualTo("test-request-123"));

                _productService.VerifyNoOtherCalls();
                _mapper.VerifyNoOtherCalls();
            }
            finally
            {
                Activity.Current = previousActivity;
            }
        }

        [Test]
        public void Error_WithActivity_UsesActivityId()
        {
            using var activity =
                new Activity("HomeController.Error.Test")
                    .Start();

            var result = _controller.Error();

            Assert.That(result, Is.TypeOf<ViewResult>());

            var model = ((ViewResult)result).Model;

            Assert.That(
                model,
                Is.TypeOf<ErrorViewModel>());

            Assert.That(
                ((ErrorViewModel)model!).RequestId,
                Is.EqualTo(activity.Id));

            _productService.VerifyNoOtherCalls();
            _mapper.VerifyNoOtherCalls();
        }

        [Test]
        public void Error_ReturnsHttpStatus500()
        {
            var result = _controller.Error();

            Assert.That(result, Is.TypeOf<ViewResult>());

            Assert.That(
                _controller.Response.StatusCode,
                Is.EqualTo(500));

            var model = (ErrorViewModel)
                ((ViewResult)result).Model!;

            Assert.That(model.RequestId, Is.Not.Empty);
        }

        [Test]
        public void Error_LogsRequestIdentifier()
        {
            var result = _controller.Error();

            var model = (ErrorViewModel)
                ((ViewResult)result).Model!;

            var record = _logger.LatestRecord;

            Assert.That(
                record.Level,
                Is.EqualTo(LogLevel.Error));

            Assert.That(
                record.GetStructuredStateValue("RequestId"),
                Is.EqualTo(model.RequestId));
        }




        [TestCase("uk-UA")]
        [TestCase("en-US")]
        public void SetLanguage_ValidCulture_CreatesCookie(
            string culture)
        {
            string returnUrl = "/Home/Index";

            var result = _controller.SetLanguage(
                culture, returnUrl);

            Assert.That(
                result,
                Is.TypeOf<LocalRedirectResult>());

            var cookie = SetCookieHeaderValue.Parse(
                _controller.Response.Headers["Set-Cookie"]
                    .ToString());

            Assert.That(
                cookie.Name.ToString(),
                Is.EqualTo(".AspNetCore.Culture"));

            Assert.That(
                Uri.UnescapeDataString(cookie.Value.ToString()),
                Is.EqualTo($"c={culture}|uic={culture}"));

            Assert.That(cookie.HttpOnly, Is.True);

            Assert.That(
                cookie.Expires,
                Is.EqualTo(
                    _timeProvider.GetUtcNow().AddDays(365)));
        }

        [TestCase("de-DE")]
        [TestCase("fr-FR")]
        [TestCase("")]
        public void SetLanguage_InvalidCulture_ReturnsBadRequest(
            string culture)
        {
            string returnUrl = "/Home/Index";

            var result = _controller.SetLanguage(
                culture, returnUrl);

            Assert.That(
                result,
                Is.TypeOf<BadRequestResult>());

            Assert.That(
                _controller.Response.Headers["Set-Cookie"]
                    .ToString(),
                Is.Empty);
        }

        [Test]
        public void SetLanguage_LocalReturnUrl_RedirectsBack()
        {
            string returnUrl = "/Account/Register";

            var result = _controller.SetLanguage(
                "en-US", returnUrl);

            Assert.That(
                result,
                Is.TypeOf<LocalRedirectResult>());

            var redirect = (LocalRedirectResult)result;

            Assert.That(
                redirect.Url,
                Is.EqualTo(returnUrl));
        }

        [TestCase("https://example.com")]
        [TestCase("//example.com")]
        public void SetLanguage_ExternalReturnUrl_RedirectsHome(
            string returnUrl)
        {
            string culture = "en-US";

            var result = _controller.SetLanguage(
                culture, returnUrl);

            Assert.That(
                result,
                Is.TypeOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(
                redirect.ActionName,
                Is.EqualTo("Index"));
        }

        [Test]
        public void SetLanguage_NoReturnUrl_RedirectsHome()
        {
            string culture = "uk-UA";

            var result = _controller.SetLanguage(
                culture, null);

            Assert.That(
                result,
                Is.TypeOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(
                redirect.ActionName,
                Is.EqualTo("Index"));
        }

        [Test]
        public void SetLanguage_RemovesOldCultureFromReturnUrl()
        {
            string returnUrl =
                "/Home/Index?culture=uk-UA&ui-culture=uk-UA&search=phone";

            var result = _controller.SetLanguage(
                "en-US", returnUrl);

            Assert.That(
                result,
                Is.TypeOf<LocalRedirectResult>());

            var redirect = (LocalRedirectResult)result;

            Assert.That(
                redirect.Url,
                Is.EqualTo("/Home/Index?search=phone"));
        }

        [TestCase("uk-UA")]
        [TestCase("en-US")]
        public void SetLanguage_LogsSelectedCulture(
            string culture)
        {

            _controller.SetLanguage(culture, null);

            var record = _logger.LatestRecord;

            Assert.That(
                record.Level,
                Is.EqualTo(LogLevel.Information));

            Assert.That(
                record.GetStructuredStateValue("Culture"),
                Is.EqualTo(culture));
        }

        [Test]
        public void SetLanguage_HttpsRequest_CreatesSecureCookie()
        {
            _controller.Request.Scheme = "https";

            _controller.SetLanguage("en-US", null);

            var cookie = SetCookieHeaderValue.Parse(
                _controller.Response.Headers["Set-Cookie"]
                    .ToString());

            Assert.That(cookie.Secure, Is.True);

            Assert.That(cookie.HttpOnly, Is.True);
        }




        [TestCase(400)]
        [TestCase(403)]
        [TestCase(404)]
        [TestCase(500)]
        public void StatusCode_ValidCode_ReturnsCorrectModel(
            int code)
        {
            var result = _controller.StatusCode(code);

            Assert.That(result, Is.TypeOf<ViewResult>());

            var view = (ViewResult)result;

            Assert.That(
                view.Model,
                Is.TypeOf<StatusCodeViewModel>());

            var model =
                (StatusCodeViewModel)view.Model!;

            Assert.That(
                model.StatusCode,
                Is.EqualTo(code));

            Assert.That(
                model.IsNotFound,
                Is.EqualTo(code == 404));

            Assert.That(
                _controller.Response.StatusCode,
                Is.EqualTo(code));
        }

        [TestCase(200)]
        [TestCase(999)]
        public void StatusCode_InvalidCode_DefaultsTo404(
            int code)
        {

            var result = _controller.StatusCode(code);

            Assert.That(result, Is.TypeOf<ViewResult>());

            var view = (ViewResult)result;

            var model =
                (StatusCodeViewModel)view.Model!;

            Assert.That(
                model.StatusCode,
                Is.EqualTo(404));

            Assert.That(
                _controller.Response.StatusCode,
                Is.EqualTo(404));
        }

        [Test]
        public void StatusCode_NotFound_ContainsOriginalPath()
        {
            var feature =
                new Mock<IStatusCodeReExecuteFeature>();

            feature
                .SetupGet(value => value.OriginalPath)
                .Returns("/abc/def");

            _controller.HttpContext.Features
                .Set<IStatusCodeReExecuteFeature>(
                    feature.Object);

            var result = _controller.StatusCode(404);

            Assert.That(result, Is.TypeOf<ViewResult>());

            var view = (ViewResult)result;

            var model =
                (StatusCodeViewModel)view.Model!;

            Assert.That(
                model.OriginalPath,
                Is.EqualTo("/abc/def"));

            Assert.That(model.IsNotFound, Is.True);
        }

        [Test]
        public void StatusCode_NotFound_LogsCodeAndPath()
        {
            var feature =
                new Mock<IStatusCodeReExecuteFeature>();

            feature
                .SetupGet(value => value.OriginalPath)
                .Returns("/abc/def");

            _controller.HttpContext.Features
                .Set<IStatusCodeReExecuteFeature>(
                    feature.Object);

            _controller.StatusCode(404);

            var record = _logger.LatestRecord;

            Assert.That(
                record.Level,
                Is.EqualTo(LogLevel.Information));

            Assert.That(
                record.GetStructuredStateValue("StatusCode"),
                Is.EqualTo("404"));

            Assert.That(
                record.GetStructuredStateValue("Path"),
                Is.EqualTo("/abc/def"));
        }
    }
}