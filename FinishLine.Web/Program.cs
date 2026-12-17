using FinishLine.Web.Infrastructure;
using FinishLine.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Session management - keeps the logged-in user (and the API's session cookie) across pages
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".FinishLine.Web.Session";
    options.IdleTimeout = TimeSpan.FromMinutes(30); // same idle timeout as the API session
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});
builder.Services.AddHttpContextAccessor();

// FinishLine API client (IHttpClientFactory typed client). All data comes from the API -
// this app has no database or Azure access of its own.
var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"]
    ?? throw new InvalidOperationException("ApiSettings:BaseUrl is not configured.");
// Image links: the browser loads banners and profile pictures from the API's /api/images endpoint.
// PublicBaseUrl is the API address as the browser sees it (set in Docker); it defaults to BaseUrl.
var apiPublicBaseUrl = builder.Configuration["ApiSettings:PublicBaseUrl"];
builder.Services.AddSingleton(new ImageUrlResolver(
    string.IsNullOrWhiteSpace(apiPublicBaseUrl) ? apiBaseUrl : apiPublicBaseUrl));
builder.Services.AddTransient<ApiSessionCookieHandler>();
builder.Services.AddHttpClient<FinishLineApiClient>(client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(30);
    })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        UseCookies = false,        // cookies are forwarded per user by ApiSessionCookieHandler
        AllowAutoRedirect = false
    })
    .AddHttpMessageHandler<ApiSessionCookieHandler>();

var app = builder.Build();

// Friendly error pages in every environment - users never see raw errors or stack traces
app.UseExceptionHandler("/Error");
app.UseStatusCodePagesWithReExecute("/Error/{0}");
// In a Docker container the app serves plain HTTP on port 8080 (set in the Dockerfile) and has no
// certificate, so HTTPS redirection and HSTS are only used when running directly on a machine.
var runningInContainer = string.Equals(
    Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase);
if (!runningInContainer)
{
    if (!app.Environment.IsDevelopment())
        app.UseHsts();

    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
