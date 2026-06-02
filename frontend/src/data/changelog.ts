export const CURRENT_VERSION = '1.2.1';

export interface ChangelogEntry {
  version: string;
  releaseDate: string; // 'YYYY-MM-DD'
  title: string;
  highlights: string[];
  improvements?: string[];
}

export const changelog: ChangelogEntry[] = [
  {
    version: '1.2.1',
    releaseDate: '2026-06-02',
    title: 'Correções em orçamentos e cadastro de clientes',
    highlights: [],
    improvements: [
      'Corrigido: ao converter um orçamento aprovado em OS, o desconto (fixo ou percentual) agora é aplicado corretamente no valor total da OS.',
      'Corrigido: valores com vírgula decimal (ex: R$ 150,50) não eram parseados corretamente no cálculo de descontos do orçamento.',
      'Corrigido: o cadastro rápido de cliente pela tela de orçamentos falhava por exigir telefone — o campo agora é opcional.',
    ],
  },
  {
    version: '1.2.0',
    releaseDate: '2026-05-11',
    title: 'Filtros por mês e melhorias no financeiro',
    highlights: [
      'Filtre o Dashboard, as Ordens de Serviço e o Financeiro por mês usando as setas — navegue entre meses com um clique.',
      'A condição de pagamento (à vista ou parcelado) agora aparece logo no início do orçamento, sem precisar rolar a tela.',
    ],
    improvements: [
      'Corrigido: o Dashboard e os cards do Financeiro contavam duas vezes o valor de pagamentos parciais.',
      'Corrigido: lançamentos com status "Parcialmente pago" não mostravam mais o botão de receber, evitando confusão.',
      'Corrigido: o total "Em aberto" agora exclui entradas parcialmente pagas, já que o saldo restante aparece como uma nova cobrança.',
    ],
  },
  {
    version: '1.1.0',
    releaseDate: '2026-05-09',
    title: 'Pagamentos parcelados e recebimento parcial',
    highlights: [
      'Registre orçamentos com pagamento parcelado em até 12 vezes — as cobranças são geradas automaticamente com as datas certas.',
      'Ao dar baixa em um recebimento, informe quanto recebeu. Se for parcial, o saldo vira uma nova cobrança automaticamente.',
      'O resumo financeiro agora mostra só o que vence no mês — sem misturar parcelas futuras com o que está pendente hoje.',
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
