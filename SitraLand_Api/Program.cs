using System.Threading.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using SitraLand_Api;
using SitraLand_Api.Data;
using SitraLand_Api.Services.Implementations;
using SitraLand_Api.Services.Interfaces;
using SitraLand_Api.Middleware;
using static System.Net.WebRequestMethods;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<DatabaseContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("sqlConnection")));

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IProductsService, ProductsService>();
builder.Services.AddScoped<IImageService, ImageService>();
builder.Services.AddSingleton<IImageVariantService, ImageVariantService>();
builder.Services.AddScoped<IBasketService, BasketService>();
builder.Services.AddScoped<ISiteSettingsService, SiteSettingsService>();
builder.Services.AddScoped<ImageMigrationCoordinator>();

// Apply endpoint-specific rate limits to public authentication and order-creation endpoints.
// RemoteIpAddress must represent the real client IP in production. If the app is
// behind a reverse proxy, configure trusted ForwardedHeaders before enabling
// these policies in production; never trust arbitrary X-Forwarded-For headers.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { message = "تعداد درخواست‌ها بیش از حد مجاز است. لطفاً کمی بعد دوباره تلاش کنید." },
            cancellationToken);
    };

    options.AddPolicy("auth-login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("auth-signup", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    // Prevent automated clients from reserving inventory through repeated fake orders.
    // The limit is deliberately higher than login/signup to avoid disrupting normal shoppers.
    options.AddPolicy("basket-save", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

builder.Services.AddControllers().AddNewtonsoftJson();

builder.Services.AddHttpContextAccessor();
builder.Services.AddResponseCaching();

// The customers are on slow mobile networks, every response is sent compressed.
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[]
    {
        "application/json",
        "application/javascript",
        "text/javascript",
        "application/octet-stream",
        "image/svg+xml"
    });
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSpaStaticFiles(configurations =>
{
    configurations.RootPath = "ClientApp/dist";
});

// Only HTTPS origins may call the production API. Local HTTP origins are
// permitted only in Development so a stale production setting cannot weaken CORS.
var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
var allowedOrigins = SecurityConfiguration.BuildAllowedOrigins(configuredOrigins, builder.Environment.IsDevelopment());
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

builder.Services.ConfigureIdentity();
builder.Services.ConfigureJWT(builder.Configuration);
builder.Services.ConfigureSwagger();

var app = builder.Build();

// Keep internal exception details in server logs; API clients receive a safe response.
app.UseMiddleware<ApiExceptionHandlerMiddleware>();

// Production browser security headers are applied by IIS through the generated
// web.config inside the application's location-scoped system.webServer section,
// covering static files, API responses, and IIS-generated responses.

// Apply pending migrations on startup so deployed schema stays in sync.
using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        db.Database.Migrate();
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Database migration failed on startup.");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// The compression has to run before the static files, otherwise the Angular
// bundle and the product images are sent uncompressed.
app.UseResponseCompression();

// The uploaded images are stored outside the published files, so a deployment
// never overwrites them. The folder is created when it is missing, so the
// middleware is always registered and the images are served as soon as they
// are uploaded.
var productImagesFolder = Path.Combine(app.Environment.ContentRootPath, "Files");
Directory.CreateDirectory(productImagesFolder);

app.UseStaticFiles(new StaticFileOptions()
{
    FileProvider = new PhysicalFileProvider(productImagesFolder),
    RequestPath = new PathString("/Images"),
    OnPrepareResponse = context =>
    {
        // The product images do not change under the same name, so the browser
        // and the mobile networks do not have to download them again.
        context.Context.Response.Headers.CacheControl = "public, max-age=604800";
    }
});

if (!app.Environment.IsDevelopment())
{
    // The bundle files are named with a content hash, so the browser can keep
    // them for a year. The index.html must always be revalidated, otherwise
    // the visitors would keep an old version of the application.
    var spaDist = Path.Combine(app.Environment.ContentRootPath, "ClientApp", "dist");

    if (Directory.Exists(spaDist))
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(spaDist),
            OnPrepareResponse = context =>
            {
                var fileName = Path.GetFileName(context.File.Name);
                context.Context.Response.Headers.CacheControl = fileName == "index.html"
                    ? "no-cache"
                    : "public, max-age=31536000, immutable";
            }
        });
    }
}

app.UseRouting();

app.UseCors("Frontend");
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Every page is served by the single page application, except the API and the
// uploaded images. A photo that is missing on the server must answer with 404
// instead of the index.html of the application, so the browser does not
// download the whole page for a photo that does not exist.
app.MapWhen(x =>
    x.Request.Path.Value?.StartsWith("/api", StringComparison.OrdinalIgnoreCase) == false &&
    x.Request.Path.Value?.StartsWith("/images", StringComparison.OrdinalIgnoreCase) == false &&
    !x.Request.Path.Equals("/sitemap.xml", StringComparison.OrdinalIgnoreCase),
    builder =>
{
    builder.UseSpa(spa =>
    {
        // To learn more about options for serving an Angular SPA from ASP.NET Core,
        // see https://go.microsoft.com/fwlink/?linkid=864501

        spa.Options.SourcePath = "ClientApp";

        // The index.html must always be revalidated, otherwise the visitors would
        // keep an old version of the application.
        spa.Options.DefaultPageStaticFileOptions = new StaticFileOptions
        {
            OnPrepareResponse = context =>
            {
                context.Context.Response.Headers.CacheControl = "no-cache";
            }
        };

        //if (env.IsDevelopment())
        //{
        //  spa.UseAngularCliServer(npmScript: "start");
        //}
    });
});

app.Run();
