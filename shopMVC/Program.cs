using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using shopBL;
using shopDAL.Entities;
using shopDAL.Repositories;
using shopMVC.Mapping;
using shopMVC.Interfaces;
using shopMVC.Security;
using shopMVC.Middleware;
using shopMVC.Filters;
using shopMVC.Localization;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddLocalization(options =>
{
    options.ResourcesPath = "Resources";
});


builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<LogInvalidModelStateFilter>();
})
.AddViewLocalization()
.AddDataAnnotationsLocalization();


builder.Services.AddOptions<MvcOptions>()
    .Configure<IStringLocalizer<SharedResource>>(
        (options, localizer) =>
        {
            var messages = options.ModelBindingMessageProvider;

            messages.SetAttemptedValueIsInvalidAccessor(
                (value, field) =>
                    localizer[
                        "Значення «{0}» не є допустимим для поля «{1}».",
                        value, field
                    ].Value);

            messages.SetValueIsInvalidAccessor(
                value =>
                    localizer[
                        "Значення «{0}» є некоректним.",
                        value
                    ].Value);

            messages.SetValueMustNotBeNullAccessor(
                field =>
                    localizer[
                        "Поле «{0}» є обов’язковим.",
                        field
                    ].Value);

            messages.SetValueMustBeANumberAccessor(
                field =>
                    localizer[
                        "Поле «{0}» має містити число.",
                        field
                    ].Value);
        });



var connectionString = builder.Configuration
    .GetConnectionString("TradingCompany");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Задайте ConnectionStrings:TradingCompany у User Secrets.");
}



builder.Services.AddDbContext<TradingDbContext>(options =>
    options.UseSqlServer(connectionString));


builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();

builder.Services.AddAutoMapper(configuration =>
    configuration.AddProfile<DtoToViewModelProfile>());

builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IWebUserSession, CookieUserSession>();


builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";

        options.Cookie.Name = "shopMVC.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;

        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();

var app = builder.Build();


app.UseMiddleware<RequestTimingMiddleware>();


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}


app.UseStatusCodePagesWithReExecute(
    "/Home/StatusCode",
    "?code={0}");


app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";

    await next(context);
});

app.UseHttpsRedirection();

app.UseStaticFiles();


app.UseRequestLocalization(options =>
{
    options
        .SetDefaultCulture(AppCultures.Ukrainian)
        .AddSupportedCultures(AppCultures.Supported)
        .AddSupportedUICultures(AppCultures.Supported);

    options.RequestCultureProviders =
        new List<IRequestCultureProvider>
        {
            new QueryStringRequestCultureProvider(),
            new CookieRequestCultureProvider()
        };
});



app.UseRouting();


app.UseAuthentication();
app.UseAuthorization();



app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();