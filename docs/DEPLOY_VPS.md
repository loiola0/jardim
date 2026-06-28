# Deploy em VPS

Este guia assume uma VPS Linux com Docker e Docker Compose instalados.

## 1. Preparar servidor

Exemplo em Ubuntu/Debian:

```bash
sudo apt update
sudo apt install -y ca-certificates curl git ufw
```

Instale Docker seguindo a documentação oficial da distribuição ou use o pacote já disponível no painel da VPS.

Libere portas básicas:

```bash
sudo ufw allow OpenSSH
sudo ufw allow 80
sudo ufw allow 443
sudo ufw enable
```

## 2. Enviar projeto

No servidor:

```bash
git clone <url-do-repositorio> jardim-taua
cd jardim-taua
cp .env.example .env
```

Edite:

```bash
nano .env
```

Troque principalmente:

```env
POSTGRES_PASSWORD=uma-senha-forte
JWT_SECRET=uma-chave-jwt-com-mais-de-32-caracteres
MASTER_ADMIN_PASSWORD=uma-senha-master-forte
VISIT_APPROVER_PASSWORD=uma-senha-aprovador-forte
FRONTEND_PORT=8080
```

Para envio de e-mail após liberação de visita escolar, configure SMTP:

```env
SMTP_HOST=smtp.seuprovedor.com
SMTP_PORT=587
SMTP_ENABLE_SSL=true
SMTP_USERNAME=usuario-smtp
SMTP_PASSWORD=senha-smtp
SMTP_FROM_EMAIL=nao-responda@seudominio.com.br
SMTP_FROM_NAME=Jardim Zoobotânico da Caatinga
```

Se `SMTP_HOST` ficar vazio, a aprovação continua funcionando, mas o envio é registrado como `notification.email_skipped` nos logs de auditoria.

## 3. Subir aplicação

```bash
docker compose up -d --build
```

Ver logs:

```bash
docker compose logs -f api
docker compose logs -f frontend
```

Ver status:

```bash
docker compose ps
```

## 4. Acessar

Sem domínio:

```text
http://IP-DA-VPS:8080
```

Swagger:

```text
http://IP-DA-VPS:8080/swagger
```

## 5. Usar domínio com HTTPS

Recomendação: usar Caddy, Nginx Proxy Manager ou Nginx com Certbot na VPS.

Se for usar proxy reverso local, deixe o container exposto só no localhost:

```env
FRONTEND_PORT=127.0.0.1:8080
```

Exemplo de Caddyfile:

```caddy
jardim.seudominio.com {
  reverse_proxy 127.0.0.1:8080
}
```

Depois:

```bash
docker compose up -d
```

O Caddy cuida do certificado TLS automaticamente.

## 6. Atualizar versão

```bash
git pull
docker compose up -d --build
docker image prune -f
```

## 7. Backup rápido

```bash
docker exec -t jardim-taua-db pg_dump -U jardim -d jardim_taua > backup-jardim-taua.sql
```

## 8. Checklist antes de produção real

- Trocar `POSTGRES_PASSWORD`.
- Trocar `JWT_SECRET`.
- Trocar senhas seedadas de `MASTER_ADMIN_PASSWORD` e `VISIT_APPROVER_PASSWORD`.
- Usar HTTPS.
- Fazer backup automático.
- Configurar SMTP para envio real de confirmações escolares.
- Manter JWT somente em HTTPS.
- Não expor a API diretamente para a internet sem autenticação adequada.
- Revisar LGPD: finalidade dos dados, retenção, exportação e exclusão.
