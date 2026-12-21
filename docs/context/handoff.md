# Handoff — contexto entre sessões

## Última sessão
- Data: 2026-12-21
- Agente: Arquiteto (backend)
- Tarefa: Mesclagem da `feature/pdv-estoque` na `review` e adaptação do PDV e do Estoque às regras da revisão de segurança (ver `docs/review/2026-12-16-revisao.md`)

### Sessões anteriores à mesclagem (as duas branches)
- `feature/pdv-estoque`, última sessão:
  - Data: 2026-06-12
  - Agente: Claude Code (fullstack)
  - Tarefa: Correção do fluxo de atributos de variante + seed de dados realistas na conta de teste
- `review` (antes da revisão), última sessão: 2026-05-15, QA/Fullstack, bugs de desconto em orçamentos

### Sessão 2026-12-21 — PDV e Estoque na review ✅
- Mesclagem: conflitos resolvidos mantendo o desenho da review (UnitOfWork com `ExecuteInTransactionAsync`, `Money`, `[CompanyAccess]`, domínio rico). `frontend/bun.lock` continua removido; `frontend/` veio da branch sem mudanças.
- Migrations: as 3 migrations da branch (datadas de maio/junho, nunca aplicadas no banco local nem em produção) viraram uma só, `20261221115246_AddProductsSalesAndCashRegister`, depois de `AddUnaccentForSearch`. Testada num banco vazio (`operix_test`) e numa cópia do `operix` local; `has-pending-model-changes` sem mudanças.
- Domínio: regras saíram dos use cases para `Product`, `ProductVariant`, `StockMovement`, `Sale` e `CashRegisterSession` (+ `Quantity` em `Domain/Common`).
- Concorrência: baixa de estoque por UPDATE condicional com RETURNING + CHECK `StockQuantity >= 0`; venda, baixa, movimentos e lançamento numa transação; `requestId` com índice único para o duplo clique; número `VD-` por `Company.LastSaleNumber` (substitui o advisory lock); índice único parcial para um caixa aberto por empresa; vendas, cancelamentos, sangrias e fechamento travam a sessão aberta (`SELECT ... FOR UPDATE`).
- Acesso: `[CompanyAccess]` + `[ProductModule]` (403 para empresa só de serviços) em todos os controllers; matriz de papéis do PDV/Estoque em `docs/requisitos-v1.md` (notas ⁴ e ⁵).
- Mudanças de contrato para o frontend: seção "Ajustes da mesclagem com a review" em `docs/pdv-estoque-plan.md` (principal: `requestId` obrigatório em `POST /api/sales`).
- Testes: 508 passando com Postgres (domínio, use cases e 14 de integração em `PdvStockTests`).

#### Pendente
- Frontend: enviar `requestId` no checkout (o PDV da branch ainda não envia e recebe 400), esconder "Cancelar venda" e "Excluir" para Técnico, preço base maior que zero no formulário de produto.
- Frontend (decisão de tela): o campo de estoque na edição de variante grava a diferença como correção; o ideal é tirar o campo da edição e usar só "Ajustar estoque".
- Cancelar uma venda em dinheiro depois de uma sangria pode deixar o saldo esperado do caixa negativo; o MVP aceita (sem devolução).
- A branch tinha um seed de dados de demonstração fora do repositório; ele não foi trazido nem refeito.

### Sessão 2026-12-21 — Rodada final do PDV e Estoque (depois do QA e da revisão) ✅
- Decisões D1–D3 e achados R-M1/M8 e M1–M5 resolvidos; tabela na seção "Rodada final depois do QA e da revisão" de `docs/pdv-estoque-plan.md`; matriz de papéis atualizada (notas ⁶ e ⁷).
- Migration nova `20261221163433_NormalizeSkusAndSaleRequestHash` (coluna `Sales.RequestHash`, SKUs normalizados, limpeza das variantes implícitas intactas). Testada num banco vazio e numa cópia do `operix` com casos de borda.
- Testes: 536 passando com Postgres; 475 sem ele (61 de integração ignorados).

#### Pendente (frontend)
- Status `Cancelled` no financeiro: rótulo e esconder "Pagar", "Editar" e "Excluir".
- Esconder sangria, suprimento e relatório do caixa para o técnico; tratar `totalSales`/`saleCount` nulos.
- Esconder o campo de custo para o técnico.
- Tratar o 409 "requestId já usado com outros dados." (gerar novo `requestId` a cada venda nova).

### Sessão 2026-12-21 — Limpeza de infraestrutura para abrir o código ✅
- `deploy.yml` removido (o merge na `main` não faz mais deploy); `ci.yml` sem segredos roda build, format e testes do backend (com Postgres de serviço) e tsc, eslint, vitest e build do frontend. O e2e (Playwright) fica fora: precisa de navegador e da API.
- `docker-compose.yml` virou exemplo local: builda as imagens, sem domínio, imagens publicadas nem rede de produção; o frontend fica em `127.0.0.1:8080` e o nginx repassa `/api` à API.
- Containers: imagens base com versão fixa, API e nginx sem root, `.dockerignore`, healthchecks sem `curl`.
- Headers de segurança: CSP e afins no nginx (páginas do app) e middleware na API, com HSTS fora de Development.
- LICENSE MIT; `handoff.md` da raiz (rascunho inicial desatualizado) removido; `CLAUDE.md` e docs com a stack real.

#### Pendente
- Apagar os GitHub Secrets do deploy antigo; desligamento de produção (ver `docs/review/2026-12-16-revisao.md`).
- README da raiz ainda cita a stack antiga e a hospedagem antiga.
- Atrás de um proxy HTTPS externo, o nginx do frontend repassa `X-Forwarded-Proto: http`; quem termina o TLS deve mandar HSTS.

## Fases concluídas ✅

### Sessão 2026-06-12 — Bugs de variantes + seed da conta de teste ✅

#### Bug 1: atributos de variante nunca persistiam (contrato frontend ↔ backend)
- Frontend (`EstoquePage.tsx` VariantModal) envia `attributes: [{attributeName, value}]` (texto livre), mas `CreateVariantRequest`/`UpdateVariantRequest` esperavam `AttributeValueIds: List<Guid>` — e não existe endpoint para criar `ProductAttribute`. Resultado: atributos eram descartados silenciosamente (variantes sem rótulo no PDV).
- **Correção:** DTOs agora recebem `List<VariantAttributeInput>? Attributes` (`AttributeName` + `Value`); `IProductRepository.GetOrCreateAttributeValueAsync` resolve/cria `ProductAttribute` e `ProductAttributeValue` por empresa (case-insensitive); use cases de create/update de variante resolvem os pares
- +1 teste unitário (`Create_WithAttributes_ResolvesAndLinksAttributeValues`)

