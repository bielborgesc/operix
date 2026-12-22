# Operix

Gestão para pequenos negócios de serviço brasileiros, como assistências técnicas, autônomos e pequenas equipes: clientes, orçamentos, ordens de serviço, financeiro e, para quem também vende, estoque e PDV.

> **Projeto de estudo.** O Operix foi um produto em produção e virou código aberto para quem quer ver um sistema real de ponta a ponta: ASP.NET com Clean Architecture, React, testes de integração com PostgreSQL e um time de agentes de IA trabalhando junto.
>
> Todas as imagens abaixo usam **dados inventados**.

![Painel: OS abertas e concluídas, recebido e pago no mês, últimas ordens e fluxo do mês](docs/screenshots/dashboard.webp)

## O que faz

|                                                                                                                         |                                                                                                                       |
| ----------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------- |
| **Ordens de serviço**: do chamado à entrega, com responsável, serviços, peças e histórico de cada mudança de status.    | **Orçamentos**: itens, desconto em valor ou porcentagem, PDF para o cliente e, ao aprovar, a OS nasce sozinha.        |
| ![Ordens de serviço](docs/screenshots/ordens.webp)                                                                      | ![Orçamento](docs/screenshots/orcamento.webp)                                                                         |
| **Financeiro**: a receber e a pagar, parcelas que fecham o total ao centavo, pagamento parcial e vencidos do mês.       | **PDV**: caixa com abertura, sangria e fechamento, pagamentos combinados e recibo em PDF.                             |
| ![Financeiro](docs/screenshots/financeiro.webp)                                                                         | ![PDV](docs/screenshots/pdv.webp)                                                                                     |
| **Estoque**: produtos com variantes (cor, tamanho), categorias, ajuste com motivo e o histórico de cada movimentação.   | **Clientes**: pessoa física ou jurídica, CEP que preenche o endereço e o histórico de OS, orçamentos e lançamentos.    |
| ![Estoque](docs/screenshots/estoque.webp)                                                                               | ![Clientes](docs/screenshots/clientes.webp)                                                                           |

E também: várias empresas por conta, equipe com papéis (proprietário, sócio, gerente e técnico, cada um vendo só o que pode), convite por link e empresas só de serviços, só de produtos ou das duas coisas.

### No celular

As listas viram cartões, as ações ficam sempre à mão e o PDV mantém o total do carrinho fixo embaixo.

![OS, PDV e financeiro no celular](docs/screenshots/celular.webp)

## Partes

| Pasta                                   | O que é                                                          | Tecnologia                                                 |
| --------------------------------------- | ---------------------------------------------------------------- | ---------------------------------------------------------- |
| [`backend/`](backend/README.md)         | API: regras de negócio, dados e autenticação                     | ASP.NET (.NET 10), EF Core 9, PostgreSQL, QuestPDF         |
| [`frontend/`](frontend/README.md)       | O app                                                            | React 18, TypeScript, Vite, Tailwind, shadcn/ui            |
| [`tools/demo-seed/`](tools/demo-seed/)  | Preenche uma instância vazia com os dados de demonstração        | Node                                                       |
| `docs/`                                 | Requisitos, arquitetura, a matriz de papéis e o histórico do time de agentes |                                                |

O backend segue a Clean Architecture: `Domain` (regras, sem dependências) ← `Application` (casos de uso) ← `Infrastructure` (EF Core, PDF, JWT) e `API` (HTTP). As regras de dinheiro, estoque e caixa ficam nas entidades, e o que não pode acontecer duas vezes (venda, baixa de estoque, conclusão de OS, pagamento) é garantido no próprio banco, com transação e atualização condicional.

## Rodar com Docker

Requer Docker. Sobe banco, API e app, tudo construído na sua máquina:

```bash
cp .env.example .env    # preencha POSTGRES_PASSWORD e JWT_SECRET: openssl rand -base64 48
docker compose up --build
```

