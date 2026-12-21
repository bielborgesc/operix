# Requisitos Operix — v1 (MVP)

> Versão: 1.0  
> Data: Abril 2026  
> Status: Em desenvolvimento

---

## 1. Visão geral do produto

Operix é um SaaS ERP para pequenos negócios de serviço brasileiros — assistências técnicas, freelancers e prestadores de serviço. O produto deve ser simples o suficiente para que o usuário nunca precise de suporte para entender como usar.

**Público-alvo:** Proprietários de assistências técnicas, técnicos autônomos, pequenas empresas de serviços com até 10 funcionários.


---

## 2. Módulos do MVP

### 2.1 Autenticação

**Funcionalidades:**
- Registro de novo usuário (nome, e-mail, senha)
- Login com e-mail e senha
- Logout
- Refresh token (renovação automática de sessão)
- Recuperação de senha via e-mail
- Onboarding wizard após primeiro login (3 passos + convite de equipe)

**Regras de negócio:**
- Senha mínima de 8 caracteres com ao menos 1 número
- Token JWT expira em 60 minutos
- Refresh token expira em 7 dias
- Após 5 tentativas de login erradas, bloquear por 15 minutos
- E-mail deve ser único no sistema

**Onboarding (4 passos):**
1. Dados da empresa (nome, segmento, telefone)
2. Serviços padrão (nome + preço padrão, até 3)
3. Convite de equipe (opcional — e-mail + papel)
4. Tela de conclusão com botão "Ir para o Dashboard"

---

### 2.2 Multi-empresa e controle de usuários

**Funcionalidades:**
- Um usuário pode criar e pertencer a múltiplas empresas
- Seletor de empresa no topo da sidebar
- Convite de membros por e-mail
- Reenvio de convite pendente
- Remoção de membro (com confirmação)
- Edição do papel de um membro

**Papéis e permissões:**

| Permissão | Proprietário | Sócio | Gerente | Técnico |
|---|---|---|---|---|
| Dashboard | ✅ | ✅ | ✅ | ✅ |
| OS — visualizar todas | ✅ | ✅ | ✅ | ❌ |
| OS — visualizar próprias | ✅ | ✅ | ✅ | ✅ |
| OS — criar/editar | ✅ | ✅ | ✅ | ✅ ¹ |
| OS — excluir | ✅ | ✅ | ❌ | ❌ |
| Orçamentos | ✅ | ✅ | ✅ | ❌ |
| Financeiro | ✅ | ✅ | ✅ | ❌ |
| Clientes | ✅ | ✅ | ✅ | ² |
| Configurações da empresa | ✅ | ✅ | ❌ | ❌ |
| Gerenciar membros | ✅ | ❌ | ❌ | ❌ |
| Ver lista de membros | ✅ | ✅ | ✅ | ❌ ³ |
| Criar nova empresa | ✅ | ✅ | ✅ | ✅ |
| Estoque — ver, cadastrar produto/variante/categoria, ajustar estoque ⁴ | ✅ | ✅ | ✅ | ✅ ⁶ |
| Estoque — excluir produto, variante ou categoria ⁴ | ✅ | ✅ | ✅ | ❌ |
| PDV — vender ⁴ | ✅ | ✅ | ✅ | ✅ ⁵ |
| PDV — abrir e fechar caixa ⁴ | ✅ | ✅ | ✅ | ✅ ⁷ |
| PDV — sangria, suprimento e relatório do caixa ⁴ | ✅ | ✅ | ✅ | ❌ |
| PDV — histórico de vendas e recibo ⁴ | ✅ | ✅ | ✅ | ✅ ⁵ |
| PDV — cancelar venda ⁴ | ✅ | ✅ | ✅ | ❌ |

¹ O técnico só cria OS para clientes que já aparecem em OS atribuídas a ele, e a OS fica sempre atribuída a ele.
² O técnico só vê nome e telefone dos clientes que estão em OS atribuídas a ele (a busca usa só esses campos). Não cria, edita nem exclui clientes; cliente fora das OS dele aparece como não encontrado.
³ A lista traz e-mails e só serve para atribuir OS, o que o técnico não faz.
⁴ Estoque e PDV só existem para empresas com tipo de negócio "Produtos" ou "Ambos"; numa empresa só de serviços a API responde 403. Quem opera o PDV cadastra, ajusta estoque, abre e fecha o caixa e vende (decisões 8 e P1 do `docs/pdv-estoque-plan.md`). Excluir cadastro, cancelar venda, sangria, suprimento e o relatório do caixa ficam com a gestão (decisão D2 de 2026-12-21, que substitui a P6).
⁵ O técnico vê só as vendas que ele fez, e ao vender só associa clientes das OS atribuídas a ele (mesma regra da nota ²).
⁶ O técnico não recebe o preço de custo (`costPrice` some da resposta) e não o define nem altera: ao cadastrar, o valor enviado é ignorado; ao editar, o custo atual é mantido.
⁷ Para o técnico, abrir, fechar e consultar o caixa atual devolvem só a confirmação: `totalSales` e `saleCount` vêm `null` e `movements` vem vazio.