#### Bug 2: criar segunda variante via API sempre dava 500
- `ProductRepository.UpdateAsync` usava `db.Products.Update(product)`, que força o estado do grafo e marca a variante NOVA (Guid client-side já preenchido) como `Modified` em vez de `Added` → EF emitia UPDATE em vez de INSERT → FK violation no join de atributos. Nunca detectado porque os testes de frontend usam MSW.
- **Correção:** novo `IProductRepository.AddVariantAsync` (insert explícito via `db.ProductVariants.Add`); `UpdateAsync` só chama `Update()` se a entidade estiver Detached
- Backend: **341 testes passando**

#### Seed de demonstração (conta de teste local)
- Empresa renomeada: **TechFix Eletrônicos** (Av. Paulista 1578, São Paulo — BusinessType Both, CNPJ fictício)
- Simula ~3 meses de uso (15/03 → hoje), com datas retrocedidas via SQL direto no banco local (o script não está no repositório)
- 5 categorias, 12 produtos / 16 variantes (com atributos Modelo/Cor; 4 itens em alerta de estoque, 2 zerados, 1 produto inativo), 62 movimentações
- 8 clientes (1 PJ), 12 sessões de caixa (sangrias, suprimentos, fechamentos com diferença), 35 vendas (1 cancelada; pagamento misto, descontos, com/sem cliente)
- 14 OS em todos os status (7+ concluídas com lançamentos, 1 cancelada, WaitingParts/InProgress/Open), 7 orçamentos (aprovado à vista, aprovado parcelado 3x → OS auto-criada → 3 parcelas, enviado, rejeitado, expirado, rascunho)
- 60 lançamentos financeiros (49 pagos, 9 abertos, 2 vencidos); settings: `QuoteAutoCreateOrder=true`
- Caixa de HOJE está aberto (R$ 150 inicial, 2 vendas) para testar o PDV direto

## Fases anteriores ✅

### Sessão 2026-06-11 — Módulo PDV 100% (produção-ready) ✅

#### Frontend — botão "Baixar recibo" (Fase 3 frontend)
- `PdvPage.tsx` → `SalesHistory`: botão "Recibo" (ícone FileDown) ao lado de "Cancelar" para vendas Completed; download via `GET /api/sales/:id/pdf` com blob (mesmo padrão do OrcamentosPage), nome `recibo-VD-XXXX.pdf`; estado de loading por venda (`pdfLoadingId`)

#### Backend — hardening de concorrência para produção
- **`SaleRepository.GetNextNumberAsync`** (2 bugs corrigidos):
  - ordenação era lexicográfica (`VD-10000` < `VD-9999` → número duplicado após 9999 vendas); agora ordena por `Length` + valor
  - corrida: duas vendas simultâneas liam o mesmo "último número"; agora usa `pg_advisory_xact_lock(hashtextextended(companyId))` — lock liberado no commit da transação da venda (RN-PDV-010)
- **Índice único `(CompanyId, Number)`** em Sales como rede de segurança — migration `20260611100328_AddSaleNumberUniqueIndex` (já aplicada no banco local)
- **`IProductVariantRepository.TryDecrementStockAsync`** (novo): UPDATE condicional (`WHERE StockQuantity >= qty`) via `ExecuteUpdateAsync` — elimina lost update de estoque entre vendas concorrentes (cenário Gherkin "Corrida de estoque"); `CreateSaleUseCase` chama antes de decrementar o valor em memória e lança BusinessException se outra venda consumiu o estoque
- **`CancelSaleUseCase`**: agora recebe `IUnitOfWork` e envolve delete da FinancialEntry + update da venda em transação (antes eram 2 SaveChanges separados)
- **`SaleReceiptDocument`**: static ctor define `QuestPDF.Settings.License` — antes o recibo dava 500 se nenhum PDF de orçamento tivesse sido gerado no processo (licença só era setada no ctor do QuotePdfService)

#### Testes
- **Backend: 340 passando (0 falhas)** — novos:
  - `GetCashRegisterReportUseCaseTests` (8): exclui canceladas, totais por método, sangria/suprimento, saldo esperado, diferença com/sem fechamento, not found
  - `GetSalePdfUseCaseTests` (7): dados empresa/atendente, endereço em uma linha, sem endereço, atendente desconhecido, geração real do PDF (header %PDF), venda sem cliente
  - `CreateSaleUseCaseTests`: +1 teste de corrida (TryDecrementStock false → rollback); teste de decremento agora verifica a chamada atômica
  - `CancelSaleUseCaseTests`: atualizado para o novo ctor com IUnitOfWork
- **Frontend: 121 passando (0 falhas)** — novos:
  - `PdvPage.test.tsx` (16): guard caixa fechado, abertura de caixa, catálogo (sem estoque/inativo/variante inativa ocultos), carrinho (add 1 clique, seletor de variantes, desconto > subtotal zera), checkout (pagamento pré-preenchido, soma ≠ total bloqueia, payload correto + limpa carrinho), histórico (Recibo/Cancelar só em Completed, diálogo de cancelamento)
  - `EstoquePage.test.tsx` (13): estrutura, estado vazio, badges (Estoque baixo RN-EST-007, Inativo), tabela de variantes, modais produto/edição, ajuste de estoque com preview e payload (RN-EST-003)
  - `LoginPage.test.tsx`: **corrigidos os 11 testes quebrados** (faltava `AppProvider` no helper de render — gap conhecido desde 2026-05-09)

#### Verificação E2E (API real, conta de teste local)
- Produto criado → ativado → estoque +10 → caixa aberto (R$ 100) → venda VD-0001 R$ 50 dinheiro → estoque 9, FinancialEntry "Venda VD-0001 — Consumidor Final" Paid/Sale, PDF 200 `%PDF`, relatório de caixa com saldo esperado R$ 150 ✓

#### Pendente para o deploy desta branch
- Rodar `dotnet ef database update` em produção (2 migrations da branch + `AddSaleNumberUniqueIndex`)
- `pg_advisory_xact_lock` é específico de PostgreSQL (ok em prod/dev; atenção se algum dia trocar de banco)

### Sessão 2026-05-15 — Bugs de desconto no orçamento ✅

