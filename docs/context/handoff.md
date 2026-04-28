# Handoff — contexto entre sessões

## Última sessão
- Data: 2026-04-28
- Agente: Designer + Arquiteto
- Tarefa: Segmentação de negócio no onboarding, sidebar adaptativa, waitlist, commits de backlog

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
**Todas as páginas conectadas à API real.** Nenhuma página usa mais dummy-data.

Páginas concluídas:
- LoginPage (auth real)
- DashboardPage (GET /api/dashboard)
- ClientesPage + ClienteDetailPage (CRUD + CEP lookup)
- OrdensPage (CRUD + status transitions + member select)
- OrcamentosPage (CRUD + PDF download + totais em tempo real)
- FinanceiroPage (abas Receber/Pagar + marcar como pago)
- ConfiguracoesPage (aba Empresa PUT, aba Membros com convite/remoção, aba Conta PUT perfil + senha)

## Pendente — próximas fases

### Frontend — tudo concluído ✅
Todas as 16 fases de frontend estão completas. Todos os gaps do PO foram fechados.

### Gaps fechados (pós-fase 16)
- ✅ Recuperação de senha (forgot/reset views no LoginPage)
- ✅ Permissões por papel (hook usePermissions, sidebar filtrada, rotas protegidas, botões escondidos)
- ✅ Aba "Orçamentos" em Configurações (GET/PUT /api/companies/:id/settings)
- ✅ Duplicar orçamento (frontend: abre modal pré-preenchido como novo)
- ✅ Reenvio de convite pendente (botão RotateCcw para membros com status Invited)
- ✅ Validação CPF/CNPJ no frontend (dígitos verificadores antes de salvar)
- ✅ Erro de exclusão de cliente com OS ativa fecha dialog e exibe mensagem do backend

### Testes implementados ✅
- **57 testes unitários/integração** (Vitest + Testing Library + MSW)
  - `utils.test.ts` — formatCurrency, status helpers, validateCPF, validateCNPJ
  - `authStore.test.ts` — login, logout, setAccessToken
  - `companyStore.test.ts` — setCompany, clearCompany
  - `LoginPage.test.tsx` — login, registro, recuperação de senha
  - `OrdensPage.test.tsx` — listagem, busca, modal, permissões
  - `OrcamentosPage.test.tsx` — listagem, busca, filtro, ações
- **20 testes E2E** (Playwright + Chromium)
  - `auth.spec.ts` — fluxos de autenticação no browser real
  - `dashboard.spec.ts` — login, KPIs, navegação lateral
  - `service-orders.spec.ts` — listagem, criação, permissões por papel
- Dependências Lovable removidas (`lovable-tagger`, `lovable-agent-playwright-config`)
- `npm test` → 57 testes | `npm run test:e2e` → 20 testes E2E

### Bugs corrigidos na sessão atual
- ✅ CORS: portas 8080 e 8081 adicionadas em `appsettings.json`
- ✅ `$.type` enum error: `JsonStringEnumConverter` adicionado globalmente em `Program.cs`
- ✅ DateTime Kind=Unspecified: `Npgsql.EnableLegacyTimestampBehavior=true` em `Program.cs`
- ✅ `DbUpdateConcurrencyException` no update/status de OS: `GetByIdAsync` usa `AsNoTracking`, updates via `ExecuteUpdateAsync`/`ExecuteDeleteAsync`
- ✅ Logout: botão adicionado no TopBar com dropdown (Meu perfil + Sair)
- ✅ Quick create client: ao buscar cliente inexistente, exibe opção de cadastrar inline (OrdensPage + OrcamentosPage)
- ✅ Botão Editar oculto para OS com status Completed/Cancelled
- ✅ Dashboard OS count: usa queries SQL diretas (`CountOpenAsync`, `CountCompletedInRangeAsync`, `GetRecentAsync`) em vez de carregar 1000 registros na memória
- ✅ Dashboard financeiro: KPIs agora mostram "Recebido no mês" e "Pago no mês" (entradas/saídas efetivamente pagas), com "pendente" como subtítulo; "OS Concluídas no mês" substituiu "OS Concluídas hoje"; `staleTime: 0` para dados sempre frescos

### Implementado na sessão 2026-04-28
- ✅ `BusinessType` enum (ServiceOnly/ProductOnly/Both) em `Company`
- ✅ Pergunta de segmentação no step 1 do onboarding com cards visuais
- ✅ Tela de waitlist intermediária para ProductOnly/Both com input de e-mail
- ✅ Tabela `Waitlist` no banco com repositório + use case + `POST /api/waitlist`
- ✅ Sidebar adaptativa: ServiceOnly vê OS e Orçamentos; ProductOnly/Both vê Estoque e PDV desabilitados com badge "Em breve"
- ✅ `MobileBottomNav` e `MobileSidebarDrawer` atualizados com mesma lógica
- ✅ Migration `AddBusinessTypeAndWaitlist` gerada
- ✅ `test-results/` e `node_modules/` adicionados ao `.gitignore`

### Pendente para deploy
- Rodar `dotnet ef database update` para aplicar a migration no banco local/produção
- Configurar variáveis de ambiente no Railway (JWT secret, connection string Supabase)
- Configurar `VITE_API_URL` na Vercel apontando para Railway

### Possíveis melhorias futuras
- Exclusão de conta (atualmente mostra "Funcionalidade em breve")
- Notificações em tempo real (SignalR)
- Tema escuro
- Módulos de Estoque e PDV (lista de espera capturada via waitlist)

## Notas importantes
- Banco: `Host=localhost;Port=5432;Database=operix;Username=postgres;Password=postgres`
- Docker: `docker start operix-postgres` para subir o banco
- Monorepo: frontend em `frontend/`, backend em `backend/`
- EmailService é stub (loga no console)
- AuthResponse do backend: `{ accessToken, refreshToken, userId, userName, userEmail }` (sem objeto `user` aninhado)
- `GET /api/companies` retorna `{ data: Array<{ company: CompanyResponse, role: string }> }`
- Refresh token é passado no **body** do POST `/api/auth/refresh` como `{ refreshToken }`, não como cookie (verificar se backend usa cookie ou body)