**Regras de negócio:**
- Toda empresa deve ter ao menos um Proprietário
- Não é possível remover o último Proprietário
- Ao aceitar convite, o usuário pode usar conta existente ou criar uma nova
- Convite expira em 72 horas
- Ao trocar de empresa, todos os dados em tela são recarregados com o contexto da nova empresa

---

### 2.3 Dashboard

**Funcionalidades:**
- Saudação dinâmica com nome do usuário e hora do dia
- 4 KPI cards: OS Abertas, OS Concluídas hoje, A Receber (mês), A Pagar (mês)
- Tabela das últimas 5 OS com link "Ver todas"
- Gráfico de fluxo do mês (entradas vs saídas por dia)
- Resumo financeiro do mês (Entradas, Saídas, Saldo)

**Regras de negócio:**
- Todos os dados são escopados pela empresa ativa
- Técnico vê apenas suas próprias OS no dashboard
- Valores monetários formatados como "R$ 1.250,00"
- Datas formatadas como "DD/MM/AAAA"

---

### 2.4 Ordens de Serviço (OS)

**Funcionalidades:**
- Listagem com busca por cliente ou serviço
- Filtro por status
- Criar nova OS (modal)
- Visualizar detalhes (drawer lateral)
- Editar OS
- Excluir OS (com confirmação)
- Alterar status da OS
- Timeline de histórico de status
- Finalizar OS

**Campos da OS:**
- Número (gerado automaticamente, sequencial por empresa)
- Cliente (obrigatório, busca em tempo real)
- Serviço(s) (multi-select)
- Descrição do problema (obrigatório)
- Data de abertura (automática)
- Data prevista de conclusão
- Responsável (usuário da empresa)
- Status
- Observações internas
- Peças/materiais utilizados (descrição + valor)
- Valor total

**Status possíveis:**
- Aberta (azul) — estado inicial
- Em andamento (laranja)
- Aguardando peças (amarelo)
- Concluída (verde)
- Cancelada (cinza)

**Regras de negócio:**
- Número da OS é único por empresa e sequencial (ex: OS-0001)
- Ao concluir a OS, gera automaticamente uma conta a receber no Financeiro (se houver valor)
- OS cancelada não pode ser reaberta, apenas duplicada
- Técnico só pode alterar status das OS atribuídas a ele
- Toda mudança de status é registrada na timeline com usuário e data/hora

---

### 2.5 Orçamentos

**Funcionalidades:**
- Listagem com busca e filtro por status
- Criar novo orçamento
- Editar orçamento (apenas em status Rascunho ou Enviado)
- Excluir orçamento (apenas Rascunho)
- Gerar e baixar PDF
- Marcar como Enviado
- Registrar aprovação ou recusa
- Converter orçamento aprovado em OS (automático ou manual, conforme configuração)
- Duplicar orçamento

**Campos do orçamento:**
- Número (gerado automaticamente, sequencial por empresa)
- Cliente (obrigatório)
- Descrição geral do serviço
- Data de emissão (automática)
- Data de validade (padrão configurável)
- Responsável
- Itens de peças (descrição, quantidade, valor unitário)
- Itens de serviços (descrição, quantidade/horas, valor unitário)
- Desconto (em % ou R$)
- Observações ao cliente (aparecem no PDF)
- Observações internas (não aparecem no PDF)

**Status possíveis:**
- Rascunho (cinza)
- Enviado (azul)
- Aprovado (verde)
- Recusado (vermelho)
- Expirado (laranja) — gerado automaticamente após a data de validade

**PDF gerado inclui:**
- Logo e dados da empresa
- Dados completos do cliente
- Número e data do orçamento
- Descrição geral
- Tabela de peças com subtotal
- Tabela de serviços com subtotal
- Desconto
- Total geral
- Data de validade
- Observações ao cliente
- Campo de assinatura do cliente
- Rodapé com "Emitido por Operix"

**Regras de negócio:**
- Orçamento aprovado não pode ser editado
- Ao expirar, o status muda automaticamente (job agendado)
- Se configurado para criação automática, ao aprovar gera OS com os dados do orçamento
- Número do orçamento fica vinculado na OS gerada
- Desconto não pode ser maior que o total de itens

---

### 2.6 Financeiro

**Funcionalidades:**
- Duas abas: Contas a Receber e Contas a Pagar
- Resumo: Total em aberto do mês atual, Total recebido/pago no mês, Vencidos
- Listagem com filtro por status e período
- Criar novo lançamento (modal)
- Editar lançamento
- Marcar como recebido/pago (com modal para informar valor parcial)
- Excluir lançamento (com confirmação)

