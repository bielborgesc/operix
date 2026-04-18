# Handoff — contexto entre sessões

## Última sessão
- Data: 2026-04-18
- Agente: QA
- Tarefa: Fase 3 — Testes unitários de Empresas e Membros

## Fases concluídas ✅

### Fase 1 — Fundação do backend
- 5 projetos ASP.NET em Clean Architecture (API, Application, Domain, Infrastructure, Tests)
- Todas as entidades de domínio, enums, value objects e exceções
- AppDbContext (EF Core 9 + Npgsql), JwtService, middlewares, Program.cs
- Migration `InitialCreate` aplicada no banco

### Fase 2 — Autenticação
- `POST /api/auth/register` — cria usuário, retorna access token + cookie httpOnly
- `POST /api/auth/login` — lockout após 5 tentativas erradas (15 min)
- `POST /api/auth/refresh` — rotação de refresh token via cookie
- `POST /api/auth/logout` — revoga refresh token
- `POST /api/auth/forgot-password` — gera token de reset (2h), envia e-mail
- `POST /api/auth/reset-password` — valida token, atualiza senha
- Migration `AddAuthFeature` aplicada no banco
- 102 testes passando (43 fundação + 59 auth use cases)

### Fase 3 — Empresas e Membros (testes unitários)
- 83 novos testes unitários cobrindo todos os use cases de Companies e Members
- Total acumulado: 185 testes passando (0 falhas)
- Arquivos criados em `Operix.Tests/Unit/Application/`:
  - `CreateCompanyUseCaseTests.cs` (13 testes)
  - `GetCompanyUseCaseTests.cs` (7 testes)
  - `UpdateCompanyUseCaseTests.cs` (10 testes)
  - `GetMembersUseCaseTests.cs` (7 testes)
  - `InviteMemberUseCaseTests.cs` (10 testes)
  - `AcceptInviteUseCaseTests.cs` (12 testes)
  - `UpdateMemberRoleUseCaseTests.cs` (11 testes)
  - `RemoveMemberUseCaseTests.cs` (13 testes)

### Stack de versões
- .NET: net10.0 (SDK 10.0.200-preview)
- EF Core: 9.0.4 + Npgsql 9.0.4
- dotnet-ef: 10.0.6

## Estado do frontend
Páginas existentes em `frontend/src/pages/` (mockadas, sem API):
- LoginPage, DashboardPage, OrdensPage, ClientesPage, ClienteDetailPage, FinanceiroPage, ConfiguracoesPage

Páginas faltando:
- RegisterPage, ForgotPasswordPage, ResetPasswordPage, OnboardingPage, OrcamentosPage
- Camada de serviços: authStore, companyStore, axios.ts com interceptors

## Pendente — próxima fase
### Fase 3 — Empresas e membros (backend — endpoints)
- [ ] `GET/POST /api/companies`
- [ ] `GET/PUT /api/companies/:id`
- [ ] `GET /api/companies/:id/members`
- [ ] `POST /api/companies/:id/members/invite` + envio de e-mail
- [ ] `PUT /api/companies/:id/members/:memberId/role`
- [ ] `DELETE /api/companies/:id/members/:memberId`
- [ ] Fluxo de aceitação de convite (token, expiração 72h)
- [ ] `PolicyAttribute` de autorização por papel
- [ ] Testes de integração para os endpoints de Companies e Members

### Fase 3 — Empresas e membros (frontend)
- [ ] `companyStore.ts` (Zustand — empresa ativa)
- [ ] Seletor de empresa na sidebar
- [ ] Aba Membros em `ConfiguracoesPage` conectada à API

## Notas importantes
- Banco: `Host=localhost;Port=5432;Database=operix;Username=postgres;Password=postgres`
- Docker: `docker start operix-postgres` para subir o banco
- Monorepo: frontend em `frontend/`, backend em `backend/`
- EmailService é stub (loga no console) — SMTP a configurar antes do deploy
