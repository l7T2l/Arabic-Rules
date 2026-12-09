# Measurements of a real browser

When a rule for editing Arabic or mixed text had to be decided (what a double-click selects, where the caret
goes after End on a wrapped line, what one press of Delete removes), the question asked was always
"what does a text box in Chrome on Windows do?". The answer was not guessed and not taken from documentation:
it was measured on the real browser. This folder holds those measurements.

They are useful on their own. If you write a text box, they tell you what users of Windows browsers are used to.

- [`raw/`](raw/) holds the 22 tables as the measuring scripts wrote them. Before publishing, a few rows were
  removed, the line that names the browser was shortened to its version, and a few words that pointed to the
  developer's own notes were cut. No measured value was changed.
- This page explains how they were made, how to read them, and what they show.
- The last section says where the rules in this repository give the same answer as the browser and where
  they do not. Every line of that section was checked by running the code.

## How the measurements were made

- The browser: Google Chrome on Windows, versions 156, 157 and 158. The exact version is the first line of every file.
- Chrome ran headless and was driven through its DevTools protocol. The actions under test (presses, clicks,
  keys) were sent as real input events, so the browser's own editing code answered them. Where a row needed a
  starting caret position or a starting selection, the script set it.
- The page held a `<textarea>` (in a few tables also an `<input>`), with `dir="rtl"` or `dir="ltr"`.
- After each action the script read back the selection (its two ends), the scroll position, and the position
  of every character on screen. In the tables about where the caret is drawn, the caret was made red and its
  x position was read from a screenshot.
- Most tables reset the box before every row. Where a table records a series of actions on the same box
  (for example several Shift+clicks after one double-click in file 01), the rows follow each other in the file.
- One sanity row is repeated in the later tables: Ctrl+Right from 0 in `abc def ghi` lands on 4. That is the
  Windows convention (the caret stops at the start of the next word), and it confirms the browser was using
  its Windows editing behaviour.

## How to read a row

| Notation | Meaning |
|---|---|
| `dir=rtl`, `dir=ltr` | Direction of the text box. |
| index, offset | A position in the text, counted in UTF-16 code units from 0. Position 0 is before the first character. |
| `a=12 f=16` | The selection after the action: `a` is the anchor (the end that stays), `f` is the focus (the end that moves). |
| `[s,e)` | A range of text from index `s` up to, not including, index `e`. |
| `text="..."` | The selected text, or the text of the box, as the row says. |
| `ta`, `inp` | The element: `<textarea>` or `<input>`. |
| `pN:-K[s,e)cM` (files 13 to 15) | The caret was put at index N, the key was pressed once, K code units were removed, they were the range `[s,e)`, and the caret ended at index M. |
| "hangs" (files 05 to 11) | The space at which a line was wrapped stays at the end of the upper line, even past the edge of the box. |
| "upstream", "downstream" | The same index can be drawn in two places when it sits at a wrap: at the end of the upper line (upstream) or at the start of the lower line (downstream). |
| "left-to-right index order" | The indices of the characters of a line in the order they appear on screen from left to right. |

Arabic strings in the tables are in typing order. Where a table shows what was drawn, it says so.

## The files

| File | What was measured |
|---|---|
| `01` | Double-click on a word, then Shift+click before, inside and after it; a press outside the text. |
| `02` | A press above the first line, below the last line, and beside a line (in the padding of the box). |
| `03` | Triple-click, then Shift+click in the same and in other paragraphs; the space key over a selection. |
| `04` | Shift+click after a double-click, aimed at every boundary around the word. |
| `05` to `11` | Home and End on a wrapped line, and clicks at the two ends of that line: plain English, Arabic with Latin words, numbers, a digit just before the wrap, Arabic-Indic digits, two spaces at the wrap. Both box directions. |
| `12` | Arrow keys, Page Up, Ctrl+Home and the scroll position; Shift+click and dragging beside and outside the text. |
| `13` to `15` | Delete and Backspace at every caret position of words that carry marks, joiners, control characters and format characters. |
| `16` | Parts A to I: Ctrl+arrows, Ctrl+Backspace and Ctrl+Delete, Up and Down and Ctrl+Up and Ctrl+Down, a symbol followed by U+FE0F, keycaps, letters around ZWJ and ZWNJ, the order a mixed line is drawn in (including the hidden direction controls), double-click on every letter, a press at fractions of a letter's width, a box with more lines than it shows. |
| `17` | Parts J to M: double-click at fractions of a letter's width, how the view follows the caret, automatic scrolling while the button is held outside the box (read on every frame), Ctrl+arrows on words that end with a mark, on digits with separators and on emoji. |
| `18` | Parts N and O: undo and redo, a word with marks and a lam-alef pair. |
| `19`, `20` | Parts P to S: a box that grows with its text inside an outer scrolling panel. |
| `21` | Parts E1 to E11: where the caret is drawn at the edges of a run of the opposite direction, a heart with U+FE0F, numbers with Arabic separators, bracket pairs outside ASCII, `dir="auto"`, arrow keys when there is a selection, undo and the view, dragging far outside the box, six spaces at the wrap, the wheel while the button is held. |
| `22` | Parts E1B and E8B: the caret's x for every offset on lines with brackets and several runs; undo, redo and the view. |

