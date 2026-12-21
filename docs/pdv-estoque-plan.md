# Plano de Implementação — Módulo PDV + Estoque

> Status: **Aprovado com ressalvas** (ver seção Revisão PO ao final)
> Branch: `feature/pdv-estoque`
> Data: 2026-05-12
> Revisado pelo PO em: 2026-05-13

---

## Contexto

Operix já captura empresas do tipo `ProductOnly` e `Both` via waitlist. A sidebar já exibe os itens "Estoque" e "PDV" desabilitados com badge "Em breve" para esses tipos de empresa. Este plano descreve o que precisa ser construído para ativar esses módulos.

---

## Decisões de produto confirmadas

| # | Decisão |
|---|---|
| 1 | Cliente **opcional** na venda — padrão "Consumidor final" (`ClientId` nullable) |
| 2 | **Pagamento misto** — uma venda pode ter múltiplos registros `SalePayment` (ex: R$ 50 Pix + R$ 30 dinheiro); soma deve igualar o total |
| 3 | Cupom/recibo em **PDF** (QuestPDF, igual ao orçamento) |
| 4 | **Sem devolução** no MVP |
| 5 | **Controle de caixa** obrigatório — PDV só funciona com caixa aberto; suporta abertura, sangria, suprimento e fechamento com relatório |
| 6 | **Variantes de produto** — cada produto pai tem variantes filhas (ex: cor + tamanho), cada variante com SKU, preço override e estoque próprio |
| 7 | **Produto sem variante** é permitido — se um produto não tiver variantes configuradas, ele age como se tivesse uma única variante implícita (sem atributos), para simplificar o cadastro rápido |
| 8 | **Permissões PDV/Estoque**: qualquer papel com acesso ao PDV (incluindo Técnico) pode vender, cadastrar produto, ajustar estoque, fazer sangria/suprimento, fechar caixa e ver relatório de fechamento |
| 9 | **Desconto**: aplicado sobre o total da venda (não por item no MVP); campo em R$ apenas; máximo = total bruto |
| 10 | **FinancialEntry gerada pela venda**: marcada automaticamente como `Paid` (já recebida), pois o PDV pressupõe pagamento imediato no ato da venda |

---

## Novas entidades de domínio

### Product
```
Id (Guid)
CompanyId (Guid, FK)
CategoryId (Guid?, FK)
Name (string)
Description (string?)
BasePrice (decimal)
CostPrice (decimal?)
IsActive (bool, default: true)
CreatedAt (DateTime)
Variants → ICollection<ProductVariant>
```

### ProductCategory
```
Id (Guid)
CompanyId (Guid, FK)
Name (string)
```

### ProductAttribute
```
Id (Guid)
CompanyId (Guid, FK)
Name (string)           — ex: "Cor", "Tamanho"
Values → ICollection<ProductAttributeValue>
```

### ProductAttributeValue
```
Id (Guid)
AttributeId (Guid, FK)
Value (string)          — ex: "Azul", "P", "M", "G"
```

### ProductVariant
```
Id (Guid)
ProductId (Guid, FK)
SKU (string?)
PriceOverride (decimal?)     — se null, usa BasePrice do produto pai
StockQuantity (decimal, default: 0)
MinStockAlert (decimal, default: 0)
IsActive (bool, default: true)
AttributeValues → ICollection<ProductAttributeValue>  — join table
```

### Sale
```
Id (Guid)
CompanyId (Guid, FK)
Number (string)              — ex: "VD-0001", sequencial por empresa
ClientId (Guid?, FK)         — null = consumidor final
CashRegisterSessionId (Guid, FK)
GrossAmount (decimal)        — soma de todos os SaleItem.Subtotal (antes do desconto)
DiscountAmount (decimal, default: 0)
TotalAmount (decimal)        — GrossAmount - DiscountAmount (valor final cobrado)
Status (enum: Open | Completed | Cancelled)
SoldByUserId (Guid, FK)      — usuário que realizou a venda (para rastreabilidade)
ClosedAt (DateTime?)
CreatedAt (DateTime)
Items → ICollection<SaleItem>
Payments → ICollection<SalePayment>
```

