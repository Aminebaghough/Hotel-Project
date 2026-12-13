using HotelApp.Core.Interfaces;
using HotelApp.Data.Database;
using HotelApp.Data.Repositories;
using HotelApp.Services;
using HotelApp.Services.Options;
using Microsoft.AspNetCore.Authentication.Cookies;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .WriteTo.File("logs/hotel-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    // Options de configuration (SMTP)
    builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection(SmtpSettings.SectionName));

    // Couche Data (ADO.NET)
    builder.Services.AddSingleton<DatabaseInitializer>();
    builder.Services.AddScoped<IClientRepository, ClientRepository>();
    builder.Services.AddScoped<ITypeChambreRepository, TypeChambreRepository>();
    builder.Services.AddScoped<IChambreRepository, ChambreRepository>();
    builder.Services.AddScoped<IReservationRepository, ReservationRepository>();

    // Couche Services (Logique métier, PDF, QR, Email, Auth)
    builder.Services.AddSingleton<IQrService, QrService>();
    builder.Services.AddSingleton<IPdfService, PdfService>();
    builder.Services.AddScoped<IEmailService, EmailService>();
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IReservationService, ReservationService>();

    // Authentification par cookie et autorisation par rôle
    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromHours(4);
            options.SlidingExpiration = true;
        });

    builder.Services.AddAuthorization();
    builder.Services.AddControllersWithViews();

    var app = builder.Build();

    // Initialisation de la base SQL Server et création du compte client de démonstration
    using (var scope = app.Services.CreateScope())
    {
        var dbInitializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
        dbInitializer.Initialize();

        var clientRepo = scope.ServiceProvider.GetRequiredService<IClientRepository>();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        if (!clientRepo.EmailExists("client@hotelatlas.ma"))
        {
            authService.InscrireClient(
                nom: "Alami",
                prenom: "Salma",
                email: "client@hotelatlas.ma",
                motDePasse: "Client123!",
                telephone: "+212 6 12 34 56 78",
                adresse: "24 Avenue Mohammed V, Marrakech",
                cinPasseport: "EE123456");
        }
    }

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseRouting();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapStaticAssets();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
        .WithStaticAssets();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "L'application HotelApp.Web s'est arrêtée de manière inattendue.");
}
finally
{
    Log.CloseAndFlush();
}
