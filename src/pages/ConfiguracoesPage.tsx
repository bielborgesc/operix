import PageHeader from '@/components/PageHeader';

export default function ConfiguracoesPage() {
  return (
    <div>
      <PageHeader title="Configurações" subtitle="Personalize seu Operix" />
      <div className="bg-card rounded-lg shadow-sm p-8 text-center">
        <p className="text-muted-foreground">Em breve: configurações de empresa, usuários e integrações.</p>
      </div>
    </div>
  );
}
