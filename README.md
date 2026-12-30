# Jack the Novel

An online reader for *Jack*, a novel by Len Reimer.

<p align="center">
  <a href="assets/jack-book-cover.jpg"><img src="assets/jack-book-cover.jpg" alt="Cover of Jack by Len Reimer. A worn green army cook's apron hangs on a plaster wall. A red thread rises from its pocket, forms an anatomical heart, and ends at a surgical needle." width="320"></a>
</p>

> **Note:** The chapter in `index.html` is placeholder text, not from the book. The book's text is private and isn't included in this repository.

## Features

- Adjustable text size, font, line spacing, and page color
- A red thread that tracks progress and draws small pictures as you scroll
- Calm mode, which turns off all motion
- Automatic bookmarking on each device

## Preview the site

Open `index.html` in a browser. There is no build step.

## Host the site with Docker

The container serves the site at `/books/jackthenovel/`. The image includes only `index.html` and `assets/`, never `chapters/`.

To run it on your computer:

```bash
docker compose up -d --build
```

Then open <http://localhost:8080/books/jackthenovel/>.

### Publish to sample.schnorbit.com

1. Point a DNS `A` record for `sample.schnorbit.com` to your server's public IP address.
2. Clone this repository on the server.
3. Choose the option that fits your server:

   - **Nothing uses ports 80 and 443.** Open both ports in the firewall, and then start the site with Caddy, which sets up HTTPS for you:

     ```bash
     docker compose --profile public up -d --build
     ```

   - **A web server already runs there.** Start only the book with `docker compose up -d --build`. Then forward `/books/jackthenovel` to `http://127.0.0.1:8080`, and keep the full path. For example, in nginx:

     ```nginx
     location /books/jackthenovel {
         proxy_pass http://127.0.0.1:8080;
     }
     ```

4. Open <https://sample.schnorbit.com/books/jackthenovel/>.

To update the site, run `git pull`, and then run the same `docker compose` command again.

## Project layout

| Path | Contents |
| --- | --- |
| `index.html` | The reader: cover, sample chapter, and reading settings |
| `chapters/` | Local copy of the book's text, ignored by Git |
| `assets/` | Artwork for the site |
| `Dockerfile`, `compose.yaml`, `docker/` | Container and web server setup |

Use relative links for images and chapters so that the site works from a subfolder.

## Copyright

*Jack* is copyrighted. This repository doesn't grant permission to copy or share the book.
