// ===== Types =====

export type Role = 'proprietario' | 'socio' | 'gerente' | 'tecnico';

export interface User {
  id: string;
  name: string;
  email: string;
  phone: string;
  avatar?: string;
}

export interface Company {
  id: string;
  name: string;
  segment: string;
  phone: string;
  address: string;
  logo?: string;
}

export interface Membership {
  userId: string;
  companyId: string;
  role: Role;
  status: 'ativo' | 'convidado';
}

export interface Client {
  id: string;
  companyId: string;
  name: string;
  cpfCnpj: string;
  phone: string;
  email: string;
  address: string;
  osCount: number;
}

export interface ServiceOrder {
  id: string;
  companyId: string;
  number: string;
  clientId: string;
  clientName: string;
  service: string;
  responsible: string;
  status: 'aberta' | 'em_andamento' | 'concluida' | 'cancelada';
  description: string;
  openDate: string;
  dueDate: string;
  services: { name: string; price: number }[];
  notes: string;
  timeline: { status: string; date: string; user: string }[];
}

export interface FinancialEntry {
  id: string;
  companyId: string;
  type: 'receber' | 'pagar';
  description: string;
  clientOrSupplier: string;
  dueDate: string;
  value: number;
  status: 'em_aberto' | 'recebido' | 'pago' | 'vencido';
  category: string;
}

// ===== Users =====

export const users: User[] = [
  { id: 'u1', name: 'João Silva', email: 'joao@email.com', phone: '(11) 98765-4321' },
  { id: 'u2', name: 'Maria Souza', email: 'maria.souza@email.com', phone: '(11) 91234-5678' },
  { id: 'u3', name: 'Carlos Lima', email: 'carlos.lima@email.com', phone: '(21) 99876-5432' },
];

export const currentUserId = 'u1';

// ===== Companies =====

export const companies: Company[] = [
  { id: 'c1', name: 'Assistência Técnica JS', segment: 'assistencia', phone: '(11) 3333-4444', address: 'Rua das Flores, 123 - São Paulo/SP' },
  { id: 'c2', name: 'Elétrica do Bairro', segment: 'eletrica', phone: '(21) 2222-5555', address: 'Av. Brasil, 500 - Rio de Janeiro/RJ' },
];

// ===== Memberships =====

export const memberships: Membership[] = [
  { userId: 'u1', companyId: 'c1', role: 'proprietario', status: 'ativo' },
  { userId: 'u2', companyId: 'c1', role: 'socio', status: 'ativo' },
  { userId: 'u3', companyId: 'c1', role: 'tecnico', status: 'ativo' },
  { userId: 'u1', companyId: 'c2', role: 'socio', status: 'ativo' },
];

// ===== Clients =====

export const clients: Client[] = [
  { id: '1', companyId: 'c1', name: 'Ricardo Mendes', cpfCnpj: '123.456.789-00', phone: '(11) 98765-4321', email: 'ricardo@email.com', address: 'Rua das Flores, 123 - São Paulo/SP', osCount: 5 },
  { id: '2', companyId: 'c1', name: 'Patrícia Oliveira', cpfCnpj: '987.654.321-00', phone: '(11) 91234-5678', email: 'patricia@email.com', address: 'Av. Paulista, 1000 - São Paulo/SP', osCount: 3 },
  { id: '3', companyId: 'c1', name: 'André Souza', cpfCnpj: '456.789.123-00', phone: '(21) 99876-5432', email: 'andre@email.com', address: 'Rua do Comércio, 45 - Rio de Janeiro/RJ', osCount: 2 },
  { id: '4', companyId: 'c1', name: 'Ana Costa', cpfCnpj: '12.345.678/0001-99', phone: '(31) 98888-7777', email: 'ana@empresa.com', address: 'Rua Minas Gerais, 200 - Belo Horizonte/MG', osCount: 7 },
  { id: '5', companyId: 'c1', name: 'Pedro Santos', cpfCnpj: '321.654.987-00', phone: '(41) 97777-6666', email: 'pedro@email.com', address: 'Rua Curitiba, 89 - Curitiba/PR', osCount: 1 },
  { id: '6', companyId: 'c1', name: 'Fernanda Lima', cpfCnpj: '654.321.987-00', phone: '(51) 96666-5555', email: 'fernanda@email.com', address: 'Av. Ipiranga, 500 - Porto Alegre/RS', osCount: 4 },
  { id: '7', companyId: 'c2', name: 'Roberto Alves', cpfCnpj: '111.222.333-44', phone: '(21) 97654-3210', email: 'roberto@email.com', address: 'Rua Larga, 80 - Rio de Janeiro/RJ', osCount: 2 },
];