**Campos do lançamento:**
- Tipo (Receber / Pagar)
- Descrição
- Cliente ou Fornecedor
- Valor (decimal com 2 casas, ex: 387,92)
- Data de vencimento
- Data de pagamento (preenchida ao marcar como pago)
- Valor pago (informado pelo usuário ao marcar como pago; pode ser menor que o total)
- Categoria (dropdown configurável)
- Observações
- Origem (manual / gerado por OS / gerado por orçamento)
- Parcela (ex: 2/3 — visível quando o lançamento faz parte de um parcelamento)

**Status do lançamento:**
- Em aberto (azul)
- Recebido / Pago (verde)
- Vencido (vermelho) — gerado automaticamente após a data de vencimento
- Parcialmente pago (roxo) — quando o valor recebido é menor que o total

**Regras de negócio:**
- Lançamentos vencidos são atualizados automaticamente (job agendado)
- Lançamento gerado por OS fica vinculado à OS de origem
- Ao marcar como recebido/pago, registrar a data atual automaticamente
- Valor deve ser positivo e maior que zero, preservando até 2 casas decimais
- **RN-FIN-001:** O campo Valor deve aceitar e preservar até 2 casas decimais usando vírgula como separador no padrão pt-BR (ex: 387,92 deve ser salvo como 387.92, nunca 387)
- **RN-FIN-002:** Um lançamento pode ser do tipo "parcela", vinculado a um lançamento pai via `ParentEntryId`
- **RN-FIN-003:** O resumo "A Receber/Pagar no mês" considera apenas parcelas com vencimento dentro do mês atual
- **RN-FIN-004:** Ao registrar pagamento parcial (valor recebido < valor total), o sistema cria automaticamente um lançamento residual com o saldo restante e status Em aberto
- **RN-FIN-005:** O status "Parcialmente pago" é atribuído quando há pagamento parcial registrado; o saldo gera novo lançamento vinculado
- **RN-ORC-001:** O orçamento pode ter condição de pagamento: À vista ou Parcelado em N vezes (2x a 12x); essa informação aparece no PDF gerado

---

### 2.7 Clientes

**Funcionalidades:**
- Grid de cards com busca
- Criar novo cliente (modal)
- Editar cliente (modal)
- Excluir cliente (com confirmação — bloquear se tiver OS vinculada)
- Visualizar detalhes do cliente (página dedicada)
  - Aba: Ordens de Serviço
  - Aba: Histórico financeiro

**Campos do cliente:**
- Nome completo ou Razão social (obrigatório)
- Tipo: Pessoa Física / Pessoa Jurídica
- CPF ou CNPJ
- Telefone (obrigatório)
- E-mail
- CEP (com auto-preenchimento de endereço via ViaCEP)
- Logradouro, número, complemento, bairro, cidade, estado
- Observações

**Regras de negócio:**
- CPF/CNPJ deve ser válido (validação de dígitos verificadores)
- Não é possível excluir cliente com OS ativa (status diferente de Concluída ou Cancelada)
- Telefone formatado automaticamente no padrão brasileiro

---

### 2.8 Configurações

**Aba: Minha empresa**
- Editar nome, segmento, telefone, endereço
- Upload de logo da empresa

**Aba: Membros**
- Listar membros ativos e convidados pendentes
- Convidar novo membro (e-mail + papel)
- Alterar papel de membro
- Remover membro

**Aba: Orçamentos**
- Validade padrão em dias
- Comportamento ao aprovar (automático ou manual)
- Texto padrão de observações ao cliente

**Aba: Minha conta**
- Editar nome e telefone
- Alterar senha
- Excluir conta (com confirmação — bloquear se for o único Proprietário de alguma empresa)

---

## 3. Requisitos não funcionais

- Tempo de resposta da API menor que 500ms para 95% das requisições
- Suporte a mobile (responsivo)
- Dados sensíveis nunca trafegam em texto plano
- Todas as ações destrutivas exigem confirmação do usuário
- Estados vazios sempre têm mensagem amigável + CTA
- Loading states usam skeleton screens
- Toasts de sucesso/erro em todas as ações
- Internacionalização: apenas pt-BR no MVP

---

## 4. Integrações externas (MVP)

| Serviço | Finalidade |
|---|---|
| ViaCEP | Auto-preenchimento de endereço por CEP |
| SMTP (a definir) | Envio de convites e recuperação de senha |

---

## 5. Fora do escopo do MVP

- Emissão de NF-e / NFS-e
- Emissão de boletos
- Integração contábil
- Personalização de domínio
- App mobile nativo
- Relatórios avançados
- Integração com WhatsApp
- Portal do cliente