#### Bug 1: Desconto com casa decimal não era aplicado corretamente (Frontend)
- **Problema:** `fromQuote()` usava `String(q.discount)` gerando "10.5" (ponto inglês). `calcTotals()` e `handleSubmit()` usavam `parseFloat()` que para em vírgula — então "10,5%" era interpretado como 10%.
- **Correção em `frontend/src/pages/OrcamentosPage.tsx`:**
  - Importado `parsePtBR` de `@/lib/utils`
  - Adicionada função local `toPtBRString(n)` que converte "10.5" → "10,5" para exibição em formulários
  - `fromQuote()` usa `toPtBRString()` para discount, quantity e unitPrice dos itens
  - `calcTotals()` usa `parsePtBR()` para qty, price e discount (era `parseFloat()`)
  - Display inline do subtotal por item usa `parsePtBR()` (era `parseFloat()`)
  - Checagem de visibilidade do desconto usa `parsePtBR()` (evita ocultar descontos como "0,5%")
  - `handleSubmit()` usa `parsePtBR()` para discount, quantity e unitPrice

#### Bug 2: Desconto não era refletido na OS e no Financeiro (Backend)
- **Problema:** `ChangeQuoteStatusUseCase.cs` criava a OS com `TotalValue = quote.Items.Sum(i => i.Subtotal)` — ignorava o desconto. O lançamento financeiro usava `order.TotalValue`, então o Financeiro também ficava com valor sem desconto.
- **Correção em `backend/Operix.Application/UseCases/Quotes/ChangeQuoteStatusUseCase.cs`:**
  - `CreateServiceOrderFromQuote()` agora calcula o total com desconto aplicado (mesma fórmula de `GetQuotesUseCase.ToResponse`)
  - Fórmula: `subtotal - (Percentage: subtotal * disc/100 | Fixed: disc)`, com `Math.Max(0, total)`
  - `TotalValue` da OS agora reflete o valor com desconto

#### Testes adicionados
- **Backend — `ChangeQuoteStatusUseCaseTests.cs`** (+4 testes):
  - `ChangeStatus_ApprovedWithAutoCreate_WithFixedDiscount_ServiceOrderUsesDiscountedTotal` — OS.TotalValue = subtotal - desconto fixo (300 - 50 = 250)
  - `ChangeStatus_ApprovedWithAutoCreate_WithPercentageDiscount_ServiceOrderUsesDiscountedTotal` — OS.TotalValue = subtotal × (1 - desc%) (200 × 0.90 = 180)
  - `ChangeStatus_ApprovedWithAutoCreate_WithDecimalPercentageDiscount_ServiceOrderUsesDiscountedTotal` — 10.5% em 200 = 179
  - `ChangeStatus_ApprovedWithAutoCreate_WithNoDiscount_ServiceOrderUsesSubtotal` — sem desconto → TotalValue = subtotal
- **Frontend — `utils.test.ts`** (+4 testes, grupo "parsePtBR — desconto em orçamentos"):
  - `parsePtBR("10,5")` → 10.5 (percentual com decimal)
  - `parsePtBR("0,5")` → 0.5 (desconto abaixo de 1%)
  - `parsePtBR("1.500,00")` → 1500 (desconto fixo com milhar)
  - `parsePtBR("12,75")` → 12.75 (duas casas decimais)

#### Resultados finais
- Backend: **291 testes passando** (eram 287; +4 novos)
- Frontend: **85 testes passando** (eram 81; +4 novos)
- Falhos pré-existentes: 11 testes em `LoginPage.test.tsx` (erro `useApp must be inside AppProvider` — falta wrapper `AppProvider` no helper de render desse arquivo)

### Sessão 2026-05-13 (Arquiteto) — Fase 3 Backend PDF recibo de venda ✅

#### DTO criado (`Operix.Application/DTOs/Sales/`)
- `SalePdfData.cs` — record com `SaleResponse Sale`, `string CompanyName`, `string? CompanyPhone`, `string? CompanyAddress`, `string SoldByUserName`

#### Use Case criado (`Operix.Application/UseCases/Sales/`)
- `GetSalePdfUseCase.cs` — busca venda via `ISaleRepository.GetByIdAsync`, empresa via `ICompanyRepository.GetByIdAsync`, nome do atendente via `IUserRepository.GetByIdAsync`; constrói endereço de uma linha para o cabeçalho; retorna `SalePdfData`

#### Documento PDF criado (`Operix.Infrastructure/Documents/`)
- `SaleReceiptDocument.cs` — classe estática com método `Generate(SalePdfData)` usando QuestPDF (mesmo padrão de `QuotePdfService.cs`):
  - Página A5 (estilo recibo compacto)
  - Cabeçalho: nome da empresa (grande), endereço e telefone (pequeno), linha divisória
  - Dados da venda: Nº VD-XXXX | data e hora | Atendente
  - Cliente: nome ou "Consumidor Final"
  - Tabela de itens: Descrição (nome + variante), Qtd, Vlr Unit., Subtotal
  - Totais: Subtotal bruto, Desconto (só se > 0), Total (destaque negrito)
  - Formas de pagamento: método traduzido (Cash → Dinheiro, etc.) + valor
  - Rodapé: "Obrigado pela preferência!" + "Emitido por Operix"

#### Controller atualizado (`Operix.API/Controllers/SalesController.cs`)
- Adicionado `GetSalePdfUseCase getSalePdf` no construtor
- Adicionado `GET /api/sales/{id}/pdf` → retorna `File(bytes, "application/pdf", "recibo-VD-XXXX.pdf")`

#### Program.cs atualizado
- `builder.Services.AddScoped<GetSalePdfUseCase>()`

#### Build
- `dotnet build` → 0 erros, 0 warnings

#### Observações técnicas
- `SaleReceiptDocument` é classe estática (não implementa interface) pois é um helper de apresentação simples, sem necessidade de injeção de dependência
- O controller importa `Operix.Infrastructure.Documents` diretamente (padrão aceito, pois `Operix.API` já referencia `Operix.Infrastructure`)
- Nenhuma migration necessária (sem alteração de entidades ou banco)

---

### Sessão 2026-05-13 (Designer) — Fase 2 Frontend PDV core ✅

#### Tipos adicionados (`frontend/src/types/index.ts`)
- `CashRegisterSession` — id, companyId, openedByUserId, status: "Open"|"Closed", openingAmount, closingAmount?, openedAt, closedAt?
- `CashRegisterReport` — totalSales, totalByCash, totalByCard, totalByPix, totalWithdrawals, totalDeposits, expectedCashBalance, declaredClosingAmount?, difference?
- `SaleStatus` — type alias "Open"|"Completed"|"Cancelled"
- `PaymentMethod` — type alias "Cash"|"CreditCard"|"DebitCard"|"Pix"
- `SaleItem` — id, saleId, productVariantId, productName, variantDescription?, quantity, unitPrice, subtotal
- `SalePayment` — id, saleId, method, amount
- `Sale` — id, number, clientId?, clientName?, cashRegisterSessionId, soldByUserId, grossAmount, discountAmount, totalAmount, status, closedAt?, createdAt, items, payments
- `CartItem` — variantId, productName, variantDescription?, quantity, unitPrice, subtotal