// ===== Service Orders =====

export const serviceOrders: ServiceOrder[] = [
  {
    id: '1', companyId: 'c1', number: '0042', clientId: '1', clientName: 'Ricardo Mendes', service: 'Troca de tela', responsible: 'Carlos Lima',
    status: 'em_andamento', description: 'Tela trincada após queda. Cliente solicita troca urgente.',
    openDate: '27/03/2026', dueDate: '29/03/2026',
    services: [{ name: 'Troca de tela LCD', price: 350 }, { name: 'Película de proteção', price: 45 }],
    notes: 'Cliente retirou o aparelho sem a capa original.',
    timeline: [
      { status: 'Aberta', date: '27/03/2026 09:00', user: 'João Silva' },
      { status: 'Em andamento', date: '27/03/2026 10:30', user: 'Carlos Lima' },
    ],
  },
  {
    id: '2', companyId: 'c1', number: '0041', clientId: '2', clientName: 'Patrícia Oliveira', service: 'Manutenção preventiva', responsible: 'Maria Souza',
    status: 'aberta', description: 'Notebook lento, solicita limpeza e formatação.',
    openDate: '26/03/2026', dueDate: '30/03/2026',
    services: [{ name: 'Formatação completa', price: 200 }, { name: 'Limpeza interna', price: 150 }],
    notes: '', timeline: [{ status: 'Aberta', date: '26/03/2026 14:00', user: 'Maria Souza' }],
  },
  {
    id: '3', companyId: 'c1', number: '0040', clientId: '3', clientName: 'André Souza', service: 'Reparo de placa', responsible: 'Carlos Lima',
    status: 'concluida', description: 'Placa-mãe com componente queimado.',
    openDate: '24/03/2026', dueDate: '26/03/2026',
    services: [{ name: 'Reparo de placa-mãe', price: 500 }, { name: 'Teste de estabilidade', price: 80 }],
    notes: 'Componente substituído com garantia de 90 dias.',
    timeline: [
      { status: 'Aberta', date: '24/03/2026 08:00', user: 'João Silva' },
      { status: 'Em andamento', date: '24/03/2026 09:15', user: 'Carlos Lima' },
      { status: 'Concluída', date: '26/03/2026 16:00', user: 'Carlos Lima' },
    ],
  },
  {
    id: '4', companyId: 'c1', number: '0039', clientId: '4', clientName: 'Ana Costa', service: 'Instalação de rede', responsible: 'Maria Souza',
    status: 'concluida', description: 'Instalação de rede cabeada no escritório.',
    openDate: '22/03/2026', dueDate: '25/03/2026',
    services: [{ name: 'Instalação de rede (10 pontos)', price: 1200 }, { name: 'Switch gerenciável', price: 450 }],
    notes: 'Projeto concluído com mapa de rede entregue.',
    timeline: [
      { status: 'Aberta', date: '22/03/2026 10:00', user: 'Maria Souza' },
      { status: 'Em andamento', date: '23/03/2026 08:00', user: 'Maria Souza' },
      { status: 'Concluída', date: '25/03/2026 17:00', user: 'Maria Souza' },
    ],
  },
  {
    id: '5', companyId: 'c1', number: '0038', clientId: '5', clientName: 'Pedro Santos', service: 'Troca de bateria', responsible: 'Carlos Lima',
    status: 'cancelada', description: 'Bateria de notebook não segura carga.',
    openDate: '20/03/2026', dueDate: '22/03/2026',
    services: [{ name: 'Bateria compatível', price: 280 }],
    notes: 'Cancelada — cliente decidiu comprar notebook novo.',
    timeline: [
      { status: 'Aberta', date: '20/03/2026 11:00', user: 'João Silva' },
      { status: 'Cancelada', date: '21/03/2026 09:00', user: 'João Silva' },
    ],
  },
  {
    id: '6', companyId: 'c1', number: '0037', clientId: '6', clientName: 'Fernanda Lima', service: 'Configuração de impressora', responsible: 'Maria Souza',
    status: 'aberta', description: 'Impressora não conecta via Wi-Fi.',
    openDate: '27/03/2026', dueDate: '28/03/2026',
    services: [{ name: 'Configuração Wi-Fi', price: 100 }],
    notes: '', timeline: [{ status: 'Aberta', date: '27/03/2026 08:30', user: 'Maria Souza' }],
  },
];

// ===== Financial Entries =====

