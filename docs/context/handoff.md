# Handoff — contexto entre sessões

## Última sessão
- Data: 2026-04-19
- Agente: Arquiteto + QA
- Tarefa: Fases 4–9 — Backend completo (Clientes, OS, Orçamentos, Financeiro, Dashboard, Configurações)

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
- 102 testes passando

### Fase 3 — Empresas e Membros
- Todos os endpoints CRUD de Companies e Members
- `RequireRoleAttribute` para autorização por papel
- 83 testes unitários
- Migration `AddCompaniesFeature` aplicada

### Fase 4 — Clientes
- `GET/POST/GET:id/PUT/DELETE /api/clients`
- `GET /api/clients/address/{zipCode}` — integração ViaCEP
- Validação CPF/CNPJ com `DocumentValidator`
- Paginação com busca
- Migration `AddClientsFeature` aplicada
- 40 novos testes unitários

### Fase 5 — Ordens de Serviço
- `GET/POST/GET:id/PUT/DELETE /api/service-orders`
- `PATCH /api/service-orders/:id/status` — timeline de status, restrições por papel
- Auto-criação de lançamento financeiro ao concluir OS com valor > 0
- Migration `AddServiceOrdersFeature` aplicada
- 22 novos testes unitários

### Fase 6 — Orçamentos
- `GET/POST/GET:id/PUT/DELETE /api/quotes`
- `PATCH /api/quotes/:id/status` — transições válidas, auto-criação de OS se configurado
- `GET /api/quotes/:id/pdf` — geração de PDF com QuestPDF
- Migration `AddQuotesFeature` aplicada
- 16 novos testes unitários

### Fase 7 — Financeiro
- `GET/POST/GET:id/PUT/DELETE /api/financial`
- `PATCH /api/financial/:id/pay` — marca como pago com data automática
- `OverdueEntriesJob` — atualiza vencidos diariamente (BackgroundService)
- 10 novos testes unitários

### Fase 8 — Dashboard
- `GET /api/dashboard` — KPIs, OS recentes, fluxo de caixa mensal
- Técnico vê apenas suas próprias OS

### Fase 9 — Configurações e Perfil
- `GET/PUT /api/users/me` — perfil do usuário
- `PUT /api/users/me/password` — alterar senha
- `GET/PUT /api/companies/:id/settings` — configurações da empresa

### Total de testes: 273 passando (0 falhas)

### Stack de versões
- .NET: net10.0 (SDK 10.0.200-preview)
- EF Core: 9.0.4 + Npgsql 9.0.4
- dotnet-ef: 10.0.6
- QuestPDF: última versão (community license)

## Estado do frontend
Páginas existentes em `frontend/src/pages/` (mockadas, sem API):
- LoginPage, DashboardPage, OrdensPage, ClientesPage, ClienteDetailPage, FinanceiroPage, ConfiguracoesPage

Páginas faltando:
- RegisterPage, ForgotPasswordPage, ResetPasswordPage, OnboardingPage, OrcamentosPage

## Pendente — próximas fases

### Frontend (todas as fases)
- `lib/axios.ts` — instância axios com interceptors de refresh token
- `stores/authStore.ts` — Zustand: usuário logado e access token
- `stores/companyStore.ts` — Zustand: empresa ativa (persiste X-Company-Id)
- Auth pages: RegisterPage, ForgotPasswordPage, ResetPasswordPage
- OnboardingPage (4 passos após primeiro login)
- Sidebar com seletor de empresa
- Conectar DashboardPage à API
- Clientes: listagem, modais de criar/editar, busca de CEP
- OS: listagem, drawer de detalhes, modal de criar, timeline de status
- Orçamentos: listagem, formulário, preview PDF
- Financeiro: listagem em abas (Receber/Pagar), modais
- Configurações: aba Membros + aba Empresa + aba Orçamentos
- Perfil do usuário

## Notas importantes
- Banco: `Host=localhost;Port=5432;Database=operix;Username=postgres;Password=postgres`
- Docker: `docker start operix-postgres` para subir o banco
- Monorepo: frontend em `frontend/`, backend em `backend/`
- EmailService é stub (loga no console) — SMTP a configurar antes do deploy
- Migrations aplicadas: InitialCreate, AddAuthFeature, AddCompaniesFeature, AddClientsFeature, AddServiceOrdersFeature, AddQuotesFeature
- OverdueEntriesJob roda na inicialização e a cada 24h
