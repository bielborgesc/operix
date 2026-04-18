# Handoff — contexto entre sessões

## Última sessão
- Data: 2026-04-18
- Agente: Arquiteto
- Tarefa: Fase 1 — Fundação do backend

## O que foi feito

### Fase 1 — Concluída ✅
- Scaffold dos 4 projetos ASP.NET: `Operix.API`, `Operix.Application`, `Operix.Domain`, `Operix.Infrastructure` + `Operix.Tests`
- Referências de projeto configuradas (API → Application → Domain ← Infrastructure)
- Estrutura de pastas criada seguindo Clean Architecture
- Todas as entidades de domínio + enums criados:
  - Entidades: User, RefreshToken, Company, CompanyMember, CompanySettings, Client, ServiceOrder, ServiceOrderService, ServiceOrderPart, ServiceOrderStatusHistory, Quote, QuoteItem, FinancialEntry
  - Enums: CompanyRole, MemberStatus, ClientType, ServiceOrderStatus, QuoteStatus, QuoteItemType, DiscountType, FinancialEntryType, FinancialEntryStatus, FinancialEntryOrigin
  - ValueObject: Address (owned por Company e Client)
  - Exceções: NotFoundException, ForbiddenException, BusinessException
- Interfaces da Application: ICompanyContext, IJwtService
- AppDbContext configurado com todos os DbSets, índices e precisão decimal
- JwtService implementado na Infrastructure
- ExceptionMiddleware (mapeia exceções de domínio para HTTP status codes)
- TenantMiddleware + HttpCompanyContext (lê X-Company-Id do header)
- Program.cs configurado: EF Core, JWT, CORS, DI, middlewares
- appsettings.json com connection string local PostgreSQL
- Pacotes: EF Core 9.0.4, Npgsql 9.0.4, JWT Bearer, FluentValidation, BCrypt.Net-Next
- **Migration `InitialCreate` gerada com sucesso**

### Stack de versões fixada
- .NET: net10.0 (SDK 10.0.200-preview)
- EF Core: 9.0.4
- Npgsql EF: 9.0.4
- dotnet-ef: 10.0.6 (compatível com EF Core 9)

## Estado do frontend
Páginas existentes em `frontend/src/pages/` (mockadas, sem API):
- LoginPage, DashboardPage, OrdensPage, ClientesPage, ClienteDetailPage, FinanceiroPage, ConfiguracoesPage

Páginas faltando:
- RegisterPage, ForgotPasswordPage, ResetPasswordPage, OnboardingPage, OrcamentosPage
- Camada de serviços: authStore, companyStore, axios.ts com interceptors

## Sessão anterior (QA — 2026-04-18)
- Agente: QA
- Tarefa: Fase 1 — Testes unitários da fundação

### O que foi feito
- Criados 44 testes unitários, todos passando (`dotnet test`: 44 passed, 0 failed)
- `Operix.Tests/Unit/Domain/RefreshTokenTests.cs` — 5 testes para `RefreshToken.IsActive`
- `Operix.Tests/Unit/Infrastructure/JwtServiceTests.cs` — 13 testes para `JwtService` (GenerateAccessToken + GenerateRefreshToken)
- `Operix.Tests/Unit/API/ExceptionMiddlewareTests.cs` — 15 testes para mapeamento de exceções (404/403/422/500, corpo JSON)
- `Operix.Tests/Unit/API/HttpCompanyContextTests.cs` — 11 testes para `HttpCompanyContext` (CompanyId via header, UserId via claim)
- `Operix.Tests.csproj` atualizado: adicionadas referências a `Operix.API`, `Operix.Infrastructure`; pacotes `Microsoft.AspNetCore.TestHost` e `System.IdentityModel.Tokens.Jwt`
- Removido placeholder `UnitTest1.cs`

---

## Pendente — próxima fase
### Fase 2 — Autenticação (backend)
- [ ] `POST /api/auth/register`
- [ ] `POST /api/auth/login`
- [ ] `POST /api/auth/refresh`
- [ ] `POST /api/auth/logout`
- [ ] `POST /api/auth/forgot-password`
- [ ] `POST /api/auth/reset-password`
- [ ] Bloqueio após 5 tentativas erradas (15 min) — precisa de tabela de tentativas ou Redis
- [ ] Rodar `dotnet ef database update` para criar o banco (PostgreSQL local deve estar rodando na porta 5432)

## Notas importantes
- O banco local deve ter: `Host=localhost;Port=5432;Database=operix;Username=postgres;Password=postgres`
- Antes de rodar as migrations no banco: `dotnet ef database update --project Operix.Infrastructure --startup-project Operix.API`
- Monorepo: frontend em `frontend/`, backend em `backend/`
