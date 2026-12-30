FROM nginxinc/nginx-unprivileged:stable-alpine

COPY docker/nginx.conf /etc/nginx/conf.d/default.conf

# Copy files by name. Never copy chapters/, which holds private book text.
COPY index.html /srv/books/jackthenovel/
COPY assets/ /srv/books/jackthenovel/assets/

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=3s --start-period=5s \
  CMD wget -q -O /dev/null http://127.0.0.1:8080/books/jackthenovel/ || exit 1