> **Nota:** `Status = Open` representa uma venda em rascunho/carrinho ainda não confirmada. `Completed` é a venda finalizada e paga. O fluxo PDV cria direto como `Completed` ao confirmar o checkout; o status `Open` pode ser usado futuramente para "colocar venda em espera".

### SaleItem
```
Id (Guid)
SaleId (Guid, FK)
ProductVariantId (Guid, FK)
ProductName (string)         — snapshot no momento da venda
VariantDescription (string?) — snapshot das variantes (ex: "Azul / M")
Quantity (decimal)           — mínimo 0.001; suporta venda por peso/metragem (ex: 0,5 kg)
UnitPrice (decimal)          — snapshot no momento da venda (BasePrice ou PriceOverride da variante)
Subtotal (decimal)           — calculado: Quantity × UnitPrice
```

### SalePayment
```
Id (Guid)
SaleId (Guid, FK)
Method (enum: Cash | CreditCard | DebitCard | Pix)
Amount (decimal)
```

### StockMovement
```
Id (Guid)
CompanyId (Guid, FK)
ProductVariantId (Guid, FK)
Type (enum: In | Out)
Quantity (decimal)
Reason (string?)
SourceSaleId (Guid?)
CreatedByUserId (Guid, FK)
CreatedAt (DateTime)
```

### CashRegisterSession
```
Id (Guid)
CompanyId (Guid, FK)
OpenedByUserId (Guid, FK)
ClosedByUserId (Guid?, FK)
OpeningAmount (decimal)
ClosingAmount (decimal?)
Status (enum: Open | Closed)
OpenedAt (DateTime)
ClosedAt (DateTime?)
Movements → ICollection<CashRegisterMovement>
```

### CashRegisterMovement
```
Id (Guid)
SessionId (Guid, FK)
CreatedByUserId (Guid, FK)   — usuário que registrou o movimento
Type (enum: Opening | Closing | Withdrawal | Deposit)
Amount (decimal)             — sempre positivo; Opening/Deposit somam ao saldo; Withdrawal subtrai
Notes (string?)
CreatedAt (DateTime)
```

---

## Integrações com módulos existentes

- `FinancialEntry.Origin` ganha novo valor `Sale`
- `FinancialEntry` ganha campo `SaleId (Guid?)` — ao concluir venda, gera `FinancialEntry` do tipo `Receivable` com `Status = Paid` e `PaidAt = ClosedAt` automaticamente (venda PDV pressupõe pagamento à vista no ato)
- `Company` já tem `BusinessType` — módulos só ficam ativos para `ProductOnly` ou `Both`
- **Dashboard:** KPIs de "Recebido no mês" e "Entradas" já incluirão as vendas PDV automaticamente por serem `FinancialEntry` com `Origin = Sale`; nenhuma mudança no dashboard necessária no MVP
- **Sidebar:** remover badge "Em breve" e desabilitar no momento correto de cada fase (Estoque ao final da Fase 1, PDV ao final da Fase 2)

---

## Rotas da API

```
# Categorias de produto
GET    /api/product-categories
POST   /api/product-categories
PUT    /api/product-categories/:id
DELETE /api/product-categories/:id

# Produtos
GET    /api/products
POST   /api/products
GET    /api/products/:id
PUT    /api/products/:id
DELETE /api/products/:id

# Variantes
POST   /api/products/:id/variants
PUT    /api/products/:id/variants/:variantId
DELETE /api/products/:id/variants/:variantId
POST   /api/products/:id/variants/:variantId/stock-adjust
GET    /api/products/:id/stock-movements

# Vendas
GET    /api/sales
POST   /api/sales
GET    /api/sales/:id
PATCH  /api/sales/:id/cancel
GET    /api/sales/:id/pdf

# Caixa
GET    /api/cash-register/current          — retorna sessão aberta ou null
POST   /api/cash-register/open             — body: { openingAmount }
POST   /api/cash-register/close            — body: { closingAmount }
POST   /api/cash-register/:id/movement     — body: { type, amount, notes }
GET    /api/cash-register/:id/report       — totais por método de pagamento
```

