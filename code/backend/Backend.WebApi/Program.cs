using Backend.BusinessLogic.Auth;
using Backend.BusinessLogic.Carts;
using Backend.BusinessLogic.Catalog;
using Backend.BusinessLogic.Invoicing;
using Backend.BusinessLogic.Orders;
using Backend.BusinessLogic.Payments;
using Backend.BusinessLogic.Promotions;
using Backend.BusinessLogic.Sessions;
using Backend.DataAccess.Context;
using Backend.DataAccess.Repositories;
using Backend.WebApi.Filters;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    options.Filters.Add<GlobalExceptionFilter>();
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<IPasswordHasherService, PasswordHasherService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IBrandService, BrandService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IPaymentGatewayService, PendingPaymentGatewayService>();
builder.Services.AddScoped<IInvoiceService, ManualInvoiceService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IPromotionService, PromotionService>();
builder.Services.AddScoped<SessionAuthFilter>();
builder.Services.AddScoped<AdminAuthFilter>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

public partial class Program;