Abra http://localhost:8080 e crie uma conta. O `.env.example` explica cada variável, inclusive o que muda para rodar atrás de um proxy HTTPS.

## Rodar para desenvolver

Requer .NET 10 SDK, Node 22 e um PostgreSQL. Um terminal para cada parte:

**1. API**: passo a passo em [`backend/README.md`](backend/README.md) (a conexão vai por user-secrets; nenhum segredo fica no repositório).

```bash
cd backend
dotnet run --project Operix.API    # http://localhost:5239
```

**2. App**

```bash
cd frontend
npm ci
npm run dev -- --port 5173
```

Abra **http://localhost:5173**, não `127.0.0.1`: a sessão usa um cookie `SameSite=Strict` da API em `localhost`.

## Primeiro acesso

1. Crie uma conta em `/cadastro` e siga o início: empresa, tipo de negócio e equipe.
2. O envio de e-mail não está implementado (é um stub). Em Development, os links de redefinição de senha e de convite aparecem no log da API. Para convidar alguém, o próprio app mostra o link do convite para copiar.

Para ver o app cheio, como nas imagens, popule uma instância vazia com os dados de demonstração (passo a passo em [`tools/demo-seed/README.md`](tools/demo-seed/README.md)):

```bash
DEMO_PASSWORD='<8 ou mais caracteres, com um número>' API_URL=http://localhost:5239 node tools/demo-seed/seed.mjs
```

## Testar

**Backend**, em `backend/`:

```bash
dotnet test
```

Os testes de integração sobem a API de verdade contra um PostgreSQL e só rodam com `OPERIX_TEST_CONNECTION` apontando para um banco terminado em `_test`, que é apagado e recriado a cada execução. Sem a variável, eles aparecem como ignorados. Detalhes em [`backend/README.md`](backend/README.md).

**Frontend**, em `frontend/`:

```bash
npx tsc --noEmit -p tsconfig.app.json
npm run lint
npm test               # vitest, com a API simulada
npm run test:e2e       # Playwright, com a API simulada
```

O CI ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) roda tudo isso em cada push e pull request, menos o e2e, sem nenhum segredo.

## Como foi feito: um time de agentes

O Operix foi construído com o [Claude Code](https://claude.com/claude-code) fazendo papéis diferentes, cada um com o seu arquivo de instruções em [`docs/agents/`](docs/agents/): PO, Designer, Arquiteto e QA. O [`CLAUDE.md`](CLAUDE.md) traz as regras comuns, e o [`docs/context/handoff.md`](docs/context/handoff.md) é a memória entre uma sessão e outra.

Antes de abrir o código, um segundo time revisou tudo: frontend, backend, QA e um revisor de segurança que ataca a aplicação no localhost. O que acharam, o que foi corrigido e em que ordem está em [`docs/review/`](docs/review/2026-12-16-revisao.md) e em [`docs/pdv-estoque-plan.md`](docs/pdv-estoque-plan.md). Entre outras coisas: o isolamento entre empresas, que não existia, a rotação de refresh token em família, a idempotência da venda e os testes de concorrência de estoque e caixa.

## Limites conhecidos

- E-mail é um stub: nenhum e-mail sai.
- Os limites de tentativas de login ficam em memória, então valem por instância da API.
- O técnico só abre OS para clientes que já estão em OS dele; a primeira OS de um cliente novo é aberta pelo gerente ou pelo dono.
- A API aplica as migrations ao subir. É prático para estudo; em produção com várias instâncias, rode as migrations à parte.

## Contribuir

- Commits em português, no imperativo: "Adiciona endpoint de login".
- Código e comentários em inglês.
- As regras de código e o fluxo estão no [`CLAUDE.md`](CLAUDE.md).
- O repositório é público: nunca inclua senha, chave, e-mail real ou endereço de servidor.

## Licença

MIT. Veja [`LICENSE`](LICENSE).
