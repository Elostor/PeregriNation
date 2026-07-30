using System.Text;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using PeregriNation.DataAccess;
using PeregriNation.Business;
using Serilog;
using PeregriNation.Entities;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console() 
    .WriteTo.File(
        path: "logs/pereg_.log",
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 3
    )
    .CreateLogger();

builder.Host.UseSerilog();

// Add database context - SQLite
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

// Add Identity
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Configure JWT
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secret = jwtSettings["Secret"];
var issuer = jwtSettings["Issuer"];
var audience = jwtSettings["Audience"];

if (string.IsNullOrEmpty(secret) || secret.Length < 32)
    throw new InvalidOperationException("Invalid JWT secret key configuration.");

var key = Encoding.ASCII.GetBytes(secret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = issuer,
        ValidateAudience = true,
        ValidAudience = audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

// Add services to the container
builder.Services.AddControllersWithViews()
    .AddNewtonsoftJson(options => 
    {
        options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
        options.SerializerSettings.NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore;
    });
builder.Services.AddHttpContextAccessor();

// Add Auth Services
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Add Authorization
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Add Integration Services
builder.Services.AddHttpClient<IWeatherService, OpenMeteoWeatherService>();
builder.Services.AddHttpClient<ICurrencyService, FrankfurterCurrencyService>();
builder.Services.AddHttpClient<ICountryService, CountryService>();
builder.Services.AddHttpClient<IAttractionService, OpenTripMapAttractionService>();
builder.Services.AddHttpClient<IWikipediaService, WikipediaService>();
builder.Services.AddHttpClient<ICityNameService, CityNameService>();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
    options.SerializerOptions.WriteIndented = true;
});

IConfiguration configuration = builder.Configuration;

var app = builder.Build();

// Auto-migrate database on startup (development only)
if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        db.Database.Migrate();

        // Seed roles and admin user
        await SeedRolesAndAdminAsync(roleManager, userManager);

        // Seed countries and cities
        await SeedCountriesAndCitiesAsync(db);
    }
}

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseCors("AllowAll");

// Development: Auto-authenticate as admin user for easier debugging
if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "dev-admin"),
            new Claim(ClaimTypes.Email, "admin@peregrintion.com"),
            new Claim(ClaimTypes.Name, "Dev Admin"),
            new Claim("FullName", "Development Admin"),
            new Claim(ClaimTypes.Role, "Admin")
        };

        var identity = new ClaimsIdentity(claims, "Development");
        var principal = new ClaimsPrincipal(identity);
        context.User = principal;
        await next();
    });
}


app.UseRouting();

// Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// Map API Controllers
app.MapControllers();

// Map MVC - Conventional routing
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Seed functions
async Task SeedRolesAndAdminAsync(RoleManager<IdentityRole> roleManager, UserManager<IdentityUser> userManager)
{
    string[] roles = { "Admin", "User", "Moderator" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    // Create admin user
    string adminEmail = "ybbys";
    string adminPassword = "1234";

    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser == null)
    {
        var newAdmin = new IdentityUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(newAdmin, adminPassword);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(newAdmin, "Admin");
        }
    }
}

