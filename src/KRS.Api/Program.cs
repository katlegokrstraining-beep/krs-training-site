using System.Text;
using KRS.Api.Authorization;
using KRS.Api.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("KrsConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'KrsConnection' was not found.");

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "JWT signing key is missing. Configure Jwt:Key using user secrets locally and an environment variable in production.");

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("The JWT signing key must be at least 32 bytes long.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is not configured.");
var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is not configured.");

builder.Services.AddDbContext<KrsDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<KrsDbContext>()
    .AddDefaultTokenProviders();

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = System.Security.Claims.ClaimTypes.Name,
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
    });

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

builder.Services.AddCors(options =>
{
    options.AddPolicy("KrsWebsite", policy =>
    {
        policy.WithOrigins(
                "https://krstraining.co.za",
                "https://www.krstraining.co.za",
                "http://localhost:5500",
                "http://127.0.0.1:5500",
                "http://localhost:5173",
                "https://localhost:5501")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SystemAdministratorsOnly",
        policy => policy.RequireRole(KrsRoles.SystemAdministrator));

    options.AddPolicy("ManageLearners",
        policy => policy.RequireRole(
            KrsRoles.SystemAdministrator,
            KrsRoles.TrainingCoordinator,
            KrsRoles.Administrator));

    options.AddPolicy("ManageCourses",
        policy => policy.RequireRole(
            KrsRoles.SystemAdministrator,
            KrsRoles.TrainingCoordinator));

    options.AddPolicy("ReviewApplications",
        policy => policy.RequireRole(
            KrsRoles.SystemAdministrator,
            KrsRoles.TrainingCoordinator,
            KrsRoles.Administrator));

    options.AddPolicy("AssessLearners",
        policy => policy.RequireRole(
            KrsRoles.SystemAdministrator,
            KrsRoles.Assessor));

    options.AddPolicy("AccessLearnerPortal",
        policy => policy.RequireRole(
            KrsRoles.SystemAdministrator,
            KrsRoles.Learner));
});

builder.Services.AddOpenApi();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

var app = builder.Build();

await DbInitializer.InitializeAsync(
    app.Services,
    app.Configuration,
    app.Logger);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseCors("KrsWebsite");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public partial class Program { }