#### Página criada (`frontend/src/pages/PdvPage.tsx`)
- **Guard de caixa fechado:** tela de bloqueio com modal `OpenCashModal` — campo "Valor inicial em caixa" + botão "Abrir caixa" (POST /api/cash-register/open); impossível fechar sem abrir
- **Layout dois painéis + barra inferior:**
  - Topbar com info da sessão (horário + valor inicial) e botões Sangria, Suprimento, Fechar caixa
  - **Coluna esquerda (catálogo):** busca debounced (400ms), tabs por categoria (GET /api/product-categories), grid 2–4 colunas de `PdvProductCard`; card mostra nome, preço, badge "Sem estoque" se todas as variantes sem estoque; clique em produto com 1 variante adiciona direto; múltiplas variantes abre `VariantPickerModal`; paginação do catálogo
  - **Coluna direita (carrinho):** `CartItemRow` com controle de quantidade (input + +/-), remover, preço unitário e subtotal; campo desconto (R$) com validação de blur (não pode > subtotal); totais: subtotal, desconto, total; alerta vermelho se item sem estoque no carrinho; botão "Finalizar venda" desabilitado se carrinho vazio ou item sem estoque
  - **Painel inferior:** tabela de vendas da sessão (`SalesHistory`) com auto-refresh a cada 30s; colunas: Número, Cliente, Total, Pagamentos (métodos resumidos), Status, Ação; botão "Cancelar" apenas para Completed
- **`VariantPickerModal`:** grid de botões por variante com estoque, preço, campo quantidade (+ /−), variantes sem estoque desabilitadas (RN-EST-002)
- **`CheckoutModal`:** busca opcional de cliente (GET /api/clients?search=..., dropdown inline); lista dinâmica de pagamentos com Select método + input valor + botão remover; resumo "Total pago" verde/laranja com alerta faltam/sobram; botão "Confirmar venda" desabilitado se soma ≠ total (RN-PDV-003); POST /api/sales → limpa carrinho → toast com número da venda
- **`CashMovementModal`:** reutilizado para Sangria (Withdrawal) e Suprimento (Deposit); POST /api/cash-register/:id/movement; erro de backend (saldo insuficiente RN-PDV-012) exibido via toast
- **`CloseCashModal`:** busca relatório ao abrir (GET /api/cash-register/:id/report); exibe: total vendas, por método, sangrias, suprimentos, saldo esperado; campo "Valor contado" + diferença colorida (verde/azul/vermelho); POST /api/cash-register/close → session = null → volta para guard
- **`CancelSaleDialog`:** AlertDialog com aviso de sem devolução; PATCH /api/sales/:id/cancel
- Loading skeletons no catálogo e no relatório de fechamento
- Estado vazio no catálogo e no carrinho com ícone + mensagem

#### Arquivos alterados
- `frontend/src/components/AppSidebar.tsx` — removido `comingSoon: true` do item "PDV"
- `frontend/src/App.tsx` — adicionada rota `/pdv` com `<PdvPage />`
- `frontend/src/types/index.ts` — adicionados 8 novos tipos (PDV)

#### Build
- `npm run build` → 0 erros TypeScript; warning de chunk size pré-existente

---

### Sessão 2026-05-13 (Arquiteto) — Fase 2 Backend PDV core ✅

#### Enums criados (`Operix.Domain/Enums/`)
- `SaleStatus.cs` — Open = 0, Completed = 1, Cancelled = 2
- `PaymentMethod.cs` — Cash = 0, CreditCard = 1, DebitCard = 2, Pix = 3
- `CashRegisterStatus.cs` — Open = 0, Closed = 1
- `CashRegisterMovementType.cs` — Opening = 0, Closing = 1, Withdrawal = 2, Deposit = 3
- `FinancialEntryOrigin.cs` — adicionado `Sale = 3`

#### Entidades criadas (`Operix.Domain/Entities/`)
- `CashRegisterSession.cs` — Id, CompanyId, OpenedByUserId, ClosedByUserId?, OpeningAmount, ClosingAmount?, Status, OpenedAt, ClosedAt?
- `CashRegisterMovement.cs` — Id, SessionId, CreatedByUserId, Type, Amount, Notes?, CreatedAt
- `Sale.cs` — Id, CompanyId, Number, ClientId?, CashRegisterSessionId, SoldByUserId, GrossAmount, DiscountAmount, TotalAmount, Status, ClosedAt?, CreatedAt
- `SaleItem.cs` — Id, SaleId, ProductVariantId, ProductName (snapshot), VariantDescription? (snapshot), Quantity, UnitPrice (snapshot), Subtotal
- `SalePayment.cs` — Id, SaleId, Method, Amount
- `FinancialEntry.cs` — adicionado `SaleId (Guid?)`

#### Interfaces de repositório (`Operix.Application/Interfaces/`)
- `ICashRegisterRepository.cs` — GetOpenSessionAsync, GetByIdAsync, AddSessionAsync, UpdateSessionAsync, AddMovementAsync
- `ISaleRepository.cs` — GetPagedAsync, GetByIdAsync, AddAsync, UpdateAsync, GetNextNumberAsync
- `IProductVariantRepository.cs` — GetTrackedAsync (retorna entidade rastreada pelo EF para uso em transação)
- `IUnitOfWork.cs` — SaveChangesAsync, BeginTransactionAsync, CommitTransactionAsync, RollbackTransactionAsync, Add<T>
- `IFinancialEntryRepository.cs` — adicionado `GetBySaleIdAsync`

#### DTOs (`Operix.Application/DTOs/Sales/`)
- `OpenCashRegisterRequest`, `CloseCashRegisterRequest`, `CashRegisterMovementRequest`
- `CashRegisterMovementResponse`, `CashRegisterSessionResponse`, `CashRegisterReportResponse`
- `CreateSaleRequest`, `SaleItemRequest`, `SalePaymentRequest`
- `SaleItemResponse`, `SalePaymentResponse`, `SaleResponse`

