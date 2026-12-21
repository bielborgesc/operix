// Fills an empty Operix instance with a fictitious small repair shop, through the public API only.
// Everything here is made up: names, phones, documents and e-mails (example.com).
//
// Usage: DEMO_PASSWORD='<password>' API_URL=http://localhost:5240 node seed.mjs

const API_URL = process.env.API_URL ?? 'http://localhost:5240';
const PASSWORD = process.env.DEMO_PASSWORD;

if (!PASSWORD) {
  console.error('Defina DEMO_PASSWORD (8+ caracteres, com ao menos 1 número). Ela vale para as duas contas de demonstração.');
  process.exit(1);
}

const OWNER = { name: 'Marina Duarte', email: 'marina@example.com' };
const TECHNICIAN = { name: 'Rafael Nogueira', email: 'rafael@example.com' };
const COMPANY = { name: 'Oficina Exemplo', segment: 'Assistência técnica', phone: '11900000000', businessType: 'Both' };

// ---------- HTTP ----------

async function call(method, path, { token, companyId, body } = {}) {
  const headers = { 'Content-Type': 'application/json' };
  if (token) headers.Authorization = `Bearer ${token}`;
  if (companyId) headers['X-Company-Id'] = companyId;
  const res = await fetch(`${API_URL}${path}`, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
  const text = await res.text();
  const json = text ? JSON.parse(text) : {};
  if (!res.ok) throw new Error(`${method} ${path} -> ${res.status}: ${json.message ?? text}`);
  return json.data;
}

/** A client bound to one session and company. */
function session(token, companyId) {
  return {
    get: (path) => call('GET', path, { token, companyId }),
    post: (path, body) => call('POST', path, { token, companyId, body }),
    put: (path, body) => call('PUT', path, { token, companyId, body }),
    patch: (path, body) => call('PATCH', path, { token, companyId, body }),
  };
}

// ---------- Fictitious data helpers ----------

/** Valid check digits on a made-up base, so the number passes validation without belonging to anyone known. */
function cpfFrom(base9) {
  const digits = String(base9).padStart(9, '0').split('').map(Number);
  for (const length of [9, 10]) {
    const sum = digits.slice(0, length).reduce((acc, d, i) => acc + d * (length + 1 - i), 0);
    const rest = (sum * 10) % 11;
    digits.push(rest === 10 ? 0 : rest);
  }
  return digits.join('');
}

function cnpjFrom(base12) {
  const digits = String(base12).padStart(12, '0').split('').map(Number);
  for (const weights of [[5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2], [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]]) {
    const sum = weights.reduce((acc, w, i) => acc + w * digits[i], 0);
    const rest = sum % 11;
    digits.push(rest < 2 ? 0 : 11 - rest);
  }
  return digits.join('');
}

const phone = (n) => `1190000${String(n).padStart(4, '0')}`;

function dayOffset(days) {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return date.toISOString().slice(0, 10);
}

function dayOfThisMonth(day) {
  const date = new Date();
  date.setDate(day);
  return date.toISOString().slice(0, 10);
}

// ---------- Steps ----------

async function createAccounts() {
  await call('POST', '/api/auth/register', { body: { ...OWNER, password: PASSWORD } });
  const owner = await call('POST', '/api/auth/login', { body: { email: OWNER.email, password: PASSWORD } });
  const company = await session(owner.accessToken).post('/api/companies', COMPANY);
  const api = session(owner.accessToken, company.id);

  await call('POST', '/api/auth/register', { body: { ...TECHNICIAN, password: PASSWORD } });
  const technician = await call('POST', '/api/auth/login', { body: { email: TECHNICIAN.email, password: PASSWORD } });
  const invite = await api.post(`/api/companies/${company.id}/members/invite`, { email: TECHNICIAN.email, role: 'Technician' });
  const token = new URL(invite.inviteLink).searchParams.get('token');
  await session(technician.accessToken).post('/api/companies/invites/accept', { token });

  return { api, technicianId: technician.userId };
}

const CLIENTS = [
  { name: 'Ana Beatriz Moreira', city: 'São Paulo', neighborhood: 'Vila Mariana' },
  { name: 'Carlos Eduardo Pacheco', city: 'São Paulo', neighborhood: 'Tatuapé' },
  { name: 'Fernanda Lima Rocha', city: 'Santo André', neighborhood: 'Centro' },
  { name: 'João Pedro Albuquerque', city: 'São Paulo', neighborhood: 'Pinheiros' },
  { name: 'Luciana Ferraz', city: 'Guarulhos', neighborhood: 'Vila Galvão' },
  { name: 'Marcos Vinícius Teixeira', city: 'São Paulo', neighborhood: 'Santana' },
  { name: 'Patrícia Gomes de Sá', city: 'Osasco', neighborhood: 'Presidente Altino' },
  { name: 'Ricardo Tavares', city: 'São Paulo', neighborhood: 'Mooca' },
  { name: 'Sônia Aparecida Campos', city: 'São Bernardo do Campo', neighborhood: 'Rudge Ramos' },
  { name: 'Thiago Nascimento', city: 'São Paulo', neighborhood: 'Lapa' },
  { name: 'Vanessa Cristina Prado', city: 'Diadema', neighborhood: 'Centro' },
  { name: 'Hugo Martins Barreto', city: 'São Paulo', neighborhood: 'Butantã' },
  { name: 'Padaria Pão Dourado Ltda', city: 'São Paulo', neighborhood: 'Ipiranga', company: true },
  { name: 'Escritório Contábil Ribeiro', city: 'São Paulo', neighborhood: 'Bela Vista', company: true },
  { name: 'Clínica Sorriso Leste', city: 'São Paulo', neighborhood: 'Penha', company: true },
];

async function createClients(api) {
  const created = [];
  for (const [i, client] of CLIENTS.entries()) {
    const firstName = client.name.split(' ')[0].toLowerCase().normalize('NFD').replace(/[^a-z]/g, '');
    created.push(await api.post('/api/clients', {
      name: client.name,
      type: client.company ? 'Company' : 'Individual',
      document: client.company ? cnpjFrom(112233440001 + i * 1013) : cpfFrom(123456780 + i * 7919),
      phone: phone(i + 1),
      email: `${firstName}@example.com`,
      city: client.city,
      neighborhood: client.neighborhood,
      state: 'SP',
    }));
  }
  return created;
}

const service = (description, unitPrice) => ({ type: 'Service', description, quantity: 1, unitPrice });
const part = (description, unitPrice, quantity = 1) => ({ type: 'Part', description, quantity, unitPrice });

async function createQuotes(api, clients) {
  const quotes = [
    { client: 0, description: 'Troca de tela do iPhone 12', items: [part('Tela OLED compatível', 690), service('Mão de obra de troca de tela', 150)], status: 'Approved' },
    { client: 12, description: 'Manutenção de 4 notebooks do caixa e escritório', items: [service('Limpeza interna e troca de pasta térmica', 120), part('SSD 480 GB', 289, 2), service('Reinstalação do sistema', 90)], discount: 10, discountType: 'Percentage', paymentType: 'Installment', installments: 3, status: 'Sent' },
    { client: 3, description: 'Troca de bateria do Galaxy S21', items: [part('Bateria original', 249), service('Mão de obra', 80)], discount: 30, discountType: 'Fixed', status: 'Sent' },
    { client: 5, description: 'Recuperação de placa de notebook após queda de líquido', items: [service('Diagnóstico e limpeza da placa', 180), part('Conector de carga', 65)], status: 'Rejected' },
    { client: 9, description: 'Troca do conector de carga do Moto G', items: [part('Conector de carga USB-C', 45), service('Mão de obra', 70)], status: 'Draft' },
    { client: 13, description: 'Instalação de rede e configuração de impressora', items: [service('Configuração de roteador e rede', 220), part('Cabo de rede Cat6 (metro)', 3.5, 30)], status: 'Draft' },
  ];

  const transitions = { Draft: [], Sent: ['Sent'], Approved: ['Sent', 'Approved'], Rejected: ['Sent', 'Rejected'] };
  for (const quote of quotes) {
    const created = await api.post('/api/quotes', {
      clientId: clients[quote.client].id,
      description: quote.description,
      discount: quote.discount ?? 0,
      discountType: quote.discountType ?? 'Fixed',
      validUntil: dayOffset(15),
      items: quote.items,
      paymentType: quote.paymentType ?? 'Cash',
      installmentCount: quote.installments ?? null,
    });
    for (const status of transitions[quote.status]) await api.patch(`/api/quotes/${created.id}/status`, { status });
  }
}

async function createServiceOrders(api, clients, technicianId) {
  const orders = [
    { client: 1, description: 'Notebook Dell não liga', services: [['Diagnóstico', 80], ['Troca do conector de energia', 120]], parts: [['Conector DC', 55]], path: ['InProgress', 'Completed'] },
    { client: 2, description: 'Troca de tela do Galaxy A54', services: [['Mão de obra de troca de tela', 120]], parts: [['Tela AMOLED', 480]], path: ['InProgress', 'Completed'], technician: true },
    { client: 4, description: 'Videogame desligando sozinho', services: [['Limpeza interna e troca de pasta térmica', 150]], parts: [], path: ['InProgress'], technician: true },
    { client: 6, description: 'iPad com bateria estufada', services: [['Troca de bateria', 130]], parts: [['Bateria compatível', 320]], path: ['InProgress', 'WaitingParts'] },
    { client: 7, description: 'Computador lento, revisão geral', services: [['Formatação e backup', 150]], parts: [['Memória 8 GB DDR4', 199]], path: ['InProgress'] },
    { client: 10, description: 'Celular caiu na água', services: [['Diagnóstico', 80]], parts: [], path: [], technician: true },
    { client: 14, description: 'Impressora da recepção puxando duas folhas', services: [['Revisão da tracionadora', 110]], parts: [['Rolete de papel', 75]], path: [] },
    { client: 8, description: 'Tablet com touch falhando', services: [['Diagnóstico', 80]], parts: [], path: ['Cancelled'] },
  ];

  for (const order of orders) {
    const created = await api.post('/api/service-orders', {
      clientId: clients[order.client].id,
      assignedToId: order.technician ? technicianId : null,
      description: order.description,
      expectedDate: dayOffset(3),
      services: order.services.map(([name, price]) => ({ name, price })),
      parts: order.parts.map(([description, value]) => ({ description, value })),
    });
    for (const status of order.path) await api.patch(`/api/service-orders/${created.id}/status`, { status });
  }
}

async function createFinancialEntries(api, clients) {
  const entries = [
    { type: 'Payable', description: 'Aluguel da loja', supplierName: 'Imobiliária Exemplo', amount: 3200, dueDate: dayOfThisMonth(5), category: 'Aluguel', pay: 'full' },
    { type: 'Payable', description: 'Conta de energia', supplierName: 'Distribuidora de energia', amount: 412.37, dueDate: dayOffset(-4), category: 'Energia' },
    { type: 'Payable', description: 'Internet fibra', supplierName: 'Provedor Exemplo', amount: 149.9, dueDate: dayOfThisMonth(10), category: 'Internet', pay: 'full' },
    { type: 'Payable', description: 'Compra de telas e baterias', supplierName: 'Distribuidora de Peças Exemplo', amount: 2860, dueDate: dayOffset(8), category: 'Fornecedor' },
    { type: 'Payable', description: 'Contador', supplierName: 'Escritório Contábil Ribeiro', amount: 650, dueDate: dayOffset(12), category: 'Serviços' },
    { type: 'Receivable', description: 'Contrato de manutenção mensal', client: 12, amount: 890, dueDate: dayOfThisMonth(3), category: 'Serviços', pay: 'full' },
    { type: 'Receivable', description: 'Instalação de rede', client: 14, amount: 1450, dueDate: dayOffset(-6), category: 'Serviços', pay: 600 },
    { type: 'Receivable', description: 'Revisão de computadores', client: 13, amount: 720, dueDate: dayOffset(10), category: 'Serviços' },
    { type: 'Receivable', description: 'Conserto de notebook (combinado para 30 dias)', client: 7, amount: 380, dueDate: dayOffset(-9), category: 'Serviços' },
  ];

  for (const entry of entries) {
    const created = await api.post('/api/financial', {
      type: entry.type,
      description: entry.description,
      clientId: entry.client === undefined ? null : clients[entry.client].id,
      supplierName: entry.supplierName ?? null,
      amount: entry.amount,
      dueDate: entry.dueDate,
      category: entry.category,
    });
    if (entry.pay === 'full') await api.patch(`/api/financial/${created.id}/pay`, {});
    else if (typeof entry.pay === 'number') await api.patch(`/api/financial/${created.id}/pay`, { paidAmount: entry.pay });
  }
}

const CATALOG = [
  { category: 'Capas e películas', name: 'Capa de silicone', basePrice: 49.9, costPrice: 14, variants: [['Preta', 'iPhone 13', 18], ['Azul', 'iPhone 13', 9], ['Preta', 'Galaxy S23', 12]] },
  { category: 'Capas e películas', name: 'Película de vidro 3D', basePrice: 39.9, costPrice: 8, variants: [['Transparente', 'iPhone 13', 25], ['Transparente', 'Galaxy A54', 3]] },
  { category: 'Carregadores e cabos', name: 'Carregador USB-C 20 W', basePrice: 89.9, costPrice: 32, variants: [['Branco', 'Único', 14]] },
  { category: 'Carregadores e cabos', name: 'Cabo USB-C 1 m', basePrice: 34.9, costPrice: 9, variants: [['Branco', '1 m', 30], ['Preto', '2 m', 2]] },
  { category: 'Áudio', name: 'Fone Bluetooth', basePrice: 159.9, costPrice: 70, variants: [['Preto', 'Único', 6], ['Branco', 'Único', 1]] },
  { category: 'Peças', name: 'Bateria para Galaxy S21', basePrice: 249, costPrice: 120, variants: [['Original', 'Único', 4]] },
];

const hasAttributes = (variant, color, model) =>
  variant.attributeValues.some((a) => a.value === color) && variant.attributeValues.some((a) => a.value === model);

async function createCatalog(api) {
  const categories = new Map();
  const variants = [];
  for (const item of CATALOG) {
    if (!categories.has(item.category)) categories.set(item.category, await api.post('/api/product-categories', { name: item.category }));
    const product = await api.post('/api/products', {
      categoryId: categories.get(item.category).id,
      name: item.name,
      basePrice: item.basePrice,
      costPrice: item.costPrice,
    });
    for (const [color, model, stock] of item.variants) {
      // The API answers with the whole product; find the variant just created by its attributes.
      const updated = await api.post(`/api/products/${product.id}/variants`, {
        stockQuantity: stock,
        minStockAlert: 5,
        isActive: true,
        attributes: [{ attributeName: 'Cor', value: color }, { attributeName: 'Modelo', value: model }],
      });
      const variant = updated.variants.find((v) => hasAttributes(v, color, model));
      variants.push({ id: variant.id, price: item.basePrice });
    }
  }
  return variants;
}

async function runCashRegister(api, variants, clients) {
  const cash = await api.post('/api/cash-register/open', { openingAmount: 200 });
  const sales = [
    { items: [[0, 1], [7, 1]], method: 'Pix' },
    { items: [[5, 2]], method: 'Cash' },
    { items: [[8, 1]], method: 'CreditCard', client: 3 },
    { items: [[3, 1], [6, 1]], method: 'DebitCard' },
  ];
  for (const sale of sales) {
    const items = sale.items.map(([index, quantity]) => ({ productVariantId: variants[index].id, quantity }));
    const total = sale.items.reduce((sum, [index, quantity]) => sum + variants[index].price * quantity, 0);
    await api.post('/api/sales', {
      requestId: crypto.randomUUID(),
      clientId: sale.client === undefined ? null : clients[sale.client].id,
      cashRegisterSessionId: cash.id,
      items,
      payments: [{ method: sale.method, amount: Math.round(total * 100) / 100 }],
    });
  }
  await api.post(`/api/cash-register/${cash.id}/movement`, { type: 'Withdrawal', amount: 50, notes: 'Troco para o caixa da recepção' });
}

async function main() {
  console.log(`Populando ${API_URL}...`);
  const { api, technicianId } = await createAccounts();
  const clients = await createClients(api);
  await createQuotes(api, clients);
  await createServiceOrders(api, clients, technicianId);
  await createFinancialEntries(api, clients);
  const variants = await createCatalog(api);
  await runCashRegister(api, variants, clients);
  console.log(`Pronto. Entre com ${OWNER.email} (dona) ou ${TECHNICIAN.email} (técnico) e a senha de DEMO_PASSWORD.`);
}

main().catch((error) => {
  console.error(error.message);
  process.exit(1);
});
