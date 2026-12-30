# Developer guide

How to run, host, and change the online reader for *Jack*. To add the book's text, see the [author guide](AUTHOR.md).

The reader is a single page, `index.html`. The chapter in it is placeholder text. The book's text is private and isn't included in this repository.

## Preview the site

To see the sample chapter, open `index.html` in a browser. There is no build step.

To see [your own chapters](AUTHOR.md#add-chapters), run a local web server, because browsers don't let a page opened from disk load other files:

1. In the project folder, run `python3 -m http.server`.
2. Go to `http://localhost:8000`.

## Host the site with Docker

The image includes only `index.html` and `assets/`, never `chapters/`.

The site joins a shared Docker network named `tunnel`, which Compose expects to exist already. Create it once on each machine, even if you don't use Cloudflare Tunnel:

```bash
docker network inspect tunnel >/dev/null 2>&1 || docker network create tunnel
```

To start the site:

```bash
docker compose up -d --build
```

The container doesn't publish a port on the host, so you can't open it at a `localhost` address. Only containers on its Docker networks can reach it, at `http://jackthenovel:8080`. To view the site on your computer, see [Preview the site](#preview-the-site).

### Publish to jack.schnorbit.com

This address is temporary. The site sends a `noindex` header, which asks search engines not to list it. Remove `X-Robots-Tag` from `docker/nginx.conf` when the book moves to its permanent address.

1. Point a DNS `A` record for `jack.schnorbit.com` to your server's public IP address. Skip this step if you use Cloudflare Tunnel.
2. Clone this repository on the server, and create the `tunnel` network as shown above.
3. Choose the option that fits your server:

   - **Nothing uses ports 80 and 443.** Open both ports in the firewall, and then start the site with Caddy, which sets up HTTPS for you:

     ```bash
     docker compose --profile public up -d --build
     ```

   - **Cloudflare Tunnel runs there in Docker.** Follow [Use Cloudflare Tunnel](#use-cloudflare-tunnel).

4. Open <https://jack.schnorbit.com/>.

To update the site, run `git pull`, and then run the same `docker compose` command again.

### Use Cloudflare Tunnel

These steps assume that you already have a `cloudflared` container running. It reaches the site over the `tunnel` network, not through a port published on the host, so the server needs no open ports.

1. Start the site:

   ```bash
   docker compose up -d --build
   ```

2. Check that both `jackthenovel` and your `cloudflared` container are on the network:

   ```bash
   docker network inspect tunnel --format '{{range .Containers}}{{println .Name}}{{end}}'
   ```

   If `cloudflared` is missing, add `tunnel` as an external network in its own Compose file, or pass `--network tunnel` to `docker run`. To connect it without recreating it, run `docker network connect tunnel <cloudflared-container>`. That connection is lost if the container is recreated.

3. In the Cloudflare dashboard, open your tunnel and add a public hostname (also called a published application). Choose your hostname, and set the service to `http://jackthenovel:8080`.

   Don't use `localhost:8080`. Inside the `cloudflared` container, `localhost` means that container, not the server. The `8080` here is the site's port inside its container.

If you manage the tunnel with a local `config.yml`, add the same hostname and service under `ingress` instead, above the catch-all rule.

## Reading statistics

The `jackstats` service counts readers and shows the totals on a private page for the author and publisher. It starts with the site.

### Give someone access

Nobody can sign in until you add them.

1. On the server, run this command, and replace `len` with the person's name:

   ```bash
   docker compose exec jackstats dotnet stats.dll add-user len
   ```

2. Enter a password of at least 12 characters.
3. Send them the address, <https://jack.schnorbit.com/backstage/>, and share the password separately. Nothing on the site links to this page.

To change a password, run the same command again. To remove access, use `remove-user` instead of `add-user`. To see who has access, use `list-users`. Changing a password or removing someone also signs them out everywhere.

After 10 wrong passwords, a name is locked for 15 minutes.

### What is counted

Each value shows a total and this month.

| Value | Meaning |
| --- | --- |
| Unique readers | Browsers that opened the site. One person with two devices counts twice. |
| Active time | Time with the page in view. It pauses after two minutes without scrolling, typing, or touching. |
| Reached the end of the book | Readers who got to the end of the last chapter, counted once each |
| Chapters completed | Each reader's first time at the end of each chapter |

The sample chapter counts toward readers and active time, but not toward chapters completed or the end of the book.

The service stores a random ID for each browser. It doesn't store names, IP addresses, or anything else about the device. The counts come from readers' browsers, so treat them as good estimates, not audited figures.

Months follow UTC. To use another time zone, add a line such as `STATS_TZ=America/Toronto` to a `.env` file beside `compose.yaml`, and then start the site again.

### Back up the statistics

Everything is in the `stats_data` Docker volume. `docker compose down -v` deletes it. To save a copy as `stats-backup.db`:

```bash
docker compose exec jackstats dotnet stats.dll backup
docker compose cp jackstats:/data/backup.db stats-backup.db
```

### Change the service

The service is an ASP.NET Core app in `stats/app`, with a SQLite database. To test it, install the .NET 10 SDK, and then run:

```bash
dotnet test stats/tests
```

## Project layout

| Path | Contents |
| --- | --- |
| `index.html` | The reader: cover, sample chapter, and reading settings |
| `chapters/` | Local copy of the book's text, ignored by Git |
| `assets/` | Artwork for the site |
| `stats/` | Reading statistics service (ASP.NET Core), its private page, and its tests |
| `docs/` | These guides and the README screenshots |
| `Dockerfile`, `compose.yaml`, `docker/` | Container and web server setup |

Use relative links for images and chapters so that the site works from a subfolder.