---

## Telas de frontend

### `/estoque` — Gestão de Estoque
- Lista de produtos com busca por nome/SKU, filtro por categoria
- Badge vermelho para produtos com estoque abaixo do mínimo
- CRUD de produto (modal/drawer):
  - Campos gerais (nome, categoria, preço base, custo, descrição)
  - Gestão de variantes com atributos dinâmicos
- Ajuste manual de estoque por variante (modal)
- Drawer de histórico de movimentações por variante

### `/pdv` — Ponto de Venda
- **Bloqueio de acesso** se não há caixa aberto → modal de abertura com campo "valor inicial"
- Layout em duas colunas:
  - **Esquerda:** busca por nome/SKU + grid de produtos por categoria; ao clicar, seleciona variante se houver
  - **Direita:** carrinho com itens, quantidades editáveis, remover item, campo de desconto
- **Checkout:**
  - Botão "Finalizar venda" abre modal
  - Vinculação opcional a cliente cadastrado
  - Um ou mais métodos de pagamento com valor; alerta se soma ≠ total
  - Confirmar → cria `Sale`, baixa estoque, gera `FinancialEntry`, PDF disponível para download
- **Histórico do dia:** lista das vendas da sessão atual
- **Ações do caixa** (menu ou botão): sangria, suprimento, fechar caixa com relatório

---

## Fases de implementação

### Fase 1 — Estoque (fundação)
**Objetivo:** ter o catálogo de produtos pronto antes de construir o fluxo de venda.

**Backend:**
- Entidades: `Product`, `ProductCategory`, `ProductAttribute`, `ProductAttributeValue`, `ProductVariant`, `StockMovement`
- Use cases: CRUD de categoria, CRUD de produto, gerenciar variantes, ajuste manual de estoque, listar movimentações
- Migration

**Frontend:**
- Página `/estoque` completa
- Tipos TypeScript para os novos modelos
- Remover badge "Em breve" do item Estoque na sidebar

**Testes:**
- Unit: use cases de produto e estoque
- Frontend: listagem, CRUD, ajuste de estoque

---

### Fase 2 — PDV core
**Objetivo:** fluxo completo de venda com controle de caixa.

**Backend:**
- Entidades: `Sale`, `SaleItem`, `SalePayment`, `CashRegisterSession`, `CashRegisterMovement`
- `FinancialEntry` ganha `Origin = Sale` e `SaleId?`
- Use cases: abrir/fechar caixa, sangria/suprimento, criar venda, cancelar venda, relatório de caixa
- Ao concluir venda: baixar estoque + gerar `FinancialEntry` atomicamente
- Migration

**Frontend:**
- Página `/pdv` completa
- Remover badge "Em breve" do item PDV na sidebar

**Testes:**
- Unit: use cases de caixa e venda
- Frontend: fluxo de checkout, pagamento misto, bloqueio sem caixa aberto

---

### Fase 3 — Recibo PDF + Relatório de fechamento
**Objetivo:** fechar o ciclo de venda com documentação.

**Backend:**
- `GET /api/sales/:id/pdf` — recibo com dados da empresa, itens, pagamentos, total
- `GET /api/cash-register/:id/report` — totais por método, vendas, sangrias, suprimentos, saldo esperado vs. declarado

**Frontend:**
- Botão "Baixar recibo" no histórico de vendas
- Tela/modal de relatório ao fechar o caixa

**Testes:**
- Geração de PDF
- Cálculos do relatório de fechamento

---

## Regras de negócio

