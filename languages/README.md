# Translate AI Stackprint

Each language is one file here: `th.json`, `fr-CA.json`, or `th.formal.json` for a second wording of the same language. What is not translated shows in English, so a small file is a fine start.

## The easy way: in the app
1. Settings › Language › **Save a copy…** on English, choose your language, then **Save and edit**. To improve a language that is here, **Download** it and use **Save a copy…** on its row, with the newest version of the app: an older one leaves out texts it does not know.
2. Write the texts. They are saved as you type; pick the language in the list to see it on screen.
3. **Export…** gives a file with the right name.
4. Add your name to it, as you want to be credited in the app (your GitHub name is fine), after `englishName`: `"authors": ["Your Name"],`
5. Open a pull request with that file in `languages/`, and nothing else.

## Rules for the texts
- **Words in braces** such as `{count}` or `{name}` stay as they are: the app puts a value there. Move them where your language needs them.
- **Plurals:** a text with a number has the forms your language needs (`one`, `few`, `many`, `other`). A form that stands for only one number may leave out `{count}` ("a day").
- **Texts marked Safety** ask before something is sent, changed or deleted. Say exactly what the English says, no softer and no shorter.
- **Do not translate** names of apps and tools (Claude Code, Codex), commands, file names and paths, or setting names shown as code.
- **Short:** most texts are buttons, column heads and labels. Use the word people know from other programs.
- **No links, markup or notes** in a text.
- **Thai, Lao, Khmer, Burmese:** put a zero-width space between words, so a line does not end inside one. In the app paste the character itself (U+200B); in the file it can be written `\u200B`.
- Leave out what you do not translate, rather than copying the English.

## What happens to a pull request
A check runs and writes a report: what to fix, the Safety texts first, then every other change beside its English. The owner reads it and merges by hand; for a language the owner does not read, a second speaker is asked to look first.

Do not change `index.json`: it is written after the merge.

Right-to-left languages (Arabic, Hebrew) need work in the app first and are not accepted yet. A language the check says is not supported needs its plural rule in the app: open an issue.