async Task SeedCountriesAndCitiesAsync(ApplicationDbContext db)
{
    // Seed Turkey
    if (!db.Countries.Any(c => c.Alpha2Code == "TR"))
    {
        var turkey = new PeregriNation.Entities.Country
        {
            Name = "Turkey",
            Alpha2Code = "TR",
            Capital = "Ankara",
            Region = "Asia",
            Subregion = "Western Asia",
            Area = 783562,
            Population = 85326000,
            Latitude = 39.0,
            Longitude = 35.0,
            Flag = "https://flagcdn.com/tr.svg",
            Timezones = ["Europe/Istanbul"],
            //Languages = new List<Language> { new Language("tr", "tur", "Turkish", "Türkçe") },
            //Currencies = new List<Currency> { new Currency("TRY", "Turkish Lira", "₺") }
        };

        db.Countries.Add(turkey);
        await db.SaveChangesAsync();

        // Seed Turkish cities
        var cities = new List<PeregriNation.Entities.City>
        {
            new PeregriNation.Entities.City
            {
                Name = "Istanbul",
                CountryId = turkey.Id,
                CountryAlpha2Code = "TR",
                Latitude = 41.0082,
                Longitude = 28.9784,
                Description = "The largest city in Turkey, spanning Europe and Asia",
                ImageUrl = "https://images.unsplash.com/photo-1524231217892-6f88f1e0fc2e?w=400",
                CreatedAt = DateTime.UtcNow
            },
            new PeregriNation.Entities.City
            {
                Name = "Antalya",
                CountryId = turkey.Id,
                CountryAlpha2Code = "TR",
                Latitude = 36.8969,
                Longitude = 30.7133,
                Description = "Coastal city famous for beaches and Mediterranean",
                ImageUrl = "https://images.unsplash.com/photo-1506905925346-21bda4d32df4?w=400",
                CreatedAt = DateTime.UtcNow
            },
            new PeregriNation.Entities.City
            {
                Name = "Muğla",
                CountryId = turkey.Id,
                CountryAlpha2Code = "TR",
                Latitude = 37.2157,
                Longitude = 28.3636,
                Description = "Coastal province known for turquoise waters and history",
                ImageUrl = "https://images.unsplash.com/photo-1618883713777-da09d18c4f09?w=400",
                CreatedAt = DateTime.UtcNow
            },
            new PeregriNation.Entities.City
            {
                Name = "Nevşehir",
                CountryId = turkey.Id,
                CountryAlpha2Code = "TR",
                Latitude = 38.7519,
                Longitude = 34.5499,
                Description = "Famous for hot air balloons and unique rock formations",
                ImageUrl = "https://images.unsplash.com/photo-1564399579883-451a5d44ec08?w=400",
                CreatedAt = DateTime.UtcNow
            }
        };

        foreach (var city in cities)
        {
            if (!db.Cities.Any(c => c.Name == city.Name && c.CountryId == turkey.Id))
            {
                db.Cities.Add(city);
            }
        }

        await db.SaveChangesAsync();
    }

    // Seed Greece
    if (!db.Countries.Any(c => c.Alpha2Code == "GR"))
    {
        var greece = new Country
        {
            Name = "Greece",
            Alpha2Code = "GR",
            Capital = "Athens",
            Region = "Europe",
            Subregion = "Southern Europe",
            Area = 131957,
            Population = 10640000,
            Latitude = 39.0,
            Longitude = 22.0,
            Flag = "https://flagcdn.com/gr.svg",
            Timezones = ["Europe/Athens" ],
            //Languages = new List<Language> { new Language("el", "ell", "Greek (modern)", "ελληνικά") },
            //Currencies = new List<Currency> { new Currency("EUR", "Euro", "€") }
        };

        db.Countries.Add(greece);
        await db.SaveChangesAsync();

        var greekCities = new List<PeregriNation.Entities.City>
        {
            new PeregriNation.Entities.City
            {
                Name = "Athens",
                CountryId = greece.Id,
                CountryAlpha2Code = "GR",
                Latitude = 37.9838,
                Longitude = 23.7275,
                Description = "Capital of Greece, home to ancient Acropolis",
                ImageUrl = "https://images.unsplash.com/photo-1570077188670-e3a8d69ac628?w=400",
                CreatedAt = DateTime.UtcNow
            },
            new PeregriNation.Entities.City
            {
                Name = "Mykonos",
                CountryId = greece.Id,
                CountryAlpha2Code = "GR",
                Latitude = 37.4467,
                Longitude = 25.3289,
                Description = "Island paradise with beautiful beaches",
                ImageUrl = "https://images.unsplash.com/photo-1607623814075-e51df1bdc82f?w=400",
                CreatedAt = DateTime.UtcNow
            }
        };

        foreach (var city in greekCities)
        {
            if (!db.Cities.Any(c => c.Name == city.Name && c.CountryId == greece.Id))
            {
                db.Cities.Add(city);
            }
        }

        await db.SaveChangesAsync();
    }
}