#### Use Cases (`Operix.Application/UseCases/Sales/`)
- `OpenCashRegisterUseCase` — verifica sessão aberta (RN-PDV-002), cria sessão + movimento de abertura
- `CloseCashRegisterUseCase` — fecha sessão, cria movimento de fechamento; método `MapToResponse` interno reutilizável
- `RegisterCashMovementUseCase` — aceita Withdrawal/Deposit; valida saldo para saque (RN-PDV-012)
- `GetCurrentSessionUseCase` — retorna sessão aberta ou null
- `GetCashRegisterReportUseCase` — agrega totais por método de pagamento, calcula saldo esperado
- `CreateSaleUseCase` — cria venda completa com atomicidade via IUnitOfWork (transaction explícita): valida estoque (RN-EST-002), calcula valores, valida desconto (RN-PDV-009), valida soma de pagamentos (RN-PDV-003), gera número sequencial (RN-PDV-010), cria snapshots de nome/variante/preço (RN-PDV-006), decrementa estoque, cria StockMovement(Out), cria FinancialEntry(Receivable+Paid+Origin=Sale) (RN-PDV-005 / RN-PDV-011)
- `CancelSaleUseCase` — cancela venda Completed em caixa ainda aberto (RN-PDV-008), remove FinancialEntry vinculada (RN-PDV-007); NÃO reverte estoque
- `GetSalesUseCase` — lista paginada com filtros por status e sessionId
- `GetSaleByIdUseCase` — retorna venda completa com itens e pagamentos

#### Repositórios (`Operix.Infrastructure/Persistence/Repositories/`)
- `CashRegisterRepository.cs` — implementa ICashRegisterRepository com includes necessários
- `SaleRepository.cs` — implementa ISaleRepository; GetNextNumberAsync extrai sequência de "VD-XXXX" + 1; AddAsync não chama SaveChanges (controlado pelo UoW)
- `ProductVariantRepository.cs` — implementa IProductVariantRepository; retorna entidade rastreada para uso em transação
- `FinancialEntryRepository.cs` — adicionado GetBySaleIdAsync
- `ProductRepository.cs` — HasSaleItemsAsync e VariantHasSaleItemsAsync agora consultam db.SaleItems (stubs removidos)

#### AppDbContext alterado
- 5 novos DbSets: CashRegisterSessions, CashRegisterMovements, Sales, SaleItems, SalePayments
- SaleItem.Quantity configurado como numeric(18,4)
- FK FinancialEntry.SaleId configurada com OnDelete=SetNull
- FK de CashRegisterSession e Sale para User com OnDelete=Restrict (evita múltiplos caminhos de cascade)

#### Infrastructure
- `UnitOfWork.cs` — implementa IUnitOfWork com IDbContextTransaction; método Add<T> para staging sem SaveChanges

#### Controllers
- `CashRegisterController.cs` — GET /api/cash-register/current, POST open, POST close, POST :id/movement, GET :id/report
- `SalesController.cs` — GET /api/sales, POST /api/sales, GET /api/sales/:id, PATCH /api/sales/:id/cancel

#### Program.cs alterado
- Registros de 4 repositórios (IUnitOfWork, ICashRegisterRepository, ISaleRepository, IProductVariantRepository) e 9 use cases

#### Migration gerada
- `20260513104604_AddSalesAndCashRegister.cs` — tabelas: CashRegisterSessions, CashRegisterMovements, Sales, SaleItems, SalePayments; coluna SaleId em FinancialEntries

#### Build
- `dotnet build` → 0 erros, 0 warnings

#### Observações técnicas
- `CreateSaleUseCase` usa IUnitOfWork para garantir atomicidade: todas as entidades (Sale, SaleItems, SalePayments, StockMovements, FinancialEntry) são staged com `uow.Add()` e persistidas em único `SaveChangesAsync` dentro de uma transação explícita
- `SaleRepository.AddAsync` intencionalmente NÃO chama SaveChangesAsync — o controle fica com o UoW da use case
- Estoque não é revertido ao cancelar venda (conforme RN-PDV-007 do plano)

### Sessão 2026-05-13 (Designer) — Fase 1 Frontend Estoque ✅

#### Tipos adicionados (`frontend/src/types/index.ts`)
- `ProductCategory` — id, name
- `ProductAttribute` — id, name, values
- `ProductAttributeValue` — id, attributeId, value
- `VariantAttributeDto` — attributeName, value
- `VariantResponse` — id, sku?, priceOverride?, stockQuantity, minStockAlert, isActive, attributeValues
- `ProductResponse` — id, name, description?, basePrice, costPrice?, categoryId?, categoryName?, isActive, variants, createdAt
- `StockMovementResponse` — id, type, quantity, reason?, sourceSaleId?, createdByUserName, createdAt
- `StockAdjustRequest` — quantity, type, reason

#### Página criada (`frontend/src/pages/EstoquePage.tsx`)
- Lista paginada de produtos (busca por nome/SKU + filtro por categoria)
- `ProductCard` colapsável: exibe nome, badge de categoria, badges "Estoque baixo" (vermelho) e "Inativo" (cinza), preço base, contagem de variantes e estoque total
- Tabela de variantes expandida: Variante, SKU, Preço, Estoque, Ações (ajustar, histórico, editar, excluir)
- `ProductModal`: CRUD de produto com campos Nome, Categoria, Preço base, Custo, Descrição, Ativo; ao editar exibe lista de variantes inline com ações
- `VariantModal`: CRUD de variante com SKU, Preço override, Estoque inicial/mínimo, Ativo e atributos texto livre (N pares Atributo+Valor)
- `StockAdjustModal`: Radio Entrada/Saída, campo quantidade, motivo (min 5 chars), preview "Estoque atual → Novo estoque" em tempo real
- `MovementsDrawer`: Sheet lateral com tabela de movimentações (data, badge tipo, quantidade, motivo, usuário)
- Loading skeleton, estado vazio com CTA, confirmação de exclusão com contagem de variantes
- Erros de backend exibidos via toast (exclusão bloqueada por SaleItem, SKU duplicado, etc.)
- Produto inativo exibido com `opacity-60`

#### Arquivos alterados
- `frontend/src/components/AppSidebar.tsx` — removido `comingSoon: true` do item "Estoque"
- `frontend/src/App.tsx` — adicionada rota `/estoque` com `<EstoquePage />`
- `frontend/src/types/index.ts` — adicionados tipos de produto/estoque

#### Build
- `npm run build` → 0 erros TypeScript; warning de chunk size pré-existente

---

### Sessão 2026-05-13 (Arquiteto) — Fase 1 Backend Estoque ✅

