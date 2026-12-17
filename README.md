# Operix

> Gestão simples e inteligente para pequenos negócios de serviço.

Operix é um SaaS ERP voltado para assistências técnicas, freelancers e prestadores de serviço brasileiros. O objetivo é ser tão fácil de usar que o usuário nunca precise ligar para o suporte.

---

## Stack

| Camada | Tecnologia |
|---|---|
| Frontend | React 18 + TypeScript + Vite |
| Estilização | Tailwind CSS + shadcn/ui |
| Backend | ASP.NET 8 (C#) |
| Banco de dados | PostgreSQL |
| ORM | Entity Framework Core 8 |
| Autenticação | JWT com refresh token |
| Package manager (front) | Bun |
| Testes frontend | Vitest + Playwright |
| Testes backend | Nunit |
| Hospedagem frontend | Vercel |
| Hospedagem backend | Railway |
| Banco (produção) | Supabase (PostgreSQL) |

---

## Estrutura do monorepo

```
operix/
├── frontend 
|   └── src/                        # Frontend React (gerado pelo Lovable)
│        ├── components/
│        ├── pages/
│        ├── hooks/
│        ├── lib/
│        └── types/
├── backend/                    # Backend ASP.NET 8
│   ├── Operix.API/             # Projeto principal (controllers, middlewares)
│   ├── Operix.Application/     # Casos de uso, DTOs, interfaces
│   ├── Operix.Domain/          # Entidades, regras de negócio, value objects
│   ├── Operix.Infrastructure/  # EF Core, repositórios, serviços externos
│   └── Operix.Tests/           # Testes unitários e de integração (NUnit)
├── docs/                       # Documentação do projeto
│   ├── requisitos-v1.md
│   ├── arquitetura.md
│   └── agents/
│       ├── PO.md
│       ├── QA.md
│       ├── Designer.md
│       └── Arquiteto.md
├── CLAUDE.md                   # Configuração dos agentes Claude Code
├── package.json                # Frontend
└── README.md
```

---

## Como rodar localmente

### Frontend

```bash
bun install
bun run dev
```

### Backend

Veja [`backend/README.md`](backend/README.md) (configuração por user-secrets, variáveis obrigatórias e testes).

### Variáveis de ambiente necessárias

**Frontend** (`.env.local`):
```
VITE_API_URL=http://localhost:5000
```

**Backend**: nenhum segredo em `appsettings`; veja [`backend/README.md`](backend/README.md).

---

## Módulos do MVP (v1)

- [x] Autenticação (login, registro, refresh token)
- [x] Multi-empresa (um usuário, várias empresas)
- [x] Controle de membros com papéis (Proprietário, Sócio, Gerente, Técnico)
- [x] Dashboard com KPIs
- [x] Ordens de Serviço (CRUD completo + timeline de status)
- [x] Financeiro (contas a receber e a pagar)
- [x] Clientes (cadastro completo)
- [x] Orçamentos (com PDF exportável)
- [x] Configurações (empresa, membros, conta)

---

## Convenções

- Branches: `main` (produção), `develop` (desenvolvimento), `feature/nome-da-feature`
- Commits: português, imperativo — ex: `Adiciona tela de login`
- PRs sempre apontam para `develop`
- Todo endpoint da API segue o padrão RESTful
- Respostas da API sempre no formato `{ data, message, success }`

---

## Agentes Claude Code

Este projeto usa 4 agentes especializados configurados no `CLAUDE.md`:

- **PO** — levantamento de requisitos e regras de negócio
- **QA** — testes frontend e backend, edge cases
- **Designer** — UI/UX e desenvolvimento frontend
- **Arquiteto** — backend, clean architecture, design patterns
