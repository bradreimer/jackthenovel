# Author guide

How to put the text of *Jack* into the online reader. To run or host the site, see the [developer guide](DEVELOPMENT.md).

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

## Check your chapters

Follow [Preview the site](DEVELOPMENT.md#preview-the-site) to read them on your own computer before anyone else does.

The [Docker setup](DEVELOPMENT.md#host-the-site-with-docker) never includes the `chapters/` folder, so a site hosted that way shows the sample chapter.