| Código | Regra |
|---|---|
| RN-PDV-001 | O PDV só aceita vendas enquanto houver uma `CashRegisterSession` com status `Open` para a empresa |
| RN-PDV-002 | Pode haver no máximo uma sessão de caixa aberta por empresa por vez |
| RN-PDV-003 | A soma dos `SalePayment.Amount` deve ser exatamente igual a `Sale.TotalAmount` (GrossAmount − DiscountAmount); qualquer diferença bloqueia a conclusão da venda |
| RN-PDV-004 | Ao concluir uma venda, `StockMovement (Out)` é criado para cada `SaleItem` e `ProductVariant.StockQuantity` é decrementado; a operação é atômica — se qualquer decremento falhar, a venda inteira é revertida |
| RN-PDV-005 | Ao concluir uma venda, um `FinancialEntry (Receivable, Status=Paid, PaidAt=now)` é criado automaticamente com `Origin = Sale` e `SaleId` preenchido |
| RN-PDV-006 | `SaleItem` armazena snapshot de `ProductName`, `VariantDescription` e `UnitPrice` no momento da venda — esses campos são imutáveis mesmo que o produto seja editado depois |
| RN-PDV-007 | Venda cancelada não reverte estoque no MVP (sem devolução); o campo `Status` vai para `Cancelled` e a `FinancialEntry` correspondente é excluída se ainda não tiver sido editada manualmente |
| RN-PDV-008 | Uma venda só pode ser cancelada enquanto `Status = Completed` e dentro da mesma sessão de caixa em que foi criada |
| RN-PDV-009 | `DiscountAmount` não pode ser maior que `GrossAmount` (desconto máximo = 100% do valor bruto) |
| RN-PDV-010 | O número da venda (`Sale.Number`) é sequencial por empresa no formato "VD-XXXX"; nunca reutilizado mesmo em caso de cancelamento |
| RN-PDV-011 | A `FinancialEntry` gerada pela venda herda a `Description` no formato "Venda VD-XXXX — {nome do cliente ou 'Consumidor Final'}" |
| RN-PDV-012 | Sangria (`Withdrawal`) só pode ser registrada quando há saldo suficiente no caixa; o saldo é calculado como: `OpeningAmount + Deposits + CashSales − Withdrawals` |
| RN-EST-001 | Um produto deve ter ao menos uma variante ativa para aparecer no PDV; produtos sem variantes ativas são ocultados da busca do PDV |
| RN-EST-002 | `ProductVariant.StockQuantity` não pode ficar negativo — a tentativa de adicionar ao carrinho é bloqueada se `StockQuantity = 0`; se o estoque cair a zero entre a adição ao carrinho e a confirmação da venda, a venda é bloqueada com mensagem de erro clara |
| RN-EST-003 | Ajuste manual de estoque registra `StockMovement` com `Reason` obrigatório (mínimo 5 caracteres); o campo `SourceSaleId` fica nulo para ajustes manuais |
| RN-EST-004 | Deletar produto (ou variante) só é permitido se não houver `SaleItem` vinculado; caso contrário, o sistema deve oferecer apenas a opção de inativar (`IsActive = false`) |
| RN-EST-005 | SKU deve ser único por empresa (quando preenchido); o sistema bloqueia cadastro/edição de variante com SKU duplicado |
| RN-EST-006 | Produto inativo (`IsActive = false`) não aparece no PDV; a variante inativa também some do PDV mesmo que o produto pai esteja ativo |
| RN-EST-007 | `MinStockAlert` deve ser maior ou igual a zero; quando `StockQuantity <= MinStockAlert` e `MinStockAlert > 0`, o produto exibe badge de alerta na página de Estoque |
| RN-EST-008 | `BasePrice` e `CostPrice` (quando preenchido) devem ser valores positivos maiores que zero |
| RN-EST-009 | `ProductCategory` só pode ser excluída se não houver produtos vinculados a ela; caso contrário, exibir mensagem de bloqueio com contagem de produtos afetados |

---

## Critérios de aceite (Gherkin)

