# API

Base local com Docker:

```text
http://localhost:8080/api
```

Base local rodando a API diretamente:

```text
http://localhost:5000/api
```

Swagger:

```text
http://localhost:8080/swagger
```

## Autenticação administrativa JWT

Endpoints de gestão exigem:

```http
Authorization: Bearer seu_jwt
```

### Login

```http
POST /api/auth/login
Content-Type: application/json
```

```json
{
  "email": "master@jardimtaua.local",
  "password": "Master@Taua2026!"
}
```

Retorna `accessToken`, `refreshToken`, expirações e usuário.

### Refresh token

```http
POST /api/auth/refresh
```

```json
{
  "refreshToken": "token_recebido_no_login"
}
```

## Portal público

### Listar tipos de visita

```http
GET /api/visit-types
```

### Consultar disponibilidade

```http
GET /api/availability?visitType=guiada&date=2026-06-25
```

Retorna horários, capacidade, vagas ocupadas e vagas disponíveis.

### Criar agendamento

```http
POST /api/bookings
Content-Type: application/json
```

```json
{
  "visitType": "guiada",
  "visitDate": "2026-06-25",
  "startTime": "14:00",
  "people": 4,
  "visitorName": "Mariana Oliveira",
  "visitorEmail": "mariana@email.com",
  "visitorPhone": "(88) 99999-9999",
  "visitorCity": "Tauá",
  "notes": "Visita em família"
}
```

Para visita escolar, envie:

```json
{
  "visitType": "escolar",
  "visitDate": "2026-06-25",
  "startTime": "09:30",
  "people": 30,
  "visitorName": "E.E. Liceu de Tauá",
  "visitorEmail": "liceu@escola.ce.gov.br",
  "visitorPhone": "(88) 99999-9999",
  "visitorCity": "Tauá",
  "schoolResponsibleName": "Prof. Ana Paula",
  "notes": "Turma do 6º ano"
}
```

Visitas escolares retornam com status `Aguardando liberação`.

Validações aplicadas na API:

- e-mail com formato válido e até 180 caracteres;
- telefone/WhatsApp com DDD, 10 a 13 dígitos e até 40 caracteres;
- nome até 160 caracteres;
- cidade até 120 caracteres;
- responsável escolar até 160 caracteres;
- observações e motivo de recusa até 500 caracteres;
- bloqueio de conteúdo suspeito, como comandos SQL óbvios, comentários SQL e scripts HTML.

A API usa Entity Framework com consultas parametrizadas, reduzindo risco de SQL injection no acesso ao banco. As validações acima existem para rejeitar payloads suspeitos antes da persistência.

Resposta:

```json
{
  "id": "JZT-2506-1234",
  "protocol": "JZT-2506-1234",
  "name": "Mariana Oliveira",
  "type": "Trilha guiada",
  "typeId": "guiada",
  "date": "25/06/2026",
  "time": "14:00",
  "people": 4,
  "status": "Confirmado",
  "requesterIpAddress": "172.20.0.1"
}
```

O campo `requesterIpAddress` é capturado pelo servidor a partir da conexão/proxy e não deve ser enviado pelo frontend.

### Consultar agendamento

```http
GET /api/bookings/JZT-2506-1234
```

## Gestão

### Dashboard

```http
GET /api/admin/dashboard
Authorization: Bearer seu_jwt
```

Retorna:

- totais do mês;
- fluxo mensal;
- perfil de público;
- horários mais procurados;
- insight operacional.

### Listar agendamentos

```http
GET /api/admin/bookings?page=1&pageSize=50&search=Tauá&status=confirmed
```

Status aceitos:

- `confirmed` ou `confirmado`;
- `completed` ou `realizado`;
- `cancelled` ou `cancelado`;
- `no-show` ou `nao compareceu`.

### Atualizar status

```http
PATCH /api/admin/bookings/JZT-2506-1234/status
Authorization: Bearer seu_jwt
Content-Type: application/json
```

```json
{
  "status": "completed"
}
```

Para cancelar:

```json
{
  "status": "cancelled"
}
```

Cancelamentos geram log `booking.cancelled`.

### Aprovar visita escolar

```http
POST /api/admin/bookings/JZT-2506-1234/approve
Authorization: Bearer seu_jwt
```

Ao aprovar, a API tenta enviar e-mail ao solicitante. O resultado é auditado:

- `notification.email_sent` quando SMTP está configurado e o envio ocorre;
- `notification.email_skipped` quando SMTP não foi configurado;
- `notification.email_failed` quando o provedor retorna erro.

### Recusar visita escolar

```http
POST /api/admin/bookings/JZT-2506-1234/reject
Authorization: Bearer seu_jwt
Content-Type: application/json
```

```json
{
  "reason": "Data indisponível para equipe educativa."
}
```

### Logs de auditoria

```http
GET /api/admin/audit-logs?page=1&pageSize=20
Authorization: Bearer seu_jwt
```

### Exportar CSV

```http
GET /api/admin/bookings/export.csv
```

Use também o cabeçalho `Authorization`.

## Códigos de erro

A API retorna `application/problem+json` para erros de domínio e validação.

Exemplo:

```json
{
  "title": "Regra de negócio violada.",
  "status": 400,
  "detail": "Restam 3 vaga(s) para este horário."
}
```
