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
- Chapter list, chapter links, and Previous and Next buttons

## Preview the site

To see the sample chapter, open `index.html` in a browser. There is no build step.

To see your own chapters, run a local web server, because browsers don't let a page opened from disk load other files:

1. In the project folder, run `python3 -m http.server`.
2. Go to `http://localhost:8000`.

## Add chapters

Save each chapter as a Markdown file in `chapters/`, numbered in reading order: `01.md`, `02.md`, `03.md`. The reader finds them automatically and stops at the first missing number, so don't skip any. If there is no `01.md`, the sample chapter appears.

| To add | Type |
| --- | --- |
| Chapter title | `# Title` on the first line |
| Scene heading | `## Heading` |
| New paragraph | A blank line |
| Italic or bold | `*italic*` or `**bold**` |
| Scene break | `***` on its own line |
| Quotation or letter | `> ` at the start of each line |
| Thread drawing | `[art: ladle]` on its own line |

The drawings are `ladle`, `stitch`, `knot`, `sunrise`, and `heart`. The heart appears automatically at the end of the last chapter.

> **Important:** Git ignores the chapter files, but anyone who can open the published site can read them.

## Project layout

| Path | Contents |
| --- | --- |
| `index.html` | The reader: cover, sample chapter, and reading settings |
| `chapters/` | Local copy of the book's text, ignored by Git |
| `assets/` | Artwork for the site |

Use relative links for images and chapters so that the site works from a subfolder.

## Copyright

*Jack* is copyrighted. This repository doesn't grant permission to copy or share the book.