```gherkin
# ─── CONTROLE DE CAIXA ───────────────────────────────────────────────────────

Cenário: Acesso ao PDV sem caixa aberto
  Dado que não há caixa aberto para a empresa
  Quando o usuário navega para /pdv
  Então o sistema exibe modal de abertura de caixa com campo "Valor inicial"
  E o usuário não consegue interagir com o carrinho sem abrir o caixa

Cenário: Tentativa de abrir segundo caixa
  Dado que há um caixa aberto para a empresa
  Quando um segundo usuário (ou o mesmo) tenta abrir outro caixa
  Então o sistema retorna erro "Já existe um caixa aberto"
  E o caixa existente permanece inalterado

Cenário: Fechamento de caixa com relatório
  Dado que há um caixa aberto com vendas registradas
  Quando o usuário informa o valor físico contado e confirma o fechamento
  Então o sistema registra `ClosingAmount`, muda status para `Closed`
  E exibe relatório com: total de vendas por método, sangrias, suprimentos, saldo esperado vs. declarado e diferença

Cenário: Sangria bloqueada por saldo insuficiente
  Dado que o saldo do caixa em dinheiro é R$ 30,00
  Quando o usuário tenta registrar sangria de R$ 50,00
  Então o sistema exibe erro "Saldo insuficiente para sangria"

# ─── VENDA ───────────────────────────────────────────────────────────────────

Cenário: Venda com pagamento misto
  Dado que há um caixa aberto
  E o produto "Camiseta Azul M" tem estoque = 3 e preço = R$ 40,00
  Quando o usuário adiciona 2 unidades ao carrinho (subtotal R$ 80,00)
  E informa R$ 50,00 em Pix + R$ 30,00 em Dinheiro
  E confirma a venda
  Então a venda é criada com status Completed
  E o estoque da variante cai para 1
  E um FinancialEntry Receivable de R$ 80,00 com Status=Paid é gerado

Cenário: Pagamentos não fecham o total
  Dado que o total da venda é R$ 80,00
  Quando o usuário informa apenas R$ 70,00 em pagamentos e tenta finalizar
  Então o sistema exibe alerta "Faltam R$ 10,00 para fechar o total"
  E bloqueia a confirmação

Cenário: Venda com desconto
  Dado que o carrinho tem subtotal de R$ 100,00
  Quando o usuário aplica desconto de R$ 15,00
  Então o total exibido passa a ser R$ 85,00
  E a venda é concluída por R$ 85,00
  E o FinancialEntry gerado é de R$ 85,00

Cenário: Desconto maior que o total
  Dado que o carrinho tem subtotal de R$ 50,00
  Quando o usuário tenta aplicar desconto de R$ 60,00
  Então o sistema bloqueia e exibe "Desconto não pode ser maior que o total"

Cenário: Cancelamento de venda
  Dado que uma venda com status Completed existe na sessão atual
  Quando o usuário solicita cancelamento e confirma
  Então a venda muda para status Cancelled
  E o estoque NÃO é reaberto (MVP sem devolução)
  E a FinancialEntry correspondente é excluída

Cenário: Venda sem cliente identificado
  Dado que o usuário não associa nenhum cliente
  Quando a venda é concluída
  Então ClientId fica nulo
  E o FinancialEntry é gerado com descrição "Venda VD-XXXX — Consumidor Final"

# ─── ESTOQUE ─────────────────────────────────────────────────────────────────

Cenário: Alerta de estoque mínimo
  Dado que uma variante tem StockQuantity = 1 e MinStockAlert = 5
  Quando o usuário acessa a página /estoque
  Então o produto exibe badge vermelho de "Estoque baixo"

Cenário: Produto com MinStockAlert = 0 não exibe alerta
  Dado que uma variante tem StockQuantity = 0 e MinStockAlert = 0
  Quando o usuário acessa a página /estoque
  Então o produto não exibe badge de alerta

Cenário: Bloqueio de adição ao carrinho sem estoque
  Dado que uma variante tem StockQuantity = 0
  Quando o usuário tenta adicionar essa variante ao carrinho no PDV
  Então o sistema bloqueia e exibe "Produto sem estoque"

Cenário: Corrida de estoque entre adição e confirmação
  Dado que a variante tem StockQuantity = 1
  E o usuário adicionou o item ao carrinho mas ainda não confirmou
  Quando outro usuário vende a última unidade enquanto isso
  E o primeiro usuário tenta confirmar
  Então o sistema retorna erro "Estoque insuficiente para 'Camiseta Azul M' — disponível: 0"
  E a venda não é concluída

Cenário: Ajuste manual de estoque
  Dado que o usuário está na página /estoque, variante com StockQuantity = 10
  Quando o usuário registra ajuste de +5 com motivo "Recebimento de fornecedor"
  Então StockQuantity passa para 15
  E um StockMovement do tipo In é registrado com o motivo informado

Cenário: Ajuste manual sem motivo
  Quando o usuário tenta registrar ajuste de estoque sem preencher o motivo
  Então o sistema bloqueia e exibe "Motivo é obrigatório"

Cenário: SKU duplicado
  Dado que já existe uma variante com SKU "CAM-001" na empresa
  Quando o usuário tenta cadastrar outra variante com o mesmo SKU
  Então o sistema exibe erro "SKU já utilizado por outro produto"

Cenário: Exclusão de produto com vendas
  Dado que um produto tem SaleItems vinculados
  Quando o usuário tenta excluir o produto
  Então o sistema bloqueia a exclusão e oferece a opção de inativar o produto

Cenário: Exclusão de categoria com produtos
  Dado que uma categoria tem 3 produtos vinculados
  Quando o usuário tenta excluir a categoria
  Então o sistema exibe "Não é possível excluir: 3 produtos usam esta categoria"

Cenário: Produto inativo não aparece no PDV
  Dado que um produto tem IsActive = false
  Quando o usuário busca esse produto no PDV
  Então o produto não aparece nos resultados

Cenário: Variante inativa não aparece no PDV
  Dado que um produto tem IsActive = true mas uma variante tem IsActive = false
  Quando o usuário seleciona o produto no PDV
  Então a variante inativa não é exibida como opção de seleção
```