#### Entidades criadas (`Operix.Domain/Entities/`)
- `ProductCategory.cs` — Id, CompanyId, Name
- `ProductAttribute.cs` — Id, CompanyId, Name, Values
- `ProductAttributeValue.cs` — Id, AttributeId, Value
- `ProductVariantAttributeValue.cs` — join table (ProductVariantId + ProductAttributeValueId)
- `ProductVariant.cs` — Id, ProductId, SKU?, PriceOverride?, StockQuantity (decimal), MinStockAlert (decimal), IsActive
- `Product.cs` — Id, CompanyId, CategoryId?, Name, Description?, BasePrice, CostPrice?, IsActive, CreatedAt
- `StockMovement.cs` — Id, CompanyId, ProductVariantId, Type (enum), Quantity (decimal), Reason?, SourceSaleId?, CreatedByUserId, CreatedAt

#### Enum criado (`Operix.Domain/Enums/`)
- `StockMovementType.cs` — In = 0, Out = 1

#### Interfaces de repositório (`Operix.Application/Interfaces/`)
- `IProductRepository.cs` — GetPagedAsync, GetByIdAsync, AddAsync, UpdateAsync, DeleteAsync, ExistsBySKUAsync, HasSaleItemsAsync, VariantHasSaleItemsAsync
- `IProductCategoryRepository.cs` — GetAllAsync, GetByIdAsync, AddAsync, UpdateAsync, DeleteAsync, CountProductsAsync
- `IStockMovementRepository.cs` — GetByVariantIdAsync, AddAsync

#### DTOs (`Operix.Application/DTOs/Products/`)
- `ProductCategoryRequest.cs`, `ProductCategoryResponse.cs`
- `CreateProductRequest.cs`, `UpdateProductRequest.cs`, `ProductResponse.cs`
- `CreateVariantRequest.cs`, `UpdateVariantRequest.cs`, `VariantResponse.cs`, `VariantAttributeDto.cs`
- `StockAdjustRequest.cs`, `StockMovementResponse.cs`

#### Use Cases (`Operix.Application/UseCases/Products/`)
- `GetProductCategoriesUseCase`, `CreateProductCategoryUseCase`, `UpdateProductCategoryUseCase`, `DeleteProductCategoryUseCase` (bloqueia se houver produtos — RN-EST-009)
- `GetProductsUseCase` (paginação, busca, filtro categoria), `GetProductByIdUseCase`
- `CreateProductUseCase` (cria variante implícita automaticamente — RN-PDV P2)
- `UpdateProductUseCase`, `DeleteProductUseCase` (bloqueia se houver SaleItem — RN-EST-004)
- `CreateVariantUseCase` (valida SKU único — RN-EST-005), `UpdateVariantUseCase`, `DeleteVariantUseCase`
- `AdjustStockUseCase` (valida Reason ≥5 chars, não permite estoque negativo — RN-EST-002)
- `GetStockMovementsUseCase`
- `ProductMappingHelper.cs` — helper interno de mapeamento (produto → response)

#### Repositórios (`Operix.Infrastructure/Persistence/Repositories/`)
- `ProductCategoryRepository.cs`
- `ProductRepository.cs` — includes completos (Category, Variants → AttributeValues → Attribute), ExistsBySKU, HasSaleItems (stub retorna false até PDV)
- `StockMovementRepository.cs`

#### Controllers (`Operix.API/Controllers/`)
- `ProductCategoriesController.cs` — GET /api/product-categories, POST, PUT/:id, DELETE/:id
- `ProductsController.cs`:
  - GET/POST /api/products, GET/PUT/DELETE /api/products/:id
  - POST /api/products/:id/variants, PUT/DELETE /api/products/:id/variants/:variantId
  - POST /api/products/:id/variants/:variantId/stock-adjust
  - GET /api/products/:id/stock-movements?variantId=...

#### AppDbContext alterado
- 7 novos DbSets adicionados
- Configuração de join table PK composta para `ProductVariantAttributeValue`
- `StockQuantity`, `MinStockAlert` e `StockMovement.Quantity` com `numeric(18,4)` (suporta peso/metragem)
- Demais decimais seguem padrão global `numeric(18,2)`

#### Program.cs alterado
- Registros de 3 repositórios e 11 use cases

#### Migration gerada
- `20260513094425_AddProductsAndStock.cs` — tabelas: ProductCategories, ProductAttributes, ProductAttributeValues, Products, ProductVariants, ProductVariantAttributeValues, StockMovements

#### Build
- `dotnet build` → 0 erros, 0 warnings

#### Observação
- `HasSaleItemsAsync` e `VariantHasSaleItemsAsync` retornam `false` (stub) pois a tabela `SaleItems` do módulo PDV ainda não existe. Quando o PDV for implementado, esses métodos devem ser atualizados.

---

### Sessão 2026-05-09 (Frontend) — Feature "Novidades" ✅

#### Arquivos criados
- `frontend/src/data/changelog.ts` — constante `CURRENT_VERSION = '1.1.0'` e array `changelog` com entradas v1.1.0 e v1.0.0
- `frontend/src/hooks/useChangelog.ts` — hook com estado `hasUnread`, `isOpen`, `openChangelog`, `closeChangelog`; usa `localStorage` com chave `operix_last_seen_version`; abre drawer automaticamente via `useEffect` se há versão não vista
- `frontend/src/components/layout/ChangelogDrawer.tsx` — Sheet lateral (shadcn/ui) com lista de versões em ordem decrescente; badge verde para versão atual, cinza para anteriores; destaques com `•`, melhorias com `🔧 Melhorias:`; botão "Entendido" no rodapé

#### Arquivos alterados
- `frontend/src/components/TopBar.tsx` — importa `useChangelog` e `ChangelogDrawer`; adiciona ícone `Sparkles` com badge vermelho (`w-2 h-2 bg-red-500`) quando `hasUnread`; renderiza `<ChangelogDrawer>` ao lado do `MobileSidebarDrawer`

#### Comportamento
- Primeira sessão após v1.1.0: drawer abre automaticamente e badge vermelho aparece no ícone
- Ao fechar o drawer (botão "Entendido" ou clique fora): salva versão no localStorage, badge desaparece
- Ícone `Sparkles` fica visível sempre na TopBar; clique manual reabre o drawer

#### Build
- `npm run build` passou sem erros de TypeScript; warning de chunk size é pré-existente

### Sessão 2026-05-09 (QA) — Cobertura de testes ✅

#### Testes adicionados

