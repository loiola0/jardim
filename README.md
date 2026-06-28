# Jardim Zoobotânico da Caatinga · Tauá

MVP full-stack para agendamento de visitas, portal público e painel de gestão com métricas para o Jardim Zoobotânico da Caatinga, em Tauá.

O frontend foi feito em React/Vite. O backend foi adicionado em C#/.NET 8 com organização DDD, PostgreSQL, migrations, seed inicial, Swagger e Docker Compose para subir em VPS.

## Stack

- Frontend: React, Vite, Recharts e CSS responsivo.
- Backend: ASP.NET Core Minimal APIs em .NET 8.
- Arquitetura: DDD em camadas `Domain`, `Application`, `Infrastructure` e `Api`.
- Banco: PostgreSQL 16.
- Segurança: JWT Bearer, refresh token com hash no banco, roles administrativas e auditoria.
- Validações: e-mail, telefone, limites de campos, rejeição de payloads suspeitos e consultas parametrizadas via EF.
- Notificações: envio SMTP configurável após liberação de visita escolar.
- Deploy: Docker Compose com `frontend`, `api` e `db`.
- Documentação da API: Swagger em `/swagger`.

## Rodar tudo com Docker

Crie o arquivo de ambiente:

```bash
cp .env.example .env
```

Edite as senhas/chaves em `.env` e suba:

```bash
docker compose up -d --build
```

Acesse:

- Portal: http://localhost:8080
- Swagger: http://localhost:8080/swagger
- Healthcheck: http://localhost:8080/healthz

O banco é migrado automaticamente na subida da API e recebe uma carga inicial de agendamentos de demonstração.

## Acesso administrativo

Contas seedadas para demo local:

- Master: `master@jardimtaua.local` / `Master@Taua2026!`
- Admin de visitas: `visitas@jardimtaua.local` / `Visitas@Taua2026!`

Troque essas credenciais no `.env` antes de publicar.

Perfis:

- `MasterAdmin`: acesso total administrativo.
- `VisitApprover`: acesso operacional para liberar/recusar visitas escolares.

Somente visitas escolares entram como `Aguardando liberação`. Demais visitas são confirmadas automaticamente.

O painel administrativo inclui calendário mensal de agendamentos, cancelamento administrativo com log, IP da solicitação e auditoria de envio de e-mail.

## Rodar em desenvolvimento

Suba somente o banco:

```bash
docker compose up -d db
```

Rode a API:

```bash
dotnet run --project backend/src/JardimBotanico.Api/JardimBotanico.Api.csproj --urls http://localhost:5000
```

Rode o frontend:

```bash
npm install
npm run dev
```

Se quiser conectar o Vite à API local, crie um `.env` com:

```env
VITE_API_BASE_URL=http://localhost:5000/api
VITE_ADMIN_KEY=dev-admin-key
```

Quando a API não estiver disponível, o frontend mantém o modo demo usando `localStorage`.

## Documentação

- [Arquitetura DDD](docs/ARCHITECTURE.md)
- [Contrato da API](docs/API.md)
- [Banco de dados](docs/DATABASE.md)
- [Deploy em VPS](docs/DEPLOY_VPS.md)

## Observação importante de segurança

O MVP agora usa JWT e refresh token. Para produção real, configure `JWT_SECRET`, senhas fortes, HTTPS obrigatório, backup e rotação de credenciais.
