# Arquitetura — Operix

> Versão: 1.0  
> Data: Abril 2026

---

## 1. Visão geral

Operix é um monorepo com frontend React e backend ASP.NET (.NET 10), seguindo os princípios de Clean Architecture. O backend é organizado em camadas com separação clara de responsabilidades. O frontend consome a API REST do backend.

```
Frontend (React + Vite)     →    API REST (ASP.NET, .NET 10)    →    PostgreSQL
  nginx (container)                  container                       container
```

O `docker-compose.yml` da raiz é um exemplo que builda e sobe os três localmente.

---

## 2. Estrutura do backend

O backend segue Clean Architecture com 4 projetos:

```
backend/
├── Operix.API/                  # Camada de apresentação
│   ├── Controllers/
│   ├── Middlewares/
│   ├── Filters/
│   └── Program.cs
│
├── Operix.Application/          # Casos de uso
│   ├── UseCases/
│   │   ├── Auth/
│   │   ├── Companies/
│   │   ├── ServiceOrders/
│   │   ├── Quotes/
│   │   ├── Financial/
│   │   ├── Clients/
│   │   └── Members/
│   ├── DTOs/
│   ├── Interfaces/
│   └── Validators/
│
├── Operix.Domain/               # Núcleo do negócio
│   ├── Entities/
│   ├── Enums/
│   ├── ValueObjects/
│   └── Exceptions/
│
├── Operix.Infrastructure/       # Implementações externas
│   ├── Persistence/
│   │   ├── AppDbContext.cs
│   │   ├── Repositories/
│   │   └── Migrations/
│   ├── Services/
│   │   ├── JwtService.cs
│   │   ├── EmailService.cs
│   │   └── ViaCepService.cs
│   └── Configurations/
│
└── Operix.Tests/
    ├── Unit/
    └── Integration/
```

---

## 3. Entidades do domínio

### User
```
Id (Guid)
Name (string)
Email (string, unique)
PasswordHash (string)
Phone (string?)
CreatedAt (DateTime)
UpdatedAt (DateTime)
Memberships → ICollection<CompanyMember>
RefreshTokens → ICollection<RefreshToken>
```

### Company
```
Id (Guid)
Name (string)
TradeName (string?)
Document (string?) — CNPJ
Segment (string)
Phone (string)
Email (string?)
LogoUrl (string?)
Address → Address (value object)
CreatedAt (DateTime)
Members → ICollection<CompanyMember>
ServiceOrders → ICollection<ServiceOrder>
Clients → ICollection<Client>
Quotes → ICollection<Quote>
FinancialEntries → ICollection<FinancialEntry>
Settings → CompanySettings
```

### CompanyMember (join table com papel)
```
Id (Guid)
UserId (Guid, FK)
CompanyId (Guid, FK)
Role (enum: Owner | Partner | Manager | Technician)
Status (enum: Active | Invited | Removed)
InviteToken (string?)
InviteExpiresAt (DateTime?)
JoinedAt (DateTime?)
CreatedAt (DateTime)
```

### Client
```
Id (Guid)
CompanyId (Guid, FK)
Name (string)
Type (enum: Individual | Company)
Document (string?) — CPF ou CNPJ
Phone (string)
Email (string?)
Address → Address (value object)
Notes (string?)
CreatedAt (DateTime)
ServiceOrders → ICollection<ServiceOrder>
FinancialEntries → ICollection<FinancialEntry>
```

### ServiceOrder
```
Id (Guid)
CompanyId (Guid, FK)
Number (string) — ex: "OS-0042", único por empresa
ClientId (Guid, FK)
AssignedToId (Guid?, FK) — UserId
Description (string)
InternalNotes (string?)
ExpectedDate (DateTime?)
ClosedAt (DateTime?)
TotalValue (decimal)
Status (enum: Open | InProgress | WaitingParts | Completed | Cancelled)
Services → ICollection<ServiceOrderService>
Parts → ICollection<ServiceOrderPart>
StatusHistory → ICollection<ServiceOrderStatusHistory>
QuoteId (Guid?) — se originou de orçamento
CreatedAt (DateTime)
UpdatedAt (DateTime)
```