**Backend — `MarkAsPaidUseCaseTests.cs`** (+8 testes, total: 12):
- `MarkAsPaid_PaidAmountEqualToTotal_SetsStatusToPaid` — paidAmount == total → Paid
- `MarkAsPaid_PaidAmountGreaterThanTotal_SetsStatusToPaid` — paidAmount > total → Paid, sem entry residual
- `MarkAsPaid_PartialAmount_SetsStatusToPartiallyPaid` — paidAmount < total → PartiallyPaid + PaidAmount correto
- `MarkAsPaid_PartialAmount_CreatesResidualEntry` — saldo correto (300-100=200), status Open, descrição com "saldo"
- `MarkAsPaid_PartialAmount_ResidualEntryHasDueDatePlus30Days` — DueDate residual = original + 30 dias
- `MarkAsPaid_ZeroPaidAmount_ThrowsBusinessException` — zero → exceção
- `MarkAsPaid_NegativePaidAmount_ThrowsBusinessException` — negativo → exceção
- `MarkAsPaid_PartialAmount_ResidualEntryPreservesParentEntryId` — encadeia parentEntryId
- `MarkAsPaid_PartialAmountOnFirstEntry_ResidualUsesEntryIdAsParent` — primeira entrada sem parent usa own Id

**Backend — `ChangeServiceOrderStatusUseCaseTests.cs`** (+5 testes):
- `ChangeStatus_Completed_WithInstallmentQuote_CreatesNFinancialEntries` — 3x quote → 3 lançamentos
- `ChangeStatus_Completed_WithInstallmentQuote_EachEntryHasCorrectAmount` — cada parcela = total/N
- `ChangeStatus_Completed_WithInstallmentQuote_EntriesHaveSequentialDueDates` — DueDates em +30i dias
- `ChangeStatus_Completed_WithInstallmentQuote_EntriesHaveInstallmentNumbers` — InstallmentNumber e TotalInstallments corretos
- `ChangeStatus_Completed_WithCashQuote_CreatesOneFinancialEntry` — à vista → 1 lançamento sem installmentNumber

**Frontend — `utils.test.ts`** (+10 testes):
- `parsePtBR`: 6 casos (vírgula decimal, ponto de milhar, inteiro, string vazia, múltiplos pontos, string inválida)
- `formatPtBR`: 4 casos (decimal, inteiro, zero, milhar)
- `getStatusLabel('PartiallyPaid')` → 'Parcial' (adicionado ao teste existente)
- `getStatusColor('PartiallyPaid')` → classe `text-purple-700` (adicionado ao teste existente)

**Frontend — `FinanceiroPage.test.tsx`** (novo arquivo, 13 testes):
- Estrutura básica: título, abas, botão, filtro (4 testes)
- Badge PartiallyPaid: badge "Parcial" roxo, subtexto "Recebido: R$ X de R$ Y" (2 testes)
- Badge parcelas: exibe "1/3" quando installmentNumber=1/totalInstallments=3; ausente quando null (2 testes)
- Modal de pagamento: abre ao clicar, pré-preenche com valor pt-BR, aviso de saldo parcial, oculto para Paid (4 testes)

**Refatoração:**
- `parsePtBR` e `formatPtBR` extraídas de `FinanceiroPage.tsx` para `utils.ts` (exportadas)
- `FinanceiroPage.tsx` passou a importar de `@/lib/utils`

#### Resultados finais
- Backend: **287 testes passando** (eram 273; +14 novos)
- Frontend: **81 testes passando** (eram 57 antes desta sessão; +24 novos)
- Falhos pré-existentes: 11 testes em `LoginPage.test.tsx` (erro `useApp must be inside AppProvider` — falta wrapper `AppProvider` no helper de render desse arquivo)

#### Gap fora do escopo
- `LoginPage.test.tsx`: 11 testes quebrados por falta de `AppProvider` no wrapper de render — corrigir requer refatorar o helper `renderLoginPage` para envolver com `AppProvider`

### Sessão 2026-05-09 (Frontend) — Bug decimal + Feature pagamento ✅

#### Bug arredondamento decimal (Tarefa 1) — Frontend
- **Problema:** `fromEntry()` usava `String(e.amount)` que gerava "387.92" exibido sem formatação pt-BR; ao editar, o usuário via "387.92" em vez de "387,92". No submit, `parseFloat(form.amount)` com vírgula retornava NaN (ex: "1.387,92" → 1.387 interpretado como 1,387).
- **Correção em `FinanceiroPage.tsx`:**
  - Adicionada função `parsePtBR(value)`: remove pontos de milhar, substitui vírgula por ponto antes de `parseFloat`. Converte "387,92" → 387.92 e "1.387,92" → 1387.92.
  - Adicionada função `formatPtBR(value)`: usa `toLocaleString('pt-BR')` para exibir 387.92 como "387,92" nos inputs.
  - `fromEntry()` agora usa `formatPtBR(e.amount)` em vez de `String(e.amount)`.
  - `handleSubmit()` agora usa `parsePtBR(form.amount)` em vez de `parseFloat(form.amount)`.
  - Modal de pagamento parcial usa as mesmas funções.

#### Feature condição de pagamento nos Orçamentos (Tarefa 2)
- **`frontend/src/types/index.ts`:** adicionado `PaymentType = 'Cash' | 'Installment'`; interface `Quote` recebe `paymentType` e `installmentCount`.
- **`frontend/src/pages/OrcamentosPage.tsx`:**
  - `QuoteForm` recebe `paymentType: PaymentType` e `installmentCount: number | null`.
  - Helpers `encodePaymentOption()` / `decodePaymentOption()` convertem entre opções do Select e os campos tipados.
  - `emptyForm()` inicializa com `paymentType: 'Cash', installmentCount: null`.
  - `fromQuote()` popula os novos campos ao editar/duplicar.
  - Novo campo Select "Condição de pagamento" no formulário (ao lado de "Válido até") com opções: À vista, 2x–6x, 10x, 12x.
  - Banner informativo azul exibido quando parcelado: "Parcelas geradas automaticamente ao concluir OS (Nx de R$ X,XX)".
  - `handleSubmit()` inclui `paymentType` e `installmentCount` no body da requisição.

#### Feature recebimento/pagamento parcial — Financeiro (Tarefa 3)
- **`frontend/src/types/index.ts`:** `FinancialEntryStatus` agora inclui `'PartiallyPaid'`; `FinancialEntry` recebe `paidAmount`, `parentEntryId`, `installmentNumber`, `totalInstallments`.
- **`frontend/src/lib/utils.ts`:** `STATUS_LABELS` e `STATUS_COLORS` recebem entrada `PartiallyPaid` (badge roxo `bg-purple-100 text-purple-700`, label "Parcial").
- **`frontend/src/pages/FinanceiroPage.tsx`:**
  - Botão "Marcar como pago" agora abre modal `Dialog` em vez de chamar API diretamente.
  - Modal pré-preenche input com valor total do lançamento em pt-BR; aceita edição.
  - Aviso laranja dinâmico "Um novo lançamento de R$ X,XX será criado com o saldo restante." aparece quando valor digitado < total.
  - Ao confirmar: se valor >= total envia `paidAmount: null` (backend marca Paid); se parcial envia `{ paidAmount: valor }` (backend marca PartiallyPaid e gera entry residual).
  - Listagem exibe badge cinza "X/Y" ao lado da descrição quando `installmentNumber`/`totalInstallments` estão preenchidos.
  - Lançamentos `PartiallyPaid` mostram subtexto "Recebido: R$ X,XX de R$ Y,YY".
  - Filtro de status inclui opção "Parcial" (`PartiallyPaid`).
  - Totais de "Em aberto" incluem lançamentos `PartiallyPaid`.

