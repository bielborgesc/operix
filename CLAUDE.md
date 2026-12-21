# CLAUDE.md — Operix

## Projeto
SaaS ERP para pequenos negócios de serviço brasileiros.
- Frontend: React 18 + TypeScript + Vite + Tailwind CSS + shadcn/ui (pasta `frontend/src`)
- Backend: ASP.NET em .NET 10, C#, Clean Architecture (pasta `backend/`)
- Banco: PostgreSQL + Entity Framework Core 9 (Npgsql)
- Auth: JWT de acesso + refresh token em cookie HttpOnly
- CI: `.github/workflows/ci.yml` (build, format e testes do backend; tsc, lint, testes e build do frontend)
- Containers: `docker-compose.yml` de exemplo, que builda tudo localmente

## Regras globais
- Comunicar em português brasileiro
- Commits em português, imperativo: "Adiciona endpoint de login"
- Código e comentários em inglês
- Nunca commitar secrets ou connection strings reais

## Documentação (leia só o necessário para a tarefa)
- `docs/requisitos-v1.md` — requisitos e regras de negócio
- `docs/arquitetura.md` — entidades, rotas, padrões de código
- `docs/context/handoff.md` — contexto da última sessão (leia sempre)

## Agentes disponíveis
Cada agente vive em `docs/agents/`. Carregue apenas o do papel atual:
- `docs/agents/PO.md` — requisitos e regras de negócio
- `docs/agents/QA.md` — testes e qualidade
- `docs/agents/Designer.md` — UI/UX e frontend
- `docs/agents/Arquiteto.md` — backend e arquitetura

## Início de cada sessão
1. Leia `docs/context/handoff.md`
2. Leia o arquivo do agente solicitado
3. Leia apenas a seção relevante de `docs/requisitos-v1.md` ou `docs/arquitetura.md`
4. Execute a tarefa
5. Ao final, atualize `docs/context/handoff.md` com o que foi feito e o que ficou pendente
