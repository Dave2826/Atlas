using Microsoft.AspNetCore.Authentication.Cookies;
using Atlas.Configuration;
using Microsoft.AspNetCore.HttpOverrides;
using Atlas.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

// Local development: read .env before building the configuration
DotEnv.Load(Directory.GetCurrentDirectory());

var builder = WebApplication.CreateBuilder(args);

// No decir que servidor es
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// Load configuration from Atlas subfolder
var configPath = Path.Combine(builder.Environment.ContentRootPath, "Atlas");
builder.Configuration
    .SetBasePath(configPath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    // Added again so environment variables and arguments win over the JSON files
    .AddEnvironmentVariables()
    .AddCommandLine(args);

// Static files (CSS, JS) live in Atlas/wwwroot, keep the default provider too (scoped CSS)
builder.Environment.WebRootFileProvider = new CompositeFileProvider(
    builder.Environment.WebRootFileProvider,
    new PhysicalFileProvider(Path.Combine(configPath, "wwwroot")));

// Razor view location fix
builder.Services.Configure<RazorViewEngineOptions>(options => {
    options.ViewLocationFormats.Add("/Atlas/Views/{1}/{0}.cshtml");
    options.ViewLocationFormats.Add("/Atlas/Views/Shared/{0}.cshtml");
});

// Services configuration
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Atlas.Services.AttemptLimiter>();
builder.Services.AddScoped<Atlas.Services.StoreService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options => {
        options.LoginPath = "/Auth/Login";
        options.AccessDeniedPath = "/Auth/AccessDenied";
        options.Events.OnValidatePrincipal = SessionValidator.ValidateAsync;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
    });

// Solo al publicarla detras del proxy de un hosting: asi se sabe que es HTTPS y quien entra de verdad
var behindProxy = builder.Configuration.GetValue<bool>("Atlas:BehindProxy");

if (behindProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        // El proxy del hosting cambia de direccion; solo se cree en el ultimo salto
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

builder.Services.AddDbContext<AtlasDbContext>(options => 
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

await AdminBootstrap.RunAsync(app.Services, app.Configuration, app.Logger);

// Configure the HTTP request pipeline.
if (behindProxy)
    app.UseForwardedHeaders();

app.UseSecurityHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Una direccion que no existe muestra una pagina con salida, no una pantalla en blanco
app.UseStatusCodePagesWithReExecute("/Home/Missing");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseStaticFiles();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();