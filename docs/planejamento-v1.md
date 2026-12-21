# Planejamento v1 — Operix

> Data: Abril 2026  
> Status: Em andamento

---

## Estado atual

**Frontend** — shell criado com dados mockados:
- `LoginPage`, `DashboardPage`, `OrdensPage`, `ClientesPage`, `ClienteDetailPage`, `FinanceiroPage`, `ConfiguracoesPage`

**Backend** — pasta `backend/` existe mas vazia (nenhum projeto criado ainda)

**Faltando no frontend:**
- `RegisterPage`, `ForgotPasswordPage`, `ResetPasswordPage`
- `OnboardingPage` (wizard 4 passos)
- `OrcamentosPage`
- Toda a camada de serviços/stores (Axios, Zustand, hooks reais)

---

## Dependências entre fases

```
Fase 1 (Backend)
  └── Fase 2 (Auth)
        └── Fase 3 (Empresas)
              ├── Fase 4 (Clientes)
              │     └── Fase 5 (OS)
              │           ├── Fase 6 (Orçamentos)
              │           └── Fase 7 (Financeiro)
              │                 └── Fase 8 (Dashboard)
              └── Fase 9 (Configurações)
                    └── Fase 10 (QA)
```

---

## Fase 1 — Fundação do backend

- [ ] Scaffold dos 4 projetos ASP.NET (API, Application, Domain, Infrastructure)
- [ ] Entidades de domínio + enums (User, Company, CompanyMember, Client, ServiceOrder, Quote, FinancialEntry, RefreshToken, CompanySettings)
- [ ] EF Core + AppDbContext + primeira migration
- [ ] Response envelope + middleware de tenant (`X-Company-Id`)
- [ ] Infraestrutura JWT (JwtService, refresh token)
- [ ] PostgreSQL via Docker localmente

---

## Fase 2 — Autenticação (fullstack)

**Backend:**
- [ ] `POST /api/auth/register`
- [ ] `POST /api/auth/login`
- [ ] `POST /api/auth/refresh`
- [ ] `POST /api/auth/logout`
- [ ] `POST /api/auth/forgot-password`
- [ ] `POST /api/auth/reset-password`
- [ ] Bloqueio após 5 tentativas erradas (15 min)

**Frontend:**
- [ ] `authStore.ts` (Zustand — token em memória, refresh token em cookie httpOnly)
- [ ] `axios.ts` com interceptor de refresh automático
- [ ] Conectar `LoginPage` à API real
- [ ] Criar `RegisterPage`
- [ ] Criar `ForgotPasswordPage` + `ResetPasswordPage`
- [ ] Criar `OnboardingPage` (wizard 4 passos: empresa → serviços → equipe → conclusão)
- [ ] Rota protegida — redirecionar para login se não autenticado

---

## Fase 3 — Empresas e membros (fullstack)

**Backend:**
- [ ] `GET/POST /api/companies`
- [ ] `GET/PUT /api/companies/:id`
- [ ] `GET /api/companies/:id/members`
- [ ] `POST /api/companies/:id/members/invite` + envio de e-mail (SMTP)
- [ ] `PUT /api/companies/:id/members/:memberId/role`
- [ ] `DELETE /api/companies/:id/members/:memberId`
- [ ] Fluxo de aceitação de convite (token, expiração 72h)
- [ ] `PolicyAttribute` de autorização por papel

**Frontend:**
- [ ] `companyStore.ts` (Zustand — empresa ativa)
- [ ] Seletor de empresa na sidebar
- [ ] Aba Membros em `ConfiguracoesPage` conectada à API

---

## Fase 4 — Clientes (fullstack)

**Backend:**
- [ ] `GET/POST /api/clients` (com paginação + busca)
- [ ] `GET/PUT/DELETE /api/clients/:id`
- [ ] Integração ViaCEP (`ViaCepService`)
- [ ] Validação de CPF/CNPJ (dígitos verificadores)
- [ ] Bloqueio de exclusão se tiver OS ativa

