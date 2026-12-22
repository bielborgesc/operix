using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Operix.API.Security;
using Operix.Application.Interfaces;
using Operix.Application.UseCases.Auth;
using Operix.Application.UseCases.Clients;
using Operix.Application.UseCases.Companies;
using Operix.Application.UseCases.Dashboard;
using Operix.Application.UseCases.Financial;
using Operix.Application.UseCases.Members;
using Operix.Application.UseCases.Products;
using Operix.Application.UseCases.Quotes;
using Operix.Application.UseCases.Sales;
using Operix.Application.UseCases.ServiceOrders;
using Operix.Application.UseCases.Settings;
using Operix.Application.UseCases.Users;
using Operix.Application.UseCases.Waitlist;
using Operix.Infrastructure.Persistence;
using Operix.Infrastructure.Persistence.Repositories;
using Operix.Infrastructure.Services;

namespace Operix.API.Configuration;

/// <summary>Composition root: binds every interface to its implementation.</summary>
public static class ServiceRegistration
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<ICompanyMemberRepository, CompanyMemberRepository>();
        services.AddScoped<ICompanySettingsRepository, CompanySettingsRepository>();
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<IServiceOrderRepository, ServiceOrderRepository>();
        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddScoped<IFinancialEntryRepository, FinancialEntryRepository>();
        services.AddScoped<IWaitlistRepository, WaitlistRepository>();
        services.AddScoped<IProductCategoryRepository, ProductCategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductVariantRepository, ProductVariantRepository>();
        services.AddScoped<IStockMovementRepository, StockMovementRepository>();
        services.AddScoped<ICashRegisterRepository, CashRegisterRepository>();
        services.AddScoped<ISaleRepository, SaleRepository>();

        services.AddScoped<ICompanyContext, HttpCompanyContext>();
        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IEmailService, EmailService>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IAttemptLimiter, InMemoryAttemptLimiter>();
        services.AddScoped<ILinkBuilder, LinkBuilder>();
        services.AddScoped<IQuotePdfService, QuotePdfService>();
        services.AddHttpClient<IViaCepService, ViaCepService>(client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddHostedService<OverdueEntriesJob>();

        return services;
    }

    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        services.AddScoped<AuthTokenIssuer>();
        services.AddScoped<RegisterUseCase>();
        services.AddScoped<LoginUseCase>();
        services.AddScoped<RefreshTokenUseCase>();
        services.AddScoped<LogoutUseCase>();
        services.AddScoped<ForgotPasswordUseCase>();
        services.AddScoped<ResetPasswordUseCase>();

        services.AddScoped<GetCompaniesUseCase>();
        services.AddScoped<CreateCompanyUseCase>();
        services.AddScoped<GetCompanyUseCase>();
        services.AddScoped<UpdateCompanyUseCase>();
        services.AddScoped<GetMembersUseCase>();
        services.AddScoped<InviteMemberUseCase>();
        services.AddScoped<RegenerateInviteLinkUseCase>();
        services.AddScoped<AcceptInviteUseCase>();
        services.AddScoped<UpdateMemberRoleUseCase>();
        services.AddScoped<RemoveMemberUseCase>();

        services.AddScoped<GetClientsUseCase>();
        services.AddScoped<CreateClientUseCase>();
        services.AddScoped<GetClientUseCase>();
        services.AddScoped<UpdateClientUseCase>();
        services.AddScoped<DeleteClientUseCase>();
        services.AddScoped<LookupAddressUseCase>();

        services.AddScoped<GetServiceOrdersUseCase>();
        services.AddScoped<CreateServiceOrderUseCase>();
        services.AddScoped<GetServiceOrderUseCase>();
        services.AddScoped<UpdateServiceOrderUseCase>();
        services.AddScoped<DeleteServiceOrderUseCase>();
        services.AddScoped<ChangeServiceOrderStatusUseCase>();

        services.AddScoped<GetQuotesUseCase>();
        services.AddScoped<CreateQuoteUseCase>();
        services.AddScoped<GetQuoteUseCase>();
        services.AddScoped<UpdateQuoteUseCase>();
        services.AddScoped<DeleteQuoteUseCase>();
        services.AddScoped<ChangeQuoteStatusUseCase>();
        services.AddScoped<GenerateQuotePdfUseCase>();

        services.AddScoped<GetFinancialEntriesUseCase>();
        services.AddScoped<GetFinancialTotalsUseCase>();
        services.AddScoped<CreateFinancialEntryUseCase>();
        services.AddScoped<GetFinancialEntryUseCase>();
        services.AddScoped<UpdateFinancialEntryUseCase>();
        services.AddScoped<DeleteFinancialEntryUseCase>();
        services.AddScoped<MarkAsPaidUseCase>();

        services.AddScoped<GetDashboardUseCase>();

        services.AddScoped<GetProfileUseCase>();
        services.AddScoped<UpdateProfileUseCase>();
        services.AddScoped<ChangePasswordUseCase>();

        services.AddScoped<GetCompanySettingsUseCase>();
        services.AddScoped<UpdateCompanySettingsUseCase>();

        services.AddScoped<AddToWaitlistUseCase>();

        services.AddScoped<GetProductCategoriesUseCase>();
        services.AddScoped<CreateProductCategoryUseCase>();
        services.AddScoped<UpdateProductCategoryUseCase>();
        services.AddScoped<DeleteProductCategoryUseCase>();
        services.AddScoped<GetProductsUseCase>();
        services.AddScoped<GetProductByIdUseCase>();
        services.AddScoped<CreateProductUseCase>();
        services.AddScoped<UpdateProductUseCase>();
        services.AddScoped<DeleteProductUseCase>();
        services.AddScoped<CreateVariantUseCase>();
        services.AddScoped<UpdateVariantUseCase>();
        services.AddScoped<DeleteVariantUseCase>();
        services.AddScoped<AdjustStockUseCase>();
        services.AddScoped<GetStockMovementsUseCase>();

        services.AddScoped<GetCurrentSessionUseCase>();
        services.AddScoped<OpenCashRegisterUseCase>();
        services.AddScoped<CloseCashRegisterUseCase>();
        services.AddScoped<RegisterCashMovementUseCase>();
        services.AddScoped<GetCashRegisterReportUseCase>();
        services.AddScoped<GetSalesUseCase>();
        services.AddScoped<GetSaleByIdUseCase>();
        services.AddScoped<CreateSaleUseCase>();
        services.AddScoped<CancelSaleUseCase>();
        services.AddScoped<GetSalePdfUseCase>();

        return services;
    }
}
