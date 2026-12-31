#!/bin/sh
# Publica https://govsuite.vortexsoftware.tech (Nginx + certificado). Rodar com sudo, depois de criar o registro DNS.
set -e
SITE=govsuite.vortexsoftware.tech
if [ -e /etc/nginx/sites-available/$SITE ]; then echo "Ja existe: /etc/nginx/sites-available/$SITE"; else
cat > /etc/nginx/sites-available/$SITE <<'CONF'
server {
    listen 80;
    listen [::]:80;
    server_name govsuite.vortexsoftware.tech;
    server_tokens off;
    client_max_body_size 2m;

    location / {
        proxy_pass http://127.0.0.1:8098;
        proxy_http_version 1.1;
        proxy_set_header Host $host;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $remote_addr;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}
CONF
fi
ln -sf /etc/nginx/sites-available/$SITE /etc/nginx/sites-enabled/$SITE
nginx -t
systemctl reload nginx
certbot --nginx -d $SITE --redirect