export const financialEntries: FinancialEntry[] = [
  { id: '1', companyId: 'c1', type: 'receber', description: 'OS #0042 — Troca de tela', clientOrSupplier: 'Ricardo Mendes', dueDate: '29/03/2026', value: 395, status: 'em_aberto', category: 'Serviços' },
  { id: '2', companyId: 'c1', type: 'receber', description: 'OS #0041 — Manutenção', clientOrSupplier: 'Patrícia Oliveira', dueDate: '30/03/2026', value: 350, status: 'em_aberto', category: 'Serviços' },
  { id: '3', companyId: 'c1', type: 'receber', description: 'OS #0040 — Reparo de placa', clientOrSupplier: 'André Souza', dueDate: '26/03/2026', value: 580, status: 'recebido', category: 'Serviços' },
  { id: '4', companyId: 'c1', type: 'receber', description: 'OS #0039 — Instalação de rede', clientOrSupplier: 'Ana Costa', dueDate: '25/03/2026', value: 1650, status: 'recebido', category: 'Serviços' },
  { id: '5', companyId: 'c1', type: 'receber', description: 'OS #0037 — Impressora', clientOrSupplier: 'Fernanda Lima', dueDate: '28/03/2026', value: 100, status: 'em_aberto', category: 'Serviços' },
  { id: '6', companyId: 'c1', type: 'pagar', description: 'Aluguel do espaço', clientOrSupplier: 'Imobiliária Central', dueDate: '05/04/2026', value: 2500, status: 'em_aberto', category: 'Aluguel' },
  { id: '7', companyId: 'c1', type: 'pagar', description: 'Fornecedor de peças', clientOrSupplier: 'TechParts Ltda', dueDate: '20/03/2026', value: 1800, status: 'pago', category: 'Fornecedores' },
  { id: '8', companyId: 'c1', type: 'pagar', description: 'Internet fibra', clientOrSupplier: 'ProviderNet', dueDate: '15/03/2026', value: 199.9, status: 'vencido', category: 'Utilidades' },
  { id: '9', companyId: 'c1', type: 'receber', description: 'Consultoria TI', clientOrSupplier: 'Ana Costa', dueDate: '10/03/2026', value: 800, status: 'vencido', category: 'Consultoria' },
];

export const cashFlowData = [
  { day: '01', entradas: 450, saidas: 200 },
  { day: '03', entradas: 0, saidas: 1800 },
  { day: '05', entradas: 580, saidas: 0 },
  { day: '08', entradas: 1650, saidas: 199.9 },
  { day: '10', entradas: 350, saidas: 0 },
  { day: '12', entradas: 0, saidas: 350 },
  { day: '15', entradas: 800, saidas: 2500 },
  { day: '18', entradas: 200, saidas: 0 },
  { day: '20', entradas: 0, saidas: 450 },
  { day: '22', entradas: 1200, saidas: 0 },
  { day: '25', entradas: 395, saidas: 300 },
  { day: '27', entradas: 100, saidas: 0 },
];

// ===== Helpers =====

export function formatCurrency(value: number): string {
  return value.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
}

export function getStatusLabel(status: string): string {
  const map: Record<string, string> = {
    aberta: 'Aberta', em_andamento: 'Em andamento', concluida: 'Concluída', cancelada: 'Cancelada',
    em_aberto: 'Em aberto', recebido: 'Recebido', pago: 'Pago', vencido: 'Vencido',
  };
  return map[status] || status;
}

export function getStatusColor(status: string): string {
  const map: Record<string, string> = {
    aberta: 'bg-primary/10 text-primary', em_andamento: 'bg-accent/10 text-accent',
    concluida: 'bg-success/10 text-success', cancelada: 'bg-muted text-muted-foreground',
    em_aberto: 'bg-accent/10 text-accent', recebido: 'bg-success/10 text-success',
    pago: 'bg-success/10 text-success', vencido: 'bg-destructive/10 text-destructive',
  };
  return map[status] || 'bg-muted text-muted-foreground';
}

export function getRoleLabel(role: Role): string {
  const map: Record<Role, string> = {
    proprietario: 'Proprietário',
    socio: 'Sócio',
    gerente: 'Gerente',
    tecnico: 'Técnico',
  };
  return map[role];
}

export function getRoleColor(role: Role): string {
  const map: Record<Role, string> = {
    proprietario: 'bg-primary/10 text-primary',
    socio: 'bg-accent/10 text-accent',
    gerente: 'bg-success/10 text-success',
    tecnico: 'bg-muted text-muted-foreground',
  };
  return map[role];
}

export function getInitials(name: string): string {
  return name.split(' ').map(w => w[0]).join('').slice(0, 2).toUpperCase();
}