## What the browser does

The points below are a reading of the tables. When a point matters to you, open the file and check the rows.

### The order a mixed line is drawn in (files 16 part F, 21 part E4, 22)

- An Arabic word next to a number, a Latin word inside an Arabic sentence and the other common mixes are ordered
  as the Unicode Bidirectional Algorithm says.
- Brackets that form a pair take the direction of what they enclose or of the paragraph, as rule N0 of that
  algorithm says. Pairs outside ASCII, such as U+2985 with U+2986 and U+300C with U+300D, behave like `(` and `)`.
- A bracket that has no partner is an ordinary neutral character. In `lol :) مرحبا :( شكرا` inside a
  left-to-right box, `lol :)` is drawn first and everything from the first Arabic word to the last is one
  right-to-left run, the ` :( ` included (indices from left to right: 0 to 6, then 19 down to 7).
- The hidden direction controls all take effect: embeddings (RLE, LRE), overrides (RLO, LRO), isolates
  (LRI, RLI, FSI), and the marks LRM, RLM and ALM. An isolate that is opened at the very start and never
  closed lasts until the end of the paragraph.
- With `dir="auto"` the direction comes from the first strong character. Digits are not strong:
  digits followed by Arabic give a right-to-left box. The content of an isolate at the start was not skipped
  when the direction was decided (file 21 part E5).

### Double-click, triple-click, Shift+click (files 01, 03, 04, 16 part G, 17 part J, 21 parts E2 and E3)

- A double-click selects the word and the space after it. At the end of the text there is nothing to add.
- The press is resolved to a caret position first. A press on the second half of the last letter of a word
  resolves to the end of the word, and the double-click then selects what follows (the space), not the word.
- An apostrophe inside a word keeps it one word (`don't`, also with the curly apostrophe U+2019). A number keeps
  its separators: `3.14`, `1,000`, and with the Arabic separators U+066B and U+066C.
- `U.S.A` and `www.example.com` break at every dot. `a_b` is one word. `x-y` breaks at the hyphen. `12:30`
  breaks at the colon.
- A punctuation mark is a word of its own. A double-click on an Arabic comma selects the comma and the space after it.
- A triple-click selects the paragraph with its line break.
- Shift+click after a double-click or a triple-click extends the selection from the unit that was selected:
  the unit stays selected, whichever side the click is on.

### Arrow keys with Ctrl, and deleting a word (files 16 parts A and B, 17 part M)

- Ctrl+Right in a left-to-right box and Ctrl+Left in a right-to-left box move forward in the text, whatever
  the language of the text is. The box direction decides, not the text.
- Going forward the caret stops at the start of each word and each punctuation mark; going backward the same.
  In `hello, world. ok` the forward stops are 5 7 12 14 16 and the backward stops are 14 12 7 5 0.
- Going forward there is no stop before a punctuation mark when the word before it ends with a combining
  mark (going backward that stop exists). Emoji do not make a forward stop of their own.
- Ctrl+Backspace removes from the previous word stop to the caret. Ctrl+Delete removes from the caret to the
  next word stop, and that includes the spaces after the word. A line break is removed alone.

### Up, Down, Ctrl+Up, Ctrl+Down (file 16 part C)

- Ctrl+Down goes to the first line of the next paragraph at the same x; from the last paragraph it goes to the
  end of the text. Ctrl+Up goes to the last line of the previous paragraph at the same x; from the first
  paragraph it goes to the start of the text. With Shift the selection is extended to the same place.

### Units for Delete, Backspace and the arrows (files 13 to 15, 16 parts D and E, 18 part O, 21 part E2)

- Delete removes a letter together with all the marks on it. Backspace removes one mark at a time, the last
  mark first, and then the letter.
- The arrows stop once per letter with its marks, not between a letter and its marks.
- A symbol followed by the variation selector U+FE0F (a heart, a smiling face) is one unit for Delete,
  for Backspace and for the arrows. A keycap sequence is one unit too.
- ZWJ between two Arabic letters draws them joined, ZWNJ draws them apart. The arrows skip the joiner.
  Delete before the letter removes the letter and the joiner. Backspace after the joiner removes the joiner alone.

### A press near the edge of a run of the opposite direction (files 16 part H, 21 part E1, 22)

