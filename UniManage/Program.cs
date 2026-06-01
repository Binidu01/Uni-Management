using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using UniManage.Data;
using UniManage.Models;

var builder = WebApplication.CreateBuilder(args);

// 1. Server Limits (Crucial for Large Database Uploads)
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 104857600; // 100MB Limit

    // Add HTTPS configuration if needed (for production)
    // options.ListenAnyIP(443, listenOptions =>
    // {
    //     listenOptions.UseHttps(); // For production with certificate
    // });
});

// 2. Enhanced Logging Configuration (Cross-Platform)
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Optional: Add file logging for all platforms
// Install: dotnet add package Serilog.Extensions.Logging.File
// builder.Logging.AddFile("Logs/app-{Date}.txt");

// For Windows only - conditionally add EventLog
if (OperatingSystem.IsWindows())
{
    builder.Logging.AddEventLog();
}

// 3. Database Connection with Timeout and Retry
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.CommandTimeout(300); // 5 minute timeout for large file uploads
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null);
    }));

// 4. Form Multipart Limits (Handles the 'Binary' transfer)
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 104857600; // 100MB
    options.ValueLengthLimit = int.MaxValue;
    options.MemoryBufferThreshold = int.MaxValue;
    options.MultipartHeadersLengthLimit = int.MaxValue;
});

// 5. Identity & Secure Cookies
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options => {
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;

    // Lockout settings for security
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options => {
    options.LoginPath = "/Account/Login";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;

    // HTTPS Cookie Settings
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);

    // Handle cookie authentication events for debugging
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = 401;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// 6. Response Caching and Compression
builder.Services.AddResponseCaching();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

// 7. Add MVC with enhanced error handling
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()); // Add CSRF protection
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(
        _ => "The field is required.");
});

builder.Services.AddRazorPages();

// 8. Configure JSON options for better error messages
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = null;
});

// 9. Add health checks for monitoring (requires package)
// Install: dotnet add package Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>();

var app = builder.Build();

// 10. Global Exception Handling Middleware
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
            var exception = exceptionHandlerPathFeature?.Error;

            // Log the exception
            var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogError(exception, "Unhandled exception occurred at {Path}",
                exceptionHandlerPathFeature?.Path);

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            var response = new
            {
                error = app.Environment.IsDevelopment() ? exception?.Message : "An error occurred",
                stackTrace = app.Environment.IsDevelopment() ? exception?.StackTrace : null,
                path = exceptionHandlerPathFeature?.Path
            };

            await context.Response.WriteAsync(
                System.Text.Json.JsonSerializer.Serialize(response));
        });
    });
    app.UseHsts(); // Adds security headers for HTTPS production
}

// 11. Enable HTTPS Redirection
app.UseHttpsRedirection();

// 12. Add response compression and caching
app.UseResponseCompression();
app.UseResponseCaching();

// 13. Static files with caching
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers.Append("Cache-Control", "public, max-age=600");
    }
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// 14. Map health checks endpoint
app.MapHealthChecks("/health");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

// 15. Configure a custom middleware to log all requests (for debugging)
if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();

        // Log request details for file uploads
        if (context.Request.Method == "POST" && context.Request.ContentType?.Contains("multipart") == true)
        {
            logger.LogInformation("File upload request received at {Path}", context.Request.Path);
            logger.LogInformation("Content-Type: {ContentType}", context.Request.ContentType);
            logger.LogInformation("Content-Length: {ContentLength}", context.Request.ContentLength);
        }

        await next();

        // Log response status
        if (context.Response.StatusCode >= 400)
        {
            logger.LogWarning("Request to {Path} returned {StatusCode}",
                context.Request.Path, context.Response.StatusCode);
        }
    });
}

// 16. Add database migration on startup (optional)
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    try
    {
        if (app.Environment.IsDevelopment())
        {
            // Automatically apply migrations in development
            await dbContext.Database.MigrateAsync();
        }
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating the database.");
    }
}

app.Run();