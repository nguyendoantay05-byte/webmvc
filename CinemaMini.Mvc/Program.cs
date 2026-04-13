using System.Globalization;
using CinemaMini.Mvc.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;

var appRoot = ResolveAppRoot();
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = appRoot,
    WebRootPath = "wwwroot",
});

var supportedCultures = new[]
{
    new CultureInfo("vi-VN"),
    new CultureInfo("en-US"),
};

builder.Services.AddControllersWithViews();
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Services.Configure<AppStateStoreOptions>(builder.Configuration.GetSection("Persistence"));
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(appRoot, "App_Data", "keys")));
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("vi-VN");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
});
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "CinemaMini.Mvc.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromHours(8);
});
builder.Services.AddSingleton<IAppStateStore>(serviceProvider =>
{
    var environment = serviceProvider.GetRequiredService<IWebHostEnvironment>();
    var options = serviceProvider.GetRequiredService<IOptions<AppStateStoreOptions>>().Value;

    return options.Provider.Equals("MySql", StringComparison.OrdinalIgnoreCase)
        ? new MySqlAppStateStore(environment, options, builder.Configuration.GetConnectionString("CinemaMiniMySql"))
        : new JsonAppStateStore(environment, options);
});
builder.Services.AddSingleton<IMovieCatalogStore>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<AppStateStoreOptions>>().Value;
    return options.Provider.Equals("MySql", StringComparison.OrdinalIgnoreCase)
        ? new MySqlMovieCatalogStore(builder.Configuration.GetConnectionString("CinemaMiniMySql"))
        : new DisabledMovieCatalogStore();
});
builder.Services.AddSingleton<IUserCatalogStore>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<AppStateStoreOptions>>().Value;
    return options.Provider.Equals("MySql", StringComparison.OrdinalIgnoreCase)
        ? new MySqlUserCatalogStore(builder.Configuration.GetConnectionString("CinemaMiniMySql"))
        : new DisabledUserCatalogStore();
});
builder.Services.AddSingleton<IRoomCatalogStore>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<AppStateStoreOptions>>().Value;
    return options.Provider.Equals("MySql", StringComparison.OrdinalIgnoreCase)
        ? new MySqlRoomCatalogStore(builder.Configuration.GetConnectionString("CinemaMiniMySql"))
        : new DisabledRoomCatalogStore();
});
builder.Services.AddSingleton<IShowtimeCatalogStore>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<AppStateStoreOptions>>().Value;
    return options.Provider.Equals("MySql", StringComparison.OrdinalIgnoreCase)
        ? new MySqlShowtimeCatalogStore(builder.Configuration.GetConnectionString("CinemaMiniMySql"))
        : new DisabledShowtimeCatalogStore();
});
builder.Services.AddSingleton<ITicketCatalogStore>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<AppStateStoreOptions>>().Value;
    return options.Provider.Equals("MySql", StringComparison.OrdinalIgnoreCase)
        ? new MySqlTicketCatalogStore(builder.Configuration.GetConnectionString("CinemaMiniMySql"))
        : new DisabledTicketCatalogStore();
});
builder.Services.AddSingleton<CinemaStore>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRequestLocalization(app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value);
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllers();

app.Run();

static string ResolveAppRoot()
{
    foreach (var startingPoint in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
        var directory = new DirectoryInfo(startingPoint);
        while (directory is not null)
        {
            var hasProject = File.Exists(Path.Combine(directory.FullName, "CinemaMini.Mvc.csproj"));
            var hasWebRoot = Directory.Exists(Path.Combine(directory.FullName, "wwwroot"));
            if (hasProject && hasWebRoot)
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }
    }

    return Directory.GetCurrentDirectory();
}