### Quote
```
Id (Guid)
CompanyId (Guid, FK)
Number (string) — ex: "ORC-0010", único por empresa
ClientId (Guid, FK)
ResponsibleId (Guid, FK)
Description (string)
ClientNotes (string?)
InternalNotes (string?)
Discount (decimal)
DiscountType (enum: Percentage | Fixed)
ValidUntil (DateTime)
Status (enum: Draft | Sent | Approved | Rejected | Expired)
PaymentType (enum: Cash | Installment) — condição de pagamento; default Cash
InstallmentCount (int?) — número de parcelas (2–12); preenchido quando PaymentType = Installment
Items → ICollection<QuoteItem>
ServiceOrderId (Guid?) — OS gerada após aprovação
CreatedAt (DateTime)
UpdatedAt (DateTime)
```

### QuoteItem
```
Id (Guid)
QuoteId (Guid, FK)
Type (enum: Part | Service)
Description (string)
Quantity (decimal)
UnitPrice (decimal)
Subtotal (decimal) — calculado
```

### FinancialEntry
```
Id (Guid)
CompanyId (Guid, FK)
Type (enum: Receivable | Payable)
Description (string)
ClientId (Guid?) — para recebíveis
SupplierName (string?) — para pagamentos
Amount (decimal)
PaidAmount (decimal?) — valor efetivamente recebido/pago (pode ser parcial)
DueDate (DateTime)
PaidAt (DateTime?)
Category (string)
Notes (string?)
Status (enum: Open | Paid | Overdue | PartiallyPaid)
Origin (enum: Manual | ServiceOrder | Quote)
ServiceOrderId (Guid?)
QuoteId (Guid?)
ParentEntryId (Guid?) — FK para lançamento pai (parcelamento)
InstallmentNumber (int?) — número da parcela (ex: 1)
TotalInstallments (int?) — total de parcelas (ex: 3)
CreatedAt (DateTime)
```

### RefreshToken
```
Id (Guid)
UserId (Guid, FK)
Token (string)
ExpiresAt (DateTime)
RevokedAt (DateTime?)
CreatedAt (DateTime)
```

### CompanySettings
```
Id (Guid)
CompanyId (Guid, FK, unique)
QuoteDefaultValidityDays (int, default: 7)
QuoteAutoCreateOrder (bool, default: false)
QuoteDefaultClientNotes (string?)
```

---

## 4. Padrões e convenções do backend

### Response envelope
Todos os endpoints retornam:
```json
{
  "success": true,
  "message": "OS criada com sucesso",
  "data": { ... }
}
```

Em caso de erro:
```json
{
  "success": false,
  "message": "Cliente não encontrado",
  "errors": ["ClientId inválido"]
}
```

### Paginação
Endpoints de listagem aceitam:
```
GET /api/service-orders?page=1&pageSize=20&search=joão&status=Open
```

Retornam:
```json
{
  "success": true,
  "data": {
    "items": [...],
    "totalCount": 100,
    "page": 1,
    "pageSize": 20,
    "totalPages": 5
  }
}
```

### Multi-tenancy
Toda requisição autenticada carrega o `CompanyId` ativo via header `X-Company-Id`. O middleware de tenant injeta o contexto e todos os repositórios filtram automaticamente por `CompanyId`.

### Autorização por papel
Usa um `PolicyAttribute` customizado:
```csharp
[RequireRole(CompanyRole.Owner, CompanyRole.Partner)]
public async Task<IActionResult> DeleteServiceOrder(...)
```

### Nomenclatura
- Controllers: plural, ex: `ServiceOrdersController`
- Endpoints: kebab-case, ex: `/api/service-orders`
- Classes C#: PascalCase
- DTOs: sufixo `Request` (entrada) e `Response` (saída)
- UseCases: verbo + substantivo, ex: `CreateServiceOrderUseCase`

---

## 5. Autenticação e sessão

