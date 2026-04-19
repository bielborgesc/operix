# Handoff — contexto entre sessões

## Última sessão
- Data: 2026-04-18
- Agente: Arquiteto + Designer
- Tarefa: Fundação do frontend — axios, stores Zustand, autenticação real, migração de páginas

## Fases concluídas ✅

### Fase 1–9 — Backend completo (ver histórico abaixo)

### Fase 10 — Fundação do Frontend ✅
- `frontend/src/types/index.ts` — todos os tipos TypeScript (AuthResponse, UserProfile, Company, Client, ServiceOrder, Quote, FinancialEntry, DashboardData, etc.)
- `frontend/src/lib/axios.ts` — instância Axios com `configureInterceptors()`, interceptors de Authorization + X-Company-Id, refresh token automático, queue de retry
- `frontend/src/stores/authStore.ts` — Zustand com persist: userId, userName, userEmail, accessToken, refreshToken, isAuthenticated
- `frontend/src/stores/companyStore.ts` — Zustand com persist: company ativa, companyId
- `frontend/src/lib/app-context.tsx` — AppProvider real: chama configureInterceptors, busca empresas da API (`GET /api/companies`), define empresa ativa; exporta `getInitials()` helper
- `frontend/src/App.tsx` — ProtectedRoute que redireciona para /login se não autenticado; rota raiz aponta para /dashboard
- `frontend/src/pages/LoginPage.tsx` — login real via API, registro real, onboarding com criação de empresa via API, envio de convites
- `frontend/src/components/TopBar.tsx` — usa authStore + companyStore; seletor de empresas funcional
- Todas as páginas existentes migradas de dummy-data para stores (sem quebrar compilação)
- Backend: `GetCompaniesUseCase` agora retorna `UserCompanyResponse` com papel do usuário; `ICompanyRepository.GetByUserIdAsync` retorna `List<(Company, CompanyRole)>`

## Histórico de fases backend

### Fase 1 — Fundação
- 5 projetos ASP.NET, todas as entidades, JwtService, middlewares, Migration InitialCreate

### Fase 2 — Autenticação
- Login, Register, Refresh, Logout, ForgotPassword, ResetPassword
- Lockout após 5 tentativas (15 min), refresh token rotacionado via cookie

### Fase 3 — Empresas e Membros
- CRUD Companies, convite/aceite de membros, RequireRoleAttribute

### Fase 4 — Clientes
- CRUD + busca CEP (ViaCEP), validação CPF/CNPJ, paginação com busca

### Fase 5 — Ordens de Serviço
- CRUD + mudança de status com timeline, auto-criação de lançamento ao concluir

### Fase 6 — Orçamentos
- CRUD + transições de status, auto-criação de OS, geração de PDF (QuestPDF)

### Fase 7 — Financeiro
- CRUD + marcar como pago, OverdueEntriesJob (24h)

### Fase 8 — Dashboard
- KPIs, OS recentes, fluxo de caixa mensal (Técnico vê apenas suas OS)

### Fase 9 — Configurações e Perfil
- Perfil do usuário (GET/PUT), alterar senha, configurações da empresa

### Total de testes: 273 passando (0 falhas)

## Estado atual do frontend
Páginas com dados reais da API: nenhuma ainda (próximo passo)
Páginas com dados mockados (dummy-data), usando stores para auth/empresa:
- DashboardPage, OrdensPage, FinanceiroPage, ClientesPage, ClienteDetailPage, ConfiguracoesPage

Páginas faltando (a criar):
- OrcamentosPage
- (RegisterPage e OnboardingPage já estão integrados no LoginPage)

## Pendente — próximas fases frontend

### Fase 11 — Dashboard
- Conectar DashboardPage a `GET /api/dashboard`
- Exibir KPIs reais, OS recentes reais, gráfico de fluxo de caixa real

### Fase 12 — Clientes
- ClientesPage: React Query + `GET /api/clients`, modal criar/editar com CEP lookup
- ClienteDetailPage: buscar cliente por ID, OS e lançamentos do cliente

### Fase 13 — Ordens de Serviço
- OrdensPage: listagem real com filtros, drawer de detalhes, modal criar, mudança de status
- Buscar membros da empresa para campo "Responsável"

### Fase 14 — Orçamentos
- Criar OrcamentosPage do zero
- Listagem, formulário completo (itens + desconto), preview PDF

### Fase 15 — Financeiro
- FinanceiroPage: abas Receber/Pagar com dados reais, modais criar/editar, marcar como pago

### Fase 16 — Configurações
- ConfiguracoesPage: conectar aba Membros (`GET /api/companies/:id/members`), aba Empresa (`PUT`), aba Conta (`PUT /api/users/me`, alterar senha)

## Notas importantes
- Banco: `Host=localhost;Port=5432;Database=operix;Username=postgres;Password=postgres`
- Docker: `docker start operix-postgres` para subir o banco
- Monorepo: frontend em `frontend/`, backend em `backend/`
- EmailService é stub (loga no console)
- AuthResponse do backend: `{ accessToken, refreshToken, userId, userName, userEmail }` (sem objeto `user` aninhado)
- `GET /api/companies` retorna `{ data: Array<{ company: CompanyResponse, role: string }> }`
- Refresh token é passado no **body** do POST `/api/auth/refresh` como `{ refreshToken }`, não como cookie (verificar se backend usa cookie ou body)