- Take a Latin word inside an Arabic line in a right-to-left box. A press on the outer half of its first
  letter puts the caret at the logical END of the word; a press on the outer half of its last letter puts it
  at the logical START. The change is exactly at the middle of the letter. The same holds for an Arabic word
  inside a left-to-right line and for a number inside an Arabic line.
- Where the caret is drawn when it sits between a character A (before it in typing order) and a character B
  (after it): if A runs in the paragraph direction, right after A; otherwise, if B runs in the paragraph
  direction, right before B; otherwise right after A. At the two ends of a line it is drawn at the edge on
  the paragraph side.

### Home and End on a wrapped line (files 05 to 11)

- The space at which a line wraps hangs at the end of the upper line. The index after it exists twice:
  drawn at the end of the upper line, and drawn at the start of the lower line.
- End on the upper line, or a click past the end of that line, gives the upstream place: pressing Home next
  goes to the start of the upper line. Reaching the same index with the arrow keys gives the downstream
  place: Home then stays at the start of the lower line.
- With mixed directions, numbers or two spaces at the wrap the landing index changes from case to case.
  The tables list every caret position of the first line for each case; use them as the reference.
- A run of several spaces at the wrap point hangs whole on the upper line (file 21 part E10).

### The view and the caret (files 12, 16 part I, 17 parts K and L, 19, 20, 21 parts E8, E9, E11, 22 part E8B)

- Every key that moves the caret or edits the text scrolls by the smallest amount that shows the caret's line.
  A movement key that does not move the caret does nothing. Select-all does not scroll. Undo and redo did
  not scroll in the cases measured.
- A press, a double-click or a triple-click on a half-visible line does not scroll.
- While the button is held and the pointer is above or below the box, the view moves on every frame by the
  distance of the pointer past the edge plus about 21 pixels. It already starts when the pointer is inside
  the box within about 21 pixels of the edge. No upper limit was found.
- The wheel while the button is held moves the view; the selection changes only when the mouse moves again.
- A box that grows with its text inside a scrolling panel behaves the same, and it is the outer panel that moves.

### Undo and redo (file 18 part N)

- Undo after deleting a selection brings back the text and the selection, with its direction. Undo after
  Backspace, Delete or a word delete puts the caret back where it was. Several Backspace presses in a row are
  one undo step.

## Where the rules in this repository agree with these tables and where they do not

Checked by running the code in `src/` against rows of the tables: 46 rows were compared one by one
(31 gave the same answer, 15 did not), and a few more points were compared directly.

Same answer as the browser:

- The drawing order of lines that mix Arabic, Latin words and numbers, in both paragraph directions, and of
  lines with paired brackets (file 16 part F, the rows without hidden controls).
- Double-click on plain words, Arabic or Latin, with the spaces after the word, and on punctuation marks.
- Delete removes a letter with all its marks; Backspace removes one mark at a time (file 13, case A1, all positions).
- Caret stops: a letter with its marks is one stop; a symbol followed by U+FE0F is one stop; a keycap sequence is one stop.

Different answer:

| Subject | The browser | These rules |
|---|---|---|
| An unpaired bracket between two Arabic words (`lol :) مرحبا :( شكرا`, left-to-right paragraph) | One right-to-left run from the first Arabic word to the last. | The ` :( ` between the two words stays left-to-right, so the two Arabic words are drawn as two runs. |
| Embeddings, overrides and isolates (RLE, LRE, RLO, LRO, LRI, RLI, FSI) | All take effect. | Not applied: they do not change the order (checked with an embedding, an override and an isolate). The marks LRM, RLM and ALM are applied when a line is ordered; they were not part of this comparison. |
| Paragraph direction | `dir="auto"`: the first strong character decides. | The first letter decides when it is Arabic; when it is not, the text is still right-to-left if it has more Arabic letters than other letters. This is deliberate. |
| Double-click on `don't`, `3.14`, `1,000` | One word. | The apostrophe and the separator are words of their own, so the word is split there. |
| Delete or Backspace next to a symbol followed by U+FE0F | The symbol and the selector go together. | One code unit at a time. (The arrows already treat the pair as one stop.) |
| The caret right after the last letter of a run of the opposite direction | Drawn at the far side of the run, next to the text that follows in the paragraph direction. | Drawn at the near side, right after that letter. In the line checked (an Arabic word, a Latin word, an Arabic word) this was the only offset that differed. |
| Emoji joined by ZWJ | Not measured as a unit here. A boundary provider that follows the Unicode rules reports the whole sequence as one unit. | Each emoji with the joiner after it is a unit, also when a boundary provider is set. This is deliberate: it suits a host whose font draws the parts separately. |
| Ctrl+arrows as measured in file 16 part A | See above. | Not part of this library. `TextUnits.PreviousWordStart` and `NextWordStart` serve to grow a word selection and do not follow these stops. |

Scrolling, the wheel and undo grouping belong to the host's text box and are outside these rules.
