# Handoff — contexto entre sessões

## Última sessão
- Data: —
- Agente: —
- Tarefa: Configuração inicial do projeto

## O que foi feito
- Documentação base criada (README, requisitos, arquitetura, agentes)
- Stack definida: React + ASP.NET 8 + PostgreSQL
- Estrutura do backend ainda não criada

## Pendente
- [ ] Criar estrutura de pastas do backend (`backend/`)
- [ ] Scaffold dos 4 projetos ASP.NET (API, Application, Domain, Infrastructure)
- [ ] Configurar EF Core e primeira migration
- [ ] Adaptar frontend Lovable para consumir API real

## Decisões registradas
- JWT próprio (sem Keycloak/Auth0)
- Zustand para state management no frontend
- QuestPDF para geração de PDF de orçamentos
- Monorepo (front + back no mesmo repositório)
- Deploy: Vercel (front) + Railway (API) + Supabase (PostgreSQL)
