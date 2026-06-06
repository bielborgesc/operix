using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Operix.API.Middlewares;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Application.UseCases.Companies;
using Operix.Application.UseCases.Members;
using Operix.Application.UseCases.Clients;
using Operix.Application.UseCases.ServiceOrders;
using Operix.Application.UseCases.Quotes;
using Operix.Application.UseCases.Financial;
using Operix.Application.UseCases.Dashboard;
using Operix.Application.UseCases.Users;
using Operix.Application.UseCases.Settings;
using Operix.Application.UseCases.Waitlist;
using Operix.Application.UseCases.Products;
using Operix.Application.UseCases.Sales;
using Operix.Infrastructure.Persistence;
using Operix.Infrastructure.Persistence.Repositories;
using Operix.API.Filters;
using Operix.Infrastructure.Services;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!))
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddScoped<ICompanyContext, HttpCompanyContext>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();
builder.Services.AddScoped<ICompanyMemberRepository, CompanyMemberRepository>();
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<IViaCepService, ViaCepService>();
builder.Services.AddHttpClient<ViaCepService>();

builder.Services.AddScoped<RegisterUseCase>();
builder.Services.AddScoped<LoginUseCase>();
builder.Services.AddScoped<RefreshTokenUseCase>();
builder.Services.AddScoped<LogoutUseCase>();
builder.Services.AddScoped<ForgotPasswordUseCase>();
builder.Services.AddScoped<ResetPasswordUseCase>();

builder.Services.AddScoped<GetCompaniesUseCase>();
builder.Services.AddScoped<CreateCompanyUseCase>();
builder.Services.AddScoped<GetCompanyUseCase>();
builder.Services.AddScoped<UpdateCompanyUseCase>();
builder.Services.AddScoped<GetMembersUseCase>();
builder.Services.AddScoped<InviteMemberUseCase>();
builder.Services.AddScoped<AcceptInviteUseCase>();
builder.Services.AddScoped<UpdateMemberRoleUseCase>();
builder.Services.AddScoped<RemoveMemberUseCase>();

builder.Services.AddScoped<GetClientsUseCase>();
builder.Services.AddScoped<CreateClientUseCase>();
builder.Services.AddScoped<GetClientUseCase>();
builder.Services.AddScoped<UpdateClientUseCase>();
builder.Services.AddScoped<DeleteClientUseCase>();
builder.Services.AddScoped<LookupAddressUseCase>();

builder.Services.AddScoped<IServiceOrderRepository, ServiceOrderRepository>();
builder.Services.AddScoped<IFinancialEntryRepository, FinancialEntryRepository>();
builder.Services.AddScoped<GetServiceOrdersUseCase>();
builder.Services.AddScoped<CreateServiceOrderUseCase>();
builder.Services.AddScoped<GetServiceOrderUseCase>();
builder.Services.AddScoped<UpdateServiceOrderUseCase>();
builder.Services.AddScoped<DeleteServiceOrderUseCase>();
builder.Services.AddScoped<ChangeServiceOrderStatusUseCase>();

builder.Services.AddScoped<IQuoteRepository, QuoteRepository>();
builder.Services.AddScoped<ICompanySettingsRepository, CompanySettingsRepository>();
builder.Services.AddScoped<IQuotePdfService, QuotePdfService>();
builder.Services.AddScoped<IWaitlistRepository, WaitlistRepository>();
builder.Services.AddScoped<AddToWaitlistUseCase>();
builder.Services.AddScoped<GetQuotesUseCase>();
builder.Services.AddScoped<CreateQuoteUseCase>();
builder.Services.AddScoped<GetQuoteUseCase>();
builder.Services.AddScoped<UpdateQuoteUseCase>();
builder.Services.AddScoped<DeleteQuoteUseCase>();
builder.Services.AddScoped<ChangeQuoteStatusUseCase>();
builder.Services.AddScoped<GenerateQuotePdfUseCase>();

builder.Services.AddScoped<GetFinancialEntriesUseCase>();
builder.Services.AddScoped<CreateFinancialEntryUseCase>();
builder.Services.AddScoped<GetFinancialEntryUseCase>();
builder.Services.AddScoped<UpdateFinancialEntryUseCase>();
builder.Services.AddScoped<DeleteFinancialEntryUseCase>();
builder.Services.AddScoped<MarkAsPaidUseCase>();
builder.Services.AddHostedService<OverdueEntriesJob>();

builder.Services.AddScoped<GetDashboardUseCase>();

builder.Services.AddScoped<GetProfileUseCase>();
builder.Services.AddScoped<UpdateProfileUseCase>();
builder.Services.AddScoped<ChangePasswordUseCase>();

builder.Services.AddScoped<GetCompanySettingsUseCase>();
builder.Services.AddScoped<UpdateCompanySettingsUseCase>();

// Products & Stock
builder.Services.AddScoped<IProductCategoryRepository, ProductCategoryRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IStockMovementRepository, StockMovementRepository>();

builder.Services.AddScoped<GetProductCategoriesUseCase>();
builder.Services.AddScoped<CreateProductCategoryUseCase>();
builder.Services.AddScoped<UpdateProductCategoryUseCase>();
builder.Services.AddScoped<DeleteProductCategoryUseCase>();

builder.Services.AddScoped<GetProductsUseCase>();
builder.Services.AddScoped<CreateProductUseCase>();
builder.Services.AddScoped<GetProductByIdUseCase>();
builder.Services.AddScoped<UpdateProductUseCase>();
builder.Services.AddScoped<DeleteProductUseCase>();

builder.Services.AddScoped<CreateVariantUseCase>();
builder.Services.AddScoped<UpdateVariantUseCase>();
builder.Services.AddScoped<DeleteVariantUseCase>();

builder.Services.AddScoped<AdjustStockUseCase>();
builder.Services.AddScoped<GetStockMovementsUseCase>();

// Sales & Cash Register
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ICashRegisterRepository, CashRegisterRepository>();
builder.Services.AddScoped<ISaleRepository, SaleRepository>();
builder.Services.AddScoped<IProductVariantRepository, ProductVariantRepository>();

builder.Services.AddScoped<OpenCashRegisterUseCase>();
builder.Services.AddScoped<CloseCashRegisterUseCase>();
builder.Services.AddScoped<RegisterCashMovementUseCase>();
builder.Services.AddScoped<GetCurrentSessionUseCase>();
builder.Services.AddScoped<GetCashRegisterReportUseCase>();

builder.Services.AddScoped<CreateSaleUseCase>();
builder.Services.AddScoped<CancelSaleUseCase>();
builder.Services.AddScoped<GetSalesUseCase>();
builder.Services.AddScoped<GetSaleByIdUseCase>();
builder.Services.AddScoped<GetSalePdfUseCase>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseCors();
app.UseMiddleware<ExceptionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/api/health", () => Results.Ok());
app.MapControllers();

app.Run();
