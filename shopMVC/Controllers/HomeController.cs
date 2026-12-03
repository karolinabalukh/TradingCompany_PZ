using System.Diagnostics;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using shopBL;
using shopMVC.Models;
using shopMVC.Interfaces;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.WebUtilities;
using shopMVC.Localization;




namespace shopMVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly IProductService _productService;
        private readonly IMapper _mapper;
        private readonly ILogger<HomeController> _logger;
        private readonly TimeProvider _timeProvider;
        private static readonly TimeSpan LanguageCookieDuration =
            TimeSpan.FromDays(365);

        public HomeController(
            IProductService productService,
            IMapper mapper,
            ILogger<HomeController> logger,
            TimeProvider timeProvider)
        {
            _productService = productService;
            _mapper = mapper;
            _logger = logger;
            _timeProvider = timeProvider;
        }

        public IActionResult Index()
        {
            var products = _productService.GetAllProducts();

            var model = _mapper
                .Map<List<ProductDisplayViewModel>>(products);

            _logger.LogDebug(
                "Product catalog requested. Product count: {Count}",
                model.Count);

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            var requestId = Activity.Current?.Id
                ?? HttpContext.TraceIdentifier;

            Response.StatusCode = 500;

            _logger.LogError(
                "Request {RequestId} failed",
                requestId);

            return View(new ErrorViewModel
            {
                RequestId = requestId
            });
        }

        [AllowAnonymous]
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public new IActionResult StatusCode(int code)
        {
            if (code < 400 || code > 599)
            {
                code = 404;
            }

            var feature = HttpContext.Features
                .Get<IStatusCodeReExecuteFeature>();

            Response.StatusCode = code;

            _logger.LogInformation(
                "Status code {StatusCode} for {Path}",
                code,
                feature?.OriginalPath);

            return View(new StatusCodeViewModel
            {
                StatusCode = code,
                OriginalPath = feature?.OriginalPath
            });
        }


        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetLanguage(
                string culture,
                string? returnUrl)
        {
            if (!AppCultures.Supported.Contains(culture))
            {
                return BadRequest();
            }

            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(
                    new RequestCulture(culture)),
                new CookieOptions
                {
                    Expires = _timeProvider.GetUtcNow()
                        .Add(LanguageCookieDuration),

                    IsEssential = true,
                    HttpOnly = true,
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax
                });

            _logger.LogInformation(
                "Language changed to {Culture}", culture);

            if (!string.IsNullOrEmpty(returnUrl)
                && Url.IsLocalUrl(returnUrl))
            {
                var parts = returnUrl.Split('?', 2);

                var query = QueryHelpers.ParseQuery(
                    parts.Length > 1 ? parts[1] : "");

                query.Remove("culture");
                query.Remove("ui-culture");

                var target = QueryHelpers.AddQueryString(
                    parts[0], query);

                return LocalRedirect(target);
            }

            return RedirectToAction(nameof(Index));
        }


    }
}