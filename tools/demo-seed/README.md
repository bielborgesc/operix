# Seed de demonstração

Popula uma instância **vazia** do Operix com uma loja fictícia, a "Oficina Exemplo": uma pequena
assistência técnica que também vende peças e acessórios. Foi com esses dados que se tiraram as imagens de
`docs/screenshots/`. Tudo é inventado: nomes, telefones `(11) 90000-00xx`, e-mails `@example.com` e
CPFs/CNPJs gerados só para ter os dígitos verificadores válidos.

Ele usa só a API pública, como faria uma pessoa usando o app, sem SQL direto. Cria:

- a dona (`marina@example.com`) e um técnico (`rafael@example.com`), que entra na empresa pelo convite;
- 15 clientes, entre pessoas e empresas;
- orçamentos em rascunho, enviados, aprovado e recusado (um com desconto, um parcelado);
- ordens de serviço em todos os status;
- contas a pagar e a receber do mês: pagas, em aberto, uma vencida e uma paga em parte;
- estoque com categorias e produtos com variantes, alguns com estoque baixo;
- um caixa aberto com vendas e uma sangria.

## Rodar

Requer Node 22 ou mais novo, sem dependências. Use uma API apontando para um banco **novo**: o seed falha
se as contas já existirem e não apaga nada.

```bash
DEMO_PASSWORD='<senha com 8+ caracteres e um número>' API_URL=http://localhost:5240 node tools/demo-seed/seed.mjs
```

`DEMO_PASSWORD` vale para as duas contas e não tem valor padrão. `API_URL` usa `http://localhost:5240` se
não for informada.

Uma instância separada, para não misturar com o banco de desenvolvimento:

1. Crie um banco vazio (por exemplo `operix_demo`) no PostgreSQL local. A API aplica as migrations ao subir.
2. Suba a API em outra porta, com a conexão desse banco e o front de demonstração liberado no CORS:

   ```bash
   cd backend
   ConnectionStrings__DefaultConnection='Host=127.0.0.1;Port=5432;Database=operix_demo;Username=<usuario>;Password=<senha>' \
   Cors__Origins__0=http://localhost:5176 App__FrontendUrl=http://localhost:5176 \
   dotnet run --project Operix.API --urls http://localhost:5240
   ```

3. Rode o seed e suba o frontend apontando para essa API:

   ```bash
   cd frontend
   VITE_API_URL=http://localhost:5240 npm run dev -- --port 5176
   ```

4. Abra `http://localhost:5176` (não `127.0.0.1`, por causa do cookie da sessão).

As datas acompanham o dia em que o seed roda: vencimentos e previsões são relativos a hoje.