#### Build
- `npm run build` passou sem erros de TypeScript (apenas warning de chunk size, pré-existente).

### Sessão 2026-05-09 — Parcelamento e pagamento parcial ✅

#### Bug arredondamento (Tarefa 1)
- `FinancialEntry.Amount` já era `decimal` e a coluna já era `numeric(18,2)` no banco
- `AppDbContext` tem `SetPrecision(18); SetScale(2)` global — confirma o schema
- O bug era comportamento do frontend (vírgula como separador de milhar em vez de decimal)
- Nenhuma correção necessária no backend: o schema já estava correto

#### Feature pagamento parcelado (Tarefa 2)

**Arquivos alterados:**

**Domain:**
- `Operix.Domain/Enums/PaymentType.cs` — CRIADO: `Cash = 0, Installment = 1`
- `Operix.Domain/Enums/FinancialEntryStatus.cs` — adicionado `PartiallyPaid = 3`
- `Operix.Domain/Entities/Quote.cs` — adicionados `PaymentType`, `InstallmentCount?`
- `Operix.Domain/Entities/FinancialEntry.cs` — adicionados `PaidAmount?`, `ParentEntryId?`, `InstallmentNumber?`, `TotalInstallments?`

**Application — DTOs:**
- `DTOs/Quotes/CreateQuoteRequest.cs` — adicionados `PaymentType`, `InstallmentCount?`
- `DTOs/Quotes/UpdateQuoteRequest.cs` — adicionados `PaymentType`, `InstallmentCount?`
- `DTOs/Quotes/QuoteResponse.cs` — adicionados `PaymentType`, `InstallmentCount?`
- `DTOs/Financial/FinancialEntryResponse.cs` — adicionados `PaidAmount?`, `ParentEntryId?`, `InstallmentNumber?`, `TotalInstallments?`
- `DTOs/Financial/MarkAsPaidRequest.cs` — CRIADO: `{ PaidAmount? }`

**Application — Use Cases:**
- `UseCases/Quotes/CreateQuoteUseCase.cs` — salva `PaymentType` e `InstallmentCount` no quote
- `UseCases/Quotes/UpdateQuoteUseCase.cs` — atualiza `PaymentType` e `InstallmentCount`
- `UseCases/Quotes/GetQuotesUseCase.cs` — `ToResponse` inclui os novos campos
- `UseCases/Financial/GetFinancialEntriesUseCase.cs` — `ToResponse` inclui os novos campos
- `UseCases/Financial/MarkAsPaidUseCase.cs` — suporta `MarkAsPaidRequest?`:
  - pagamento total: status=Paid, PaidAt=now
  - pagamento parcial: status=PartiallyPaid, PaidAmount=pago, cria novo FinancialEntry com saldo e DueDate+30 dias
- `UseCases/ServiceOrders/ChangeServiceOrderStatusUseCase.cs` — ao completar OS com QuoteId:
  - se quote tem `PaymentType=Installment` e `InstallmentCount >= 2`: cria N parcelas com `Amount=total/N`, `DueDate=+30i dias`, `InstallmentNumber=i`, `TotalInstallments=N`
  - senão: cria 1 lançamento (comportamento anterior)

**Infrastructure:**
- `Persistence/Repositories/FinancialEntryRepository.cs` — `UpdateOverdueAsync` agora também marca `PartiallyPaid` como `Overdue` quando vencido

**API:**
- `Controllers/FinancialController.cs` — `PATCH /api/financial/:id/pay` aceita `[FromBody] MarkAsPaidRequest?`

**Tests (corrigidos para compilar com as novas assinaturas):**
- `Operix.Tests/Unit/Application/MarkAsPaidUseCaseTests.cs` — assinatura `ExecuteAsync(id, null, ct)`
- `Operix.Tests/Unit/Application/ChangeServiceOrderStatusUseCaseTests.cs` — adicionado mock de `IQuoteRepository`; 2 testes corrigidos para verificar `UpdateStatusAsync` (behavior real do use case)
- `Operix.Tests/Unit/API/ExceptionMiddlewareTests.cs` — adicionado mock de `IWebHostEnvironment` (bug pré-existente no construtor do middleware)

**Migration:**
- `Operix.Infrastructure/Migrations/20260509132331_AddInstallmentsAndPartialPayments.cs` — CRIADA:
  - `Quotes.PaymentType` (int, default 0)
  - `Quotes.InstallmentCount` (int nullable)
  - `FinancialEntries.PaidAmount` (numeric(18,2) nullable)
  - `FinancialEntries.ParentEntryId` (uuid nullable)
  - `FinancialEntries.InstallmentNumber` (int nullable)
  - `FinancialEntries.TotalInstallments` (int nullable)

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
- Configurar as variáveis de ambiente do deploy (ver `.env.example`)

### ~~Fase 1 QA / Fase 2 QA / Fase 3 Frontend~~ ✅ Concluídas em 2026-06-11
Ver seção "Sessão 2026-06-11 — Módulo PDV 100%" no topo. `EstoquePage.test.tsx`, `PdvPage.test.tsx` e o botão "Baixar recibo" estão implementados e passando.

### Possíveis melhorias futuras
- Exclusão de conta (atualmente mostra "Funcionalidade em breve")
- Notificações em tempo real (SignalR)
- Tema escuro

## Notas importantes
- Banco: PostgreSQL local; a connection string fica fora do git (user-secrets ou `ConnectionStrings__DefaultConnection`)
- Stack completa em containers: `docker compose up --build` (ver `docker-compose.yml` e `.env.example`)
- Monorepo: frontend em `frontend/`, backend em `backend/`
- EmailService é stub (loga no console)
- AuthResponse do backend: `{ accessToken, refreshToken, userId, userName, userEmail }` (sem objeto `user` aninhado)
- `GET /api/companies` retorna `{ data: Array<{ company: CompanyResponse, role: string }> }`
- Desatualizado desde a revisão de 2026-12-16: o refresh token vai em cookie HttpOnly, não no body de `/api/auth/refresh`
