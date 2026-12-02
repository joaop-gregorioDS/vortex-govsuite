# Runbook do Homelab — Vortex GovSuite

Guia rápido para operar o **Vortex GovSuite** nesta máquina Ubuntu 26.04 LTS como servidor homelab, separado do ambiente de desenvolvimento.

## 1. Subir a stack de produção (isolada do dev)

```bash
cp deploy/.env.example deploy/.env
# Edite deploy/.env com senhas e chave JWT fortes
docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env up -d --build
```

- A aplicação fica disponível localmente em `http://localhost:8081` (via Caddy).
- O PostgreSQL **não expõe porta no host** (acessível apenas na rede interna do Compose).
- Para subir com monitoramento (Uptime Kuma na porta `3001`):
  ```bash
  docker compose -f deploy/docker-compose.prod.yml --env-file deploy/.env --profile ops up -d
  ```
- Para expor publicamente via o **Cloudflare Tunnel já existente (`cloudflared-tunnel` na rede `tunnel_net`)**:
  - No painel da Cloudflare Zero Trust → *Tunnels* → *Public Hostname*, adicione a rota:
    - **Subdomínio / Domínio:** `labs-pacajus.vortexsoftware.tech`
    - **Service:** `HTTP` → `vortex-gov-caddy:80`
  - O container `vortex-gov-caddy` já está conectado à rede externa `tunnel_net` e à rede interna `vortex-gov-prod_default`.

## 2. Backup diário do PostgreSQL

```bash
mkdir -p ~/backups/vortex-gov
docker exec vortex-gov-prod-postgres-1 pg_dump -U vortex vortex_gov | gzip > ~/backups/vortex-gov/vortex-$(date +%F).sql.gz
```

Sugestão de cron (`crontab -e`) às 03:00 com retenção de 14 dias:
```cron
0 3 * * * docker exec vortex-gov-prod-postgres-1 pg_dump -U vortex vortex_gov | gzip > /home/joaop-developer/backups/vortex-gov/vortex-$(date +\%F).sql.gz && find /home/joaop-developer/backups/vortex-gov -name "*.sql.gz" -mtime +14 -delete
```

## 3. Recomendações de hardening do host Ubuntu
- Conectar a máquina por **cabo Ethernet** (evitar Wi-Fi em servidor).
- Desativar suspensão automática: `sudo systemctl mask sleep.target suspend.target hibernate.target hybrid-sleep.target`.
- Habilitar firewall (`sudo ufw default deny incoming && sudo ufw allow ssh && sudo ufw enable`).
- Manter atualizações de segurança automáticas (`unattended-upgrades`).
