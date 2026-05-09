export const CURRENT_VERSION = '1.1.0';

export interface ChangelogEntry {
  version: string;
  releaseDate: string; // 'YYYY-MM-DD'
  title: string;
  highlights: string[];
  improvements?: string[];
}

export const changelog: ChangelogEntry[] = [
  {
    version: '1.1.0',
    releaseDate: '2026-05-09',
    title: 'Pagamentos parcelados e recebimento parcial',
    highlights: [
      'Agora você pode registrar um orçamento com pagamento parcelado em até 12 vezes — o sistema gera as cobranças automaticamente com as datas certas.',
      'Na hora de dar baixa em um recebimento, informe quanto recebeu. Se foi parcial, o saldo vira uma nova cobrança automaticamente.',
      'O resumo financeiro agora mostra só o que vence no mês atual — sem misturar parcelas futuras com o que está pendente hoje.',
    ],
    improvements: [
      'Corrigido: valores com centavos (ex: R$ 387,92) não eram salvos corretamente em Contas a Pagar.',
    ],
  },
  {
    version: '1.0.0',
    releaseDate: '2026-04-28',
    title: 'Lançamento do Operix',
    highlights: [
      'Gestão completa de Ordens de Serviço com histórico de status.',
      'Orçamentos com geração de PDF e conversão em OS.',
      'Financeiro com Contas a Receber e Contas a Pagar.',
      'Controle de clientes com busca de CEP automática.',
      'Multi-empresa: gerencie mais de um negócio com a mesma conta.',
    ],
  },
];
