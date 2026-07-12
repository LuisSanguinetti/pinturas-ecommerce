using System.Threading.RateLimiting;
using Backend.BusinessLogic.Auditing;
using Backend.BusinessLogic.Auth;
using Backend.BusinessLogic.Carts;
using Backend.BusinessLogic.Catalog;
using Backend.BusinessLogic.Importing;
using Backend.BusinessLogic.Invoicing;
using Backend.BusinessLogic.Orders;
using Backend.BusinessLogic.Payments;
using Backend.BusinessLogic.Promotions;
using Backend.BusinessLogic.Sessions;
using Backend.BusinessLogic.Storage;
using Backend.DataAccess.Context;
using Backend.DataAccess.Repositories;
using Backend.WebApi.Background;
using Backend.WebApi.Filters;
using Backend.WebApi.Startup;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicy = "StorefrontAndAdmin";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials());
});

// Behind Render's proxy the app receives HTTP; trust X-Forwarded-For/Proto so
// HTTPS redirection and client IPs (rate limiting) work correctly.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Abuse protection: a generous global per-IP ceiling, plus a tight policy on the
// auth endpoints (brute force / bot signups). 429 on rejection.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 300,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));

    options.AddFixedWindowLimiter("auth", limiterOptions =>
    {
        limiterOptions.PermitLimit = 10;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueLimit = 0;
    });
});

builder.Services.AddControllers(options =>
{
    options.Filters.Add<GlobalExceptionFilter>();
    options.Filters.Add<AuditActionFilter>();
});

// Per-request diagnostic logging (method, path, status, duration) — no headers or
// bodies, so tokens/passwords are never logged. Goes to the console / host log viewer.
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.RequestMethod
        | Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.RequestPath
        | Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.ResponseStatusCode
        | Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.Duration;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<IPasswordHasherService, PasswordHasherService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ISectionService, SectionService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IBrandService, BrandService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IPaymentGatewayService, PendingPaymentGatewayService>();
builder.Services.AddScoped<IInvoiceService, ManualInvoiceService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IPromotionService, PromotionService>();
builder.Services.AddScoped<IImageStorageService, NotConfiguredImageStorageService>();
builder.Services.AddScoped<IProductImportParser, CsvProductImportParser>();
builder.Services.AddScoped<IProductImporter, ProductImporter>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<SessionAuthFilter>();
builder.Services.AddScoped<AdminAuthFilter>();
builder.Services.AddScoped<AuditActionFilter>();

builder.Services.AddHostedService<CleanupService>();

var app = builder.Build();

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpLogging();
app.UseHttpsRedirection();
app.UseCors(CorsPolicy);
// CSRF guard for cookie-authenticated unsafe requests (runs after CORS so the
// preflight is already handled).
app.UseMiddleware<Backend.WebApi.Middleware.CsrfOriginMiddleware>();
app.UseRateLimiter();
app.MapControllers();

await DbInitializer.InitializeAsync(app);

app.Run();

public partial class Program;
