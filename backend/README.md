# Operix API

ASP.NET (net10.0) com Clean Architecture: `Operix.Domain` (regras), `Operix.Application` (casos de uso),
`Operix.Infrastructure` (EF Core/PostgreSQL, e-mail, JWT) e `Operix.API` (HTTP).

## Rodar no localhost

Nenhum segredo fica no repositório. Em Development a API gera um segredo JWT aleatório a cada execução
(os logins caem quando ela reinicia). Configure a conexão com user-secrets ou variável de ambiente:

```bash
cd backend
dotnet user-secrets --project Operix.API set "ConnectionStrings:DefaultConnection" "Host=127.0.0.1;Port=5432;Database=operix;Username=<usuario>;Password=<senha>"
dotnet run --project Operix.API
```

Abra o frontend em `http://localhost:<porta>`, não em `http://127.0.0.1:<porta>`. O refresh token vai num
cookie `HttpOnly`, `Secure` e `SameSite=Strict` da API (`http://localhost:5239`): visto de `127.0.0.1`, o
pedido para `localhost` é de outro site, o navegador não manda o cookie e a sessão cai a cada recarga. O
`Secure` não atrapalha no dev porque o navegador trata `localhost` como origem segura.

A API aplica as migrations ao subir. Em Development os links de e-mail (redefinição de senha e convite)
aparecem no log em nível Debug, apontando para `App:FrontendUrl` (`http://localhost:5173`).

Fora de Development a API não sobe sem:

| Configuração | Variável de ambiente |
| --- | --- |
| Conexão com o banco | `ConnectionStrings__DefaultConnection` |
| Segredo JWT aleatório com 32 bytes ou mais (`openssl rand -base64 48`); texto de exemplo é recusado | `Jwt__Secret` |
| URL do frontend | `App__FrontendUrl` |
| Hosts aceitos (sem `*`), separados por `;` | `AllowedHosts` |

Atrás de proxy (obrigatório em produção):

| Configuração | Variável de ambiente |
| --- | --- |
| IPs ou redes (CIDR) de quem fala direto com a API, para ler `X-Forwarded-For` e `X-Forwarded-Proto` | `App__KnownProxies__0`, `App__KnownProxies__1`... |

Sem isso a API vê o IP do proxy em todos os pedidos (o limite de tentativas vira um só para todo mundo) e
acha que a conexão foi `http`. No `docker-compose.yml` de exemplo quem fala com a API é o nginx do
frontend, e a API confia na rede do compose (`OPERIX_NETWORK_SUBNET`). O proxy HTTPS que fica na frente
do nginx vai em `TRUSTED_PROXY` (no `.env`): o nginx só aceita dele o IP do cliente e o `https`.

HSTS: fora de Development a API manda `Strict-Transport-Security` quando o pedido chegou por HTTPS
(direto ou avisado pelo proxy confiável). As páginas do app recebem o HSTS do nginx do frontend, nas
mesmas condições, ou do próprio proxy HTTPS.

Opcionais:

| Configuração | Variável de ambiente |
| --- | --- |
| Tentativas por minuto por IP nas rotas de autenticação (padrão 10) | `RateLimiting__AuthRequestsPerMinute` |
| Senhas erradas por e-mail na janela (padrão 10) | `RateLimiting__FailedLoginsPerEmail` |
| Pedidos de redefinição de senha por e-mail na janela (padrão 3) | `RateLimiting__PasswordResetsPerEmail` |
| Janela dos limites por e-mail, em minutos (padrão 15) | `RateLimiting__EmailWindowMinutes` |

Os limites por e-mail ficam em memória: valem por instância da API.

## Testes

```bash
dotnet test
```

Os testes de integração sobem a API de verdade contra um PostgreSQL. Eles só rodam com a variável
`OPERIX_TEST_CONNECTION` apontando para um banco cujo nome termina em `_test` (ele é apagado e recriado a
cada execução). Sem a variável, eles aparecem como ignorados.

```bash
OPERIX_TEST_CONNECTION="Host=127.0.0.1;Port=5432;Database=operix_test;Username=<usuario>;Password=<senha>" dotnet test
```

## Migrations

```bash
dotnet ef migrations add <Nome> --project Operix.Infrastructure --startup-project Operix.API
```

Nunca edite uma migration já aplicada; crie outra.