**Frontend:**
- [ ] Conectar `ClientesPage` à API real (grid de cards)
- [ ] Modal criar/editar cliente com auto-preenchimento de CEP
- [ ] Conectar `ClienteDetailPage` (abas OS e histórico financeiro)
- [ ] Formatação de telefone no padrão brasileiro

---

## Fase 5 — Ordens de Serviço (fullstack)

**Backend:**
- [ ] `GET/POST /api/service-orders` (paginação + busca + filtro status)
- [ ] `GET/PUT/DELETE /api/service-orders/:id`
- [ ] `PATCH /api/service-orders/:id/status`
- [ ] Numeração automática sequencial por empresa (OS-0001)
- [ ] Registro de histórico de status (timeline)
- [ ] Geração automática de conta a receber ao concluir OS

**Frontend:**
- [ ] Conectar `OrdensPage` à API real (listagem com filtros)
- [ ] Modal de criação de OS
- [ ] Drawer lateral de detalhes com timeline de status
- [ ] Alterar status (respeitando permissões por papel)

---

## Fase 6 — Orçamentos (fullstack)

**Backend:**
- [ ] `GET/POST /api/quotes` (paginação + busca + filtro)
- [ ] `GET/PUT/DELETE /api/quotes/:id`
- [ ] `PATCH /api/quotes/:id/status`
- [ ] `GET /api/quotes/:id/pdf` (QuestPDF)
- [ ] Job agendado para expirar orçamentos vencidos
- [ ] Conversão automática/manual de orçamento aprovado em OS

**Frontend:**
- [ ] Criar `OrcamentosPage` (listagem com filtros)
- [ ] Modal criar/editar orçamento com itens dinâmicos
- [ ] Download de PDF
- [ ] Fluxo de aprovação/recusa

---

## Fase 7 — Financeiro (fullstack)

**Backend:**
- [ ] `GET/POST /api/financial` (paginação + filtro tipo/status/período)
- [ ] `GET/PUT/DELETE /api/financial/:id`
- [ ] `PATCH /api/financial/:id/pay`
- [ ] Job agendado para marcar lançamentos como vencidos
- [ ] Vínculo com OS e orçamento de origem

**Frontend:**
- [ ] Conectar `FinanceiroPage` à API real (duas abas)
- [ ] Modal criar/editar lançamento
- [ ] Cards de resumo (em aberto, recebido/pago, vencidos)
- [ ] Marcar como recebido/pago

---

## Fase 8 — Dashboard (fullstack)

**Backend:**
- [ ] `GET /api/dashboard` — endpoint único com KPIs + últimas 5 OS + dados do gráfico

**Frontend:**
- [ ] Conectar `DashboardPage` à API real
- [ ] KPI cards (OS abertas, OS concluídas hoje, A Receber, A Pagar)
- [ ] Gráfico de fluxo do mês (entradas vs saídas por dia)
- [ ] Saudação dinâmica com nome + hora do dia

---

## Fase 9 — Configurações e perfil (fullstack)

**Backend:**
- [ ] `GET/PUT /api/companies/:id/settings`
- [ ] `GET/PUT /api/users/me`
- [ ] `PUT /api/users/me/password`
- [ ] `DELETE /api/users/me` (bloqueio se único Proprietário)
- [ ] Upload de logo da empresa

**Frontend:**
- [ ] Conectar `ConfiguracoesPage` à API real (todas as abas)
- [ ] Upload de logo
- [ ] Formulário de alteração de senha

---

## Fase 10 — Qualidade e polish

- [ ] Loading states com skeleton screens em todas as listagens
- [ ] Empty states com mensagem amigável + CTA em todas as páginas
- [ ] Toasts de sucesso/erro em todas as ações
- [ ] Confirmação em todas as ações destrutivas
- [ ] Responsividade mobile revisada
- [ ] Testes unitários backend (NUnit + Moq) nos use cases críticos
- [ ] Testes E2E (Playwright) nos fluxos principais
- [ ] Variáveis de ambiente para deploy (ver `.env.example` e o `docker-compose.yml` de exemplo)