---

## Próximos passos

1. ~~**PO** — revisar este documento, ajustar regras de negócio e critérios de aceite~~ ✅ Concluído em 2026-05-13
2. ~~**Gabriel** — responder as perguntas abertas~~ ✅ Concluído em 2026-05-13
3. **Arquiteto** — implementar Fase 1 (backend: entidades, use cases, migration)
4. **Designer** — implementar Fase 1 (frontend: página `/estoque`)
5. **QA** — cobrir Fase 1 com testes unitários e de integração
6. Repetir para Fase 2 e Fase 3

---

## Revisão PO

> Revisado em: 2026-05-13
> Revisado por: Agente PO

### Status: **Aprovado** ✅ (pendências respondidas em 2026-05-13)

O plano tem uma base sólida. As entidades estão bem pensadas, a divisão em fases faz sentido e as integrações com o módulo Financeiro estão corretas. No entanto, havia lacunas importantes de regras de negócio, ambiguidades nas entidades e ausência de critérios de aceite para cenários críticos do usuário real. Todos os itens foram corrigidos diretamente no documento antes desta seção.

---

### Ajustes feitos nesta revisão

**Regras de negócio — completadas/corrigidas:**
- `RN-PDV-003` ficou ambígua: reescrita para deixar explícito que a comparação é com `TotalAmount` (já com desconto aplicado), não com `GrossAmount`
- `RN-PDV-004` foi completada: adicionada a cláusula de atomicidade — se qualquer decremento de estoque falhar, a venda inteira é revertida (rollback de transação)
- `RN-PDV-005` foi completada: FinancialEntry deve ter `Status=Paid` e `PaidAt=now` (venda PDV é sempre pagamento à vista)
- `RN-PDV-007` foi completada: explicitado o que acontece com a `FinancialEntry` ao cancelar uma venda
- Adicionadas 5 novas regras: `RN-PDV-008` (janela de cancelamento), `RN-PDV-009` (desconto máximo), `RN-PDV-010` (formato do número), `RN-PDV-011` (descrição da FinancialEntry), `RN-PDV-012` (saldo para sangria)
- Adicionadas 5 novas regras de estoque: `RN-EST-005` (SKU único), `RN-EST-006` (produto/variante inativa oculta no PDV), `RN-EST-007` (lógica do alerta de mínimo com MinStockAlert=0), `RN-EST-008` (validação de preços positivos), `RN-EST-009` (bloqueio de exclusão de categoria)

