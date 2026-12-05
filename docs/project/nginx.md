# Production integration with the platform Nginx

## Request path and responsibility

Browser (HTTPS) -> platform Nginx (TLS termination) -> Caddy (HTTP) -> .NET or SeaweedFS (HTTP).

Nginx owns DNS-facing HTTPS, certificates, renewal, HTTP-to-HTTPS redirection and access restrictions. Caddy has no TLS listener, certificate mount, automatic certificate issuance or HTTPS redirect in any environment. Database and storage ports remain private. DEV connects directly to Caddy over localhost HTTP.

## Start the gateway

Use a separate deployment directory/machine from DEV to isolate configuration and persistent volumes. Use Docker Compose v2 or later. Create ignored `LOCAL/production.env`:

```dotenv
MEME_BIND=127.0.0.1
MEME_PORT=8080
```

These are also the defaults and suit Nginx running on the same host outside Docker. If Nginx runs on another host or in a container, use a reachable private host interface and the corresponding address in Nginx, restricting access to the gateway to the Nginx source only. A container's own loopback is not the Docker host. Never publish the plain HTTP gateway to clients or the Internet. No MEME_HOST, MEME_HTTPS_PORT or certificate settings are required in any environment.

From the repository root:

```powershell
docker compose --env-file LOCAL/production.env config --quiet
docker compose --env-file LOCAL/production.env run --rm --no-deps caddy caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
docker compose --env-file LOCAL/production.env up -d --build --wait
```

Proceed only after validation succeeds. The first build requires access to image registries and NuGet or previously prepared images. For an existing running installation, recreate only Caddy with the same Compose arguments and `up -d --no-deps --force-recreate caddy`. Retain the env-file argument for all production operations, including backups. Do not remove persistent volumes or existing certificate files simply to change gateway mode.

## Nginx configuration

Use a dedicated HTTPS hostname (not a URL subpath). Point its DNS to Nginx and configure the existing TLS virtual host with the platform's certificate and access policy. Add or adapt this location inside that host; the address is an example for Nginx on the same machine:

```nginx
location / {
    proxy_pass http://127.0.0.1:8080;
    proxy_http_version 1.1;
    proxy_set_header Host $http_host;
    proxy_set_header X-Forwarded-Host $http_host;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header X-Forwarded-For $remote_addr;
    proxy_next_upstream off;
    client_max_body_size 11m;
}
```

- Preserve the original Host including any explicit port: the API checks the Origin authority on writes. Forward the original path, query, method and body unchanged. Do not rewrite image, API or Blazor asset paths.
- The upload limit accommodates the default 10 MiB image plus multipart overhead; adjust it if the application limits change.
- Do not automatically retry writes. Do not configure Nginx to contact Caddy over HTTPS.
- Keep the existing Nginx HTTPS listener, certificate configuration and HTTP-to-HTTPS redirect at the platform edge. Browsers need a secure context for clipboard image copying; HTTPS at Nginx and HTTP on localhost meet this requirement.
- Restrict access at Nginx and at the gateway's network boundary: every user who reaches the application can manage all templates. TLS alone does not authenticate users.
- Nginx overwrites the forwarded headers rather than accepting client-supplied values. Caddy uses its default proxy header handling; the current application does not depend on forwarded scheme or client IP for security decisions. Do not rely on those headers at the backend without a separate trusted-proxy configuration.

Before reloading the platform configuration, the Nginx operator must run `nginx -t` and then use the platform's normal reload procedure. See [Nginx proxy module](https://nginx.org/en/docs/http/ngx_http_proxy_module.html).

## Acceptance checks

1. From the Nginx host, request the Caddy HTTP endpoint at `/health`: expect HTTP 200, with no HTTPS redirect.
2. Verify that the gateway publishes only the configured HTTP host port and is not reachable directly by ordinary clients.
3. From a client, open the Nginx HTTPS hostname without bypassing certificate warnings. Check frontend loading, `/health`, `/api/templates`, existing template-image GET/HEAD and rejection of invalid image routes.
4. Create, edit and delete a temporary template, including an image upload; verify PNG clipboard copying. Check the edge's HTTP-to-HTTPS redirect.
5. Confirm that neither the database, S3 nor filer ports are exposed and that access restrictions apply to every application route.

The exact platform hostname, Nginx-to-Caddy address, firewall rules and Nginx certificate configuration must be supplied by the platform operator. This repository does not deploy or modify Nginx itself.
