# Arquitetura DDD

O backend foi organizado para separar regra de negócio, caso de uso, infraestrutura e entrada HTTP. A ideia é manter o sistema simples agora, mas sem prender o futuro backend num “controller gigante”.

## Camadas

| Camada | Projeto | Responsabilidade |
| --- | --- | --- |
| Domain | `backend/src/JardimBotanico.Domain` | Regras centrais: agendamento, contato do visitante, tipos de visita, capacidade e status. |
| Application | `backend/src/JardimBotanico.Application` | Casos de uso: criar agendamento, consultar disponibilidade, listar agenda, mudar status e montar dashboard. |
| Infrastructure | `backend/src/JardimBotanico.Infrastructure` | EF Core, PostgreSQL, repositórios, migrations, seed e serviços técnicos. |
| Api | `backend/src/JardimBotanico.Api` | Endpoints HTTP, Swagger, CORS, JWT Bearer, políticas de autorização e tratamento de erro. |

## Bounded context inicial

O MVP possui três contextos iniciais:

- `Agendamentos`: visitas, horários, capacidades e liberação escolar.
- `Identidade administrativa`: usuários, roles, login JWT e refresh token.
- `Auditoria`: trilha de ações relevantes para gestão e segurança.

Entidades e objetos principais:

- `Booking`: agregado raiz do agendamento.
- `VisitorContact`: objeto de valor com dados de contato.
- `VisitType`: tipo de experiência.
- `VisitTypeDefinition`: capacidade, horários e metadados de cada experiência.
- `BookingStatus`: status operacional do agendamento.

## Regras de domínio já protegidas

- Não agenda data no passado.
- Não agenda horário fora da grade do tipo de visita.
- Não agenda mais pessoas que a capacidade do tipo de visita.
- Não ultrapassa a capacidade ocupada por horário.
- Agendamento cancelado ou marcado como não compareceu não pode ser alterado livremente.
- Protocolo precisa ser único.
- Visita escolar entra como pendente e só vira confirmada após liberação administrativa.
- Senhas são armazenadas com PBKDF2-SHA512.
- Refresh tokens são armazenados apenas como hash.

## Fluxo de criação de agendamento

```mermaid
flowchart LR
  A["Frontend envia dados da visita"] --> B["API /api/bookings"]
  B --> C["Application: BookingService"]
  C --> D["Domain valida tipo, data, horário e capacidade"]
  C --> E["Repository consulta vagas ocupadas"]
  D --> F["Aggregate Booking é criado"]
  F --> G["EF Core salva no PostgreSQL"]
  G --> H["API retorna protocolo"]
```

## Evoluções naturais

Próximos bounded contexts que fazem sentido:

- `EducacaoAmbiental`: escolas, turmas, professores, roteiros e materiais.
- `ConteudoDoJardim`: espécies, recintos, atividades, trilhas e notícias.
- `Atendimento`: mensagens, lembretes por WhatsApp/e-mail e pesquisa de satisfação.
- `Conservacao`: inventário de fauna/flora, ocorrências, monitoramento e relatórios técnicos.
- `GestaoPublica`: metas, indicadores oficiais, exportação PDF e prestação de contas.