**Entidades — completadas:**
- `Sale`: adicionado campo `GrossAmount` (antes do desconto) para auditoria; adicionado `SoldByUserId` para rastreabilidade; nota explicando os status
- `SaleItem`: documentado que `Quantity` mínimo é 1 e que `UnitPrice` vem de `PriceOverride ?? BasePrice`
- `CashRegisterMovement`: adicionado `CreatedByUserId` (obrigatório para auditoria); documentada a semântica de `Amount` (sempre positivo, direção determinada pelo `Type`)

**Decisões de produto — adicionadas:**
- Decisão 7: produto sem variante explícita é tratado como variante única implícita (simplifica cadastro rápido)
- Decisão 8: mapeamento de permissões por papel para PDV e Estoque (lacuna crítica que teria gerado debates durante implementação)
- Decisão 9: desconto em R$ apenas, aplicado sobre o total (não por item)
- Decisão 10: `FinancialEntry` da venda já nasce como `Paid` (não `Open`)

**Integração com módulos existentes — completada:**
- Explicitado que o Dashboard não precisa de mudança para incluir receitas do PDV
- Explicitado o momento correto de remover os badges "Em breve" da sidebar

**Critérios de aceite (Gherkin) — expandidos:**
- Os 6 cenários originais foram reescritos com contexto mais preciso (Given/When/Then completos)
- Adicionados 12 novos cenários cobrindo: fechamento de caixa com relatório, sangria bloqueada, venda com desconto, desconto inválido, cancelamento de venda, venda sem cliente, alerta com MinStockAlert=0, corrida de estoque (race condition), ajuste sem motivo, SKU duplicado, exclusão de produto com vendas, exclusão de categoria com produtos

---

### Decisões respondidas por Gabriel (2026-05-13)

| # | Pergunta | Resposta |
|---|---|---|
| P1 | Técnico gerencia estoque? | ✅ Sim — Técnico pode cadastrar produto e ajustar estoque |
| P2 | Backend cria variante automaticamente? | ✅ Sim — ao salvar produto simples, backend cria 1 variante implícita |
| P3 | `SaleItem.Quantity` inteiro ou decimal? | `decimal` — suporta venda por peso/metragem no MVP |
| P4 | Listagem do `/estoque` por produto ou variante? | Por produto — uma linha por produto, expande para ver variantes |
| P5 | Janela de cancelamento | Dentro da mesma sessão de caixa |
| P6 | Permissões no caixa | Todos que operam o PDV podem fazer tudo (sangria, fechar, ver relatório) |
| P7 | UX de seleção de variante no PDV | Modal/popover com grid de opções |
| P8 | Sequência de número da venda | Independente — VD-0001 (não compartilha com OS/ORC) |

> Com estas respostas, o plano está **totalmente aprovado** e pronto para implementação.

---

## Ajustes da mesclagem com a review (2026-12-21)

A branch `feature/pdv-estoque` foi mesclada na `review` e o backend foi adaptado às regras da revisão. Mudanças de contrato que o frontend precisa conhecer:

