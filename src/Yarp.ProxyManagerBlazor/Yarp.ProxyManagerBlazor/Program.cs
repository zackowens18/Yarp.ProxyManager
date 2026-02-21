using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Yarp.ProxyManagerBlazor.Components;
using Yarp.ProxyManagerBlazor.Components.Account;
using Yarp.ProxyManagerBlazor.Data;
using Yarp.SqliteConfig;
using Microsoft.Extensions.Configuration;

var builder = WebApplication.CreateBuilder(args);

// configure the host to use json, user secrets, and env vars – this becomes
// the builder.Configuration instance used everywhere
builder.Configuration.AddJsonFile("appsettings.json", optional: true)
      .AddUserSecrets<Program>() 
      .AddEnvironmentVariables();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? "Data Source=example_sqlite.db";
                       
builder.Services.AddDbContext<IYarpDbContext,ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services
    .AddReverseProxy()
    .LoadFromSqlite();
//builder.WebHost.UseKestrel(options =>
//{
//    options.ListenAnyIP(443, configure => 
//        configure.UseHttps(httpOptions => httpOptions.ServerCertificateSelector +=
//    )
//});
// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options=>options.DetailedErrors=true)
    .AddAuthenticationStateSerialization();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityUserAccessor>();
builder.Services.AddScoped<IdentityRedirectManager>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("customPolicy", builder =>
    {
        builder.AllowAnyOrigin();
    });
});

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();
builder.Services.AddAuthorization();


builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

var app = builder.Build();

// Create admin user for testing
using (var scope = app.Services.CreateScope())
{
    var adminEmail = "admin@admin.com";
    var serviceProvider = scope.ServiceProvider;
    var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser != null)
        await userManager.DeleteAsync(adminUser);

    var newUser = new ApplicationUser() { Email = adminEmail, UserName = adminEmail, EmailConfirmed = true };
    var createdUser = await userManager.CreateAsync(newUser, "IamAnAdminUser123@") ?? throw new Exception("Unable to create User"); // TODO moved to env var
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

//app.UseHttpsRedirection();

app.UseCors();

app.MapReverseProxy();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();


app.Run();