**Fluxo de login:**
1. POST `/api/auth/login` → retorna `accessToken` (60min) + `refreshToken` (7 dias)
2. Frontend armazena `accessToken` em memória e `refreshToken` em cookie httpOnly
3. Ao expirar, frontend chama POST `/api/auth/refresh` automaticamente
4. Logout revoga o refresh token no banco

**Fluxo de convite:**
1. Proprietário convida membro via e-mail
2. Sistema gera token único e envia e-mail com link
3. Link leva para página de aceitação — usuário faz login ou cria conta
4. Token é validado (expira em 72h), membro é adicionado à empresa

---

## 6. Rotas da API

```
POST   /api/auth/register
POST   /api/auth/login
POST   /api/auth/refresh
POST   /api/auth/logout
POST   /api/auth/forgot-password
POST   /api/auth/reset-password

GET    /api/companies
POST   /api/companies
GET    /api/companies/:id
PUT    /api/companies/:id
GET    /api/companies/:id/members
POST   /api/companies/:id/members/invite
PUT    /api/companies/:id/members/:memberId/role
DELETE /api/companies/:id/members/:memberId

GET    /api/clients
POST   /api/clients
GET    /api/clients/:id
PUT    /api/clients/:id
DELETE /api/clients/:id

GET    /api/service-orders
POST   /api/service-orders
GET    /api/service-orders/:id
PUT    /api/service-orders/:id
DELETE /api/service-orders/:id
PATCH  /api/service-orders/:id/status

GET    /api/quotes
POST   /api/quotes
GET    /api/quotes/:id
PUT    /api/quotes/:id
DELETE /api/quotes/:id
PATCH  /api/quotes/:id/status
GET    /api/quotes/:id/pdf

GET    /api/financial
POST   /api/financial
GET    /api/financial/:id
PUT    /api/financial/:id
DELETE /api/financial/:id
PATCH  /api/financial/:id/pay          — body: { paidAmount?: decimal }

GET    /api/dashboard

GET    /api/users/me
PUT    /api/users/me
PUT    /api/users/me/password
DELETE /api/users/me

GET    /api/companies/:id/settings
PUT    /api/companies/:id/settings
```

---

## 7. Estrutura do frontend

```
src/
├── components/
│   ├── ui/                  # shadcn/ui (não editar diretamente)
│   ├── layout/              # Sidebar, Topbar, Layout wrapper
│   ├── shared/              # Componentes reutilizáveis (Table, Modal, Badge...)
│   └── [módulo]/            # Componentes específicos de cada módulo
├── pages/
│   ├── auth/                # Login, Register, ForgotPassword
│   ├── onboarding/
│   ├── dashboard/
│   ├── service-orders/
│   ├── quotes/
│   ├── financial/
│   ├── clients/
│   └── settings/
├── hooks/
│   ├── useAuth.ts
│   ├── useCompany.ts
│   └── use[Módulo].ts
├── services/
│   └── api/                 # Funções de chamada à API (um arquivo por módulo)
├── stores/
│   ├── authStore.ts         # Zustand — usuário logado e token
│   └── companyStore.ts      # Zustand — empresa ativa
├── types/
│   └── index.ts             # Tipos TypeScript globais
└── lib/
    ├── axios.ts             # Instância do axios com interceptors
    ├── utils.ts             # Formatadores (moeda, data, CPF...)
    └── validators.ts        # Validações comuns
```

---

## 8. Decisões técnicas registradas

| Decisão | Escolha | Motivo |
|---|---|---|
| Autenticação | JWT próprio | Sem dependência externa, zero custo |
| State management front | Zustand | Mais simples que Redux para o escopo |
| HTTP client | Axios | Interceptors nativos para refresh token |
| Validação backend | FluentValidation | Expressivo, integra bem com ASP.NET |
| PDF geração | QuestPDF | Library .NET moderna, sem licença de produção no free tier do MVP |
| Testes backend | NUnit + Moq | Padrão da comunidade .NET |
| Testes E2E | Playwright | Já configurado pelo Lovable |
| Banco local | PostgreSQL via Docker | Paridade com produção |