| # | Ajuste | Motivo |
|---|---|---|
| A1 | `POST /api/sales` exige `requestId` (GUID gerado pelo cliente ao abrir o checkout). Repetir o mesmo `requestId` devolve a venda já criada (200) em vez de criar outra (201) | Duplo clique ou nova tentativa de rede nunca vende duas vezes |
| A2 | `cashRegisterSessionId` (opcional) passa a ser conferido: se não for o caixa aberto, 409 | A venda não cai num caixa diferente do que está na tela |
| A3 | Todas as rotas exigem `X-Company-Id` de um membro ativo (`[CompanyAccess]`) e empresa com tipo de negócio Produtos ou Ambos (403 se for só serviços) | Isolamento e regra do módulo no servidor |
| A4 | Cancelar venda e excluir produto, variante ou categoria: só Proprietário, Sócio e Gerente (403 para Técnico) | Ações que apagam receita ou histórico; matriz em `requisitos-v1.md` |
| A5 | Técnico vê só as próprias vendas (lista, detalhe, recibo) e só associa clientes das OS dele | Mesma regra de clientes da revisão (nota ² da matriz) |
| A6 | Valores com fração de centavo, preço base ou de custo zero, quantidade com mais de 3 casas: recusados (400 na validação ou 422 na regra) | Regra de dinheiro da revisão e RN-EST-008 |
| A7 | Soma dos pagamentos tem de bater ao centavo (antes havia tolerância de R$ 0,01) | RN-PDV-003 |
| A8 | `stockQuantity` em `PUT .../variants/{id}` é opcional; quando muda, a diferença vira movimentação "Correção pelo cadastro da variante". Na criação, o estoque inicial vira movimentação "Estoque inicial" | Todo estoque é explicado por movimentações |
| A9 | Não é possível excluir a última variante de um produto (422) | O produto não poderia mais ser vendido |
| A10 | Abrir caixa com outro já aberto: 409 (antes 422) | Conflito de estado, também nas aberturas simultâneas |
| A11 | Busca de produtos e vendas ignora acento e maiúsculas | Igual às outras buscas da revisão |
| A12 | Relatório do caixa ganha `saleCount` | Informação já calculada |

Concorrência garantida no servidor: baixa de estoque por UPDATE condicional (nunca negativo, com CHECK no banco), venda + estoque + lançamento financeiro numa transação, numeração `VD-` por contador atômico na empresa, um único caixa aberto por empresa (índice único parcial), e vendas, cancelamentos, sangrias e fechamento do mesmo caixa em fila (trava da sessão aberta).

## Rodada final depois do QA e da revisão (2026-12-21)

| # | Ajuste | Motivo |
|---|--------|--------|
| D1 | Cancelar venda devolve o estoque: uma movimentação de entrada "Cancelamento da venda VD-X" por item, na mesma transação. O lançamento a receber não é apagado: ganha o status `Cancelled` e uma nota com a data | Trilha de auditoria. Lançamento cancelado não pode ser editado, pago nem excluído (422) e fica fora de todos os totais (financeiro, dashboard e fluxo de caixa) |
| D2 | Sangria, suprimento e relatório do caixa só para dono, sócio e gerente (403 para o técnico). O técnico abre, fecha e vende; para ele as respostas do caixa vêm sem `totalSales`, `saleCount` e `movements` | Os totais do caixa são da empresa. Substitui a P6 |
| D3 | `costPrice` omitido nas respostas de produto para o técnico; o valor que ele enviar é ignorado | Custo é informação de gestão |
| R1 | `requestId` repetido só devolve a venda (200) se for do mesmo vendedor e com o mesmo conteúdo (hash SHA-256 de cliente, caixa, itens, pagamentos e desconto). Senão, 409 "requestId já usado com outros dados." | Um id reaproveitado não pode devolver a venda de outra pessoa nem esconder uma venda diferente |
| R2 | SKU salvo sem espaços nas pontas e em maiúsculas ("cam-001" vira "CAM-001"): o índice único passa a valer sem diferenciar maiúsculas. A migration normaliza os SKUs; os que colidirem ganham o sufixo `-DUP<n>` para correção manual | QA M1 |
| R3 | A primeira variante real substitui a variante implícita (decisão 7), se esta estiver intacta: sem SKU, preço, atributos ou estoque, sem vendas e sem movimentações. A migration remove as implícitas intactas de produtos que já têm outra variante real | QA M2 |
| R4 | O recibo em PDF mostra o horário de Brasília (`America/Sao_Paulo`); a empresa ainda não tem fuso próprio. Todas as datas da API saem em UTC com "Z", também as lidas do banco | QA M3. Antes, só as datas recém-criadas tinham "Z" |
| R5 | Atributo repetido na mesma variante (sem diferenciar maiúsculas e acentos): 422. Nome de categoria único por empresa, sem diferenciar maiúsculas e acentos: 422 "Já existe uma categoria com esse nome." | QA M4. Duas requisições simultâneas ainda podem criar o mesmo nome; não há índice com `unaccent` porque a função não é imutável |
| R6 | Venda com total zero: 422 "A venda precisa ter valor." | QA M5 |

