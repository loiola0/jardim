# Banco de dados

Banco usado: PostgreSQL 16.

Schema principal:

```text
jardim
```

Tabela principal:

```text
jardim.bookings
```

Tabelas de segurança e auditoria:

```text
jardim.users
jardim.refresh_tokens
jardim.audit_logs
```

## Modelo inicial

| Coluna | Tipo | Descrição |
| --- | --- | --- |
| `id` | `uuid` | Identificador interno. |
| `protocol` | `varchar(24)` | Protocolo público, único. |
| `visitor_name` | `varchar(160)` | Nome do visitante ou instituição. |
| `visitor_email` | `varchar(180)` | E-mail de confirmação. |
| `visitor_phone` | `varchar(40)` | WhatsApp/telefone. |
| `visitor_city` | `varchar(120)` | Cidade informada. |
| `visit_type` | `varchar(40)` | Tipo de visita. |
| `visit_date` | `date` | Data da visita. |
| `start_time` | `time` | Horário de chegada. |
| `people` | `integer` | Quantidade de visitantes. |
| `status` | `varchar(30)` | Status operacional. |
| `approval_status` | `varchar(30)` | Liberação escolar: não exige, pendente, liberado ou recusado. |
| `school_responsible_name` | `varchar(160)` | Responsável informado pela escola. |
| `students_count` | `integer` | Quantidade de alunos em visita escolar. |
| `requester_ip_address` | `varchar(80)` | IP capturado pelo servidor no momento da solicitação pública. |
| `approved_at_utc` | `timestamp with time zone` | Data de liberação. |
| `approved_by_user_id` | `uuid` | Administrador que liberou. |
| `rejected_at_utc` | `timestamp with time zone` | Data de recusa. |
| `rejected_by_user_id` | `uuid` | Administrador que recusou. |
| `rejection_reason` | `varchar(500)` | Motivo de recusa. |
| `notes` | `varchar(500)` | Observações opcionais. |
| `created_at_utc` | `timestamp with time zone` | Data de criação. |
| `updated_at_utc` | `timestamp with time zone` | Última alteração. |
| `checked_in_at_utc` | `timestamp with time zone` | Check-in/realização. |
| `cancelled_at_utc` | `timestamp with time zone` | Cancelamento. |

Índices:

- `ux_bookings_protocol`: garante protocolo único.
- `ix_bookings_slot`: acelera consulta de ocupação por tipo/data/horário.
- `ix_bookings_status`: acelera filtros administrativos.
- `ix_bookings_approval_status`: acelera fila de liberação escolar.

## Usuários e tokens

`jardim.users` guarda administradores com senha em hash PBKDF2-SHA512.

`jardim.refresh_tokens` guarda apenas o hash SHA-256 do refresh token, nunca o token puro.

`jardim.audit_logs` registra ações importantes como login, criação de solicitação, aprovação, recusa, check-in, cancelamento, logout e resultado de e-mail.

Ações principais:

- `booking.created`
- `booking.school_requested`
- `booking.school_approved`
- `booking.school_rejected`
- `booking.completed`
- `booking.cancelled`
- `notification.email_sent`
- `notification.email_skipped`
- `notification.email_failed`

## Migrations

A API executa migrations na inicialização quando:

```env
Database__ApplyMigrationsOnStartup=true
```

No Docker Compose isso já vem habilitado.

Para criar novas migrations no futuro:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add NomeDaMigration \
  --project backend/src/JardimBotanico.Infrastructure \
  --startup-project backend/src/JardimBotanico.Api \
  --output-dir Persistence/Migrations
```

Depois:

```bash
dotnet ef database update \
  --project backend/src/JardimBotanico.Infrastructure \
  --startup-project backend/src/JardimBotanico.Api
```

## Backup

Gerar backup no VPS:

```bash
docker exec -t jardim-taua-db pg_dump -U jardim -d jardim_taua > backup-jardim-taua.sql
```

Restaurar:

```bash
docker exec -i jardim-taua-db psql -U jardim -d jardim_taua < backup-jardim-taua.sql
```

Sugestão: automatizar backup diário com `cron` e armazenar cópia fora do VPS.

## Variáveis principais

```env
POSTGRES_DB=jardim_taua
POSTGRES_USER=jardim
POSTGRES_PASSWORD=troque-esta-senha
JWT_SECRET=troque-por-uma-chave-com-mais-de-32-caracteres
MASTER_ADMIN_PASSWORD=troque-a-senha-master
VISIT_APPROVER_PASSWORD=troque-a-senha-do-aprovador
```
