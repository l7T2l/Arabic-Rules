# ArabicRules: the rules

This file explains every rule that the code in `src/ArabicRules/Core.cs` implements.
The short entry points are in `src/ArabicRules/ArabicText.cs` (displaying text) and
`src/ArabicRules/TextUnits.cs` (editing text). `src/Optional/WindowsIcuBreaks.cs` is an optional helper.
Every public member is listed with its signature in [API.md](API.md).

This file describes what the code does. It does not describe any other product.
Measurements of a real browser are in [docs/chrome-measurements/](chrome-measurements/).

Contents:

1. [Characters](#1-characters)
2. [Paragraph direction](#2-paragraph-direction)
3. [Shaping](#3-shaping)
4. [Ordering](#4-ordering)
5. [Text-box model](#5-text-box-model)
6. [Units](#6-units)
7. [Undo history](#7-undo-history)
8. [Pre-shaped text](#8-pre-shaped-text)
9. [Switches](#9-switches)
10. [Host hooks](#10-host-hooks)
11. [Limits](#11-limits)

## How to read this file

**Logical order** is typing order: the order of the characters in the string you store.
All inputs are in logical order.

**Drawing order** is the order in which a simple renderer draws characters: the first character of
the string is drawn at the left, the next one to its right, and so on.

A **code point** is written `U+0633`. Strings are C# strings (UTF-16). A character outside the first
65,536 code points takes two `char` values (a "surrogate pair"); it is shown as its two values, for
example `U+D83D U+DE00`. All indices in this library count `char` values.

Every result string below is given as code points, and the text says whether it is in logical order or in
drawing order.

Words used in the examples:

| Name | Characters (logical order) | Code points |
|---|---|---|
| `salam` | seen, lam, alef, meem | `U+0633 U+0644 U+0627 U+0645` |
| `alaykum` | ain, lam, yeh, kaf, meem | `U+0639 U+0644 U+064A U+0643 U+0645` |
| `ain` | the single letter ain | `U+0639` |
| `beh` | the single letter beh | `U+0628` |
| `marhaba` | meem, fatha, reh, sukun, hah, fatha, beh, fathatan, alef | `U+0645 U+064E U+0631 U+0652 U+062D U+064E U+0628 U+064B U+0627` |

A **mark** is a character that is drawn on top of or under the letter before it (fatha `U+064E`,
sukun `U+0652`, shadda `U+0651`, and so on).

Many member names end in a number (`ParaRtlDecide368`, `IndexFromXCore396`). This is historic numbering
kept so that names stay stable. The number has no other meaning.

All example outputs were produced by running the code with the .NET Framework 4 compiler and runtime
(CLR 4.0.30319). A few rules ask the runtime about a character (`char.IsLetter`, `char.IsDigit`,
`char.IsWhiteSpace`, `char.GetUnicodeCategory`); for those characters another runtime can answer differently
(see [Limits](#11-limits)).

---

## 1. Characters

These tests answer "what kind of character is this?". Other rules are built on them.

| Member | True for |
|---|---|
| `Core.IsArabicLetter(char)` | Every character of the Arabic blocks except the two rows of digits: `U+0600–U+065F`, `U+066A–U+06EF`, `U+06FA–U+06FF`, `U+0750–U+077F`, `U+08A0–U+08FF`, `U+FB50–U+FDFF`, `U+FE70–U+FEFE`. |
| `Core.IsArabicLetter394(char)` | Letters only. 19 ranges: `U+0620–U+063F`, `U+0641–U+064A`, `U+066E–U+066F`, `U+0671–U+06D3`, `U+06D5`, `U+06E5–U+06E6`, `U+06EE–U+06EF`, `U+06FA–U+06FC`, `U+06FF`, `U+0750–U+077F`, `U+08A0–U+08C9`, `U+FB50–U+FBB1`, `U+FBD3–U+FD3D`, `U+FD50–U+FD8F`, `U+FD92–U+FDC7`, `U+FDF0–U+FDFB`, `U+FE70–U+FE74`, `U+FE76–U+FEFC`, and the private-use range `U+E700–U+E8FF` while the switch `UiPuaLetter394On` is true. |
| `Core.IsArabicMark(char)` | Arabic marks: `U+0610–U+061A`, `U+064B–U+065F`, `U+0670`, `U+06D6–U+06DC`, `U+06DF–U+06E4`, `U+06E7–U+06E8`, `U+06EA–U+06ED`, `U+08D3–U+08E1`, `U+08E3–U+08FF`. |
| `Core.IsPresentationForm(char)` | Arabic presentation forms (the ready-made joining shapes): `U+FB50–U+FD3D`, `U+FD40–U+FDEF`, `U+FE70–U+FEFE`. |
| `Core.IsArabicBlockUi394(char)` | Any character of `U+0600–U+06FF`, `U+0750–U+077F`, `U+08A0–U+08FF`, `U+FB50–U+FDFF`, `U+FE70–U+FEFF`, `U+E700–U+E8FF`. |
| `Core.IsOtherLetterUi394(char)` | A letter of another script: `char.IsLetter(c)` is true and the character is not in the blocks of `IsArabicBlockUi394`. |
| `Core.HasArabic(string)`, `ArabicText.HasArabic(string)` | The string has at least one character for which `IsArabicLetter394` is true. |

`IsArabicLetter` is a block test in spite of its name. It is true for marks, Arabic punctuation, the
tatweel `U+0640` and presentation forms. The ordering rules use it. `IsArabicLetter394` is the
"real letter" test. Direction and `HasArabic` use it.

`Core.LabLetterRanges394()` returns the number of ranges in the letter table: `19`.

Several rules also use a private list of **hidden format characters**: `U+200B–U+200D`,
`U+202A–U+202E`, `U+2060–U+2064`, `U+2066–U+206F`, `U+061C`, `U+180E`, `U+FEFF`, `U+00AD`.

Examples (run):

| Character | `IsArabicLetter` | `IsArabicLetter394` | `IsArabicMark` |
|---|---|---|---|
| `U+0628` beh | true | true | false |
| `U+064E` fatha | true | false | true |
| `U+060C` Arabic comma | true | false | false |
| `U+0640` tatweel | true | false | false |
| `U+0661` Arabic-Indic digit one | false | false | false |
| `U+FEB3` seen, initial form | true | true | false |
| `U+E700` private use | false | true | false |
| `U+0041` Latin A | false | false | false |

| Call | Result |
|---|---|
| `IsPresentationForm` for `U+FEB3`, `U+FEFC`, `U+FB56` | true |
| `IsPresentationForm` for `U+FD3E`, `U+FDF2`, `U+0628` | false |
| `IsOtherLetterUi394` for `a`, `U+05D0` (Hebrew alef), `U+4E2D` (a Chinese character) | true |
| `IsOtherLetterUi394` for `U+0627` (alef), `1`, `U+0640` | false |
| `HasArabic("abc " + seen)` | true |
| `HasArabic` of `U+0661 U+0662 U+0663` (digits only) | false |
| `HasArabic` of `U+0640` (tatweel only) | false |
| `HasArabic` of `U+064E U+064F` (marks only) | false |
| `HasArabic` of `U+FEB3 U+FEFC U+FEE1` (presentation forms) | true |
| `HasArabic("")`, `HasArabic(null)` | false |

---

## 2. Paragraph direction

The paragraph direction answers two questions: on which side the text starts, and which way the runs of
text follow each other. It is decided once for the whole string.

### The rule

| Member | What it does |
|---|---|
| `Core.FirstStrongIsArabic(text, rich)` | Walks the text from the start. The first Arabic letter gives `true`. The first letter of another script gives `false`. No letter at all gives `false`. |
| `Core.ArabicMajorityUi(text, rich)` | Counts Arabic letters and letters of other scripts. `true` when there are more Arabic letters (a tie is `false`). |
| `Core.ParaRtlDecide368(text, rich)` | `true` when `FirstStrongIsArabic` is true. Otherwise `true` when `ArabicMajorityUi` is true (only while the switch `UiMajorityOn` is true). |

`ArabicText.IsRightToLeft(text)`, `ArabicText.IsRightToLeft(text, richText)` and the first two constructors of
`BidiParagraph` call `ParaRtlDecide368`. The third constructor of `BidiParagraph` takes the direction from
the host and decides nothing.

### What votes and what does not

| Character | Vote |
|---|---|
| Arabic letter (`IsArabicLetter394`) | Arabic |
| Letter of any other script (`IsOtherLetterUi394`): Latin, Hebrew, Chinese, ... | other |
| Digits (also Arabic-Indic digits), punctuation, spaces, symbols | none |
| Arabic marks, tatweel `U+0640` | none |
| Hidden format characters, also `U+200F` and `U+200E` | none |
| Characters outside the first 65,536 code points (for example emoji) | none |
| Characters of a recognised markup tag, when `rich` is true | none |

Hebrew letters count as "other". A string of Hebrew letters only is a left-to-right paragraph for this library,
although its letters are ordered right to left inside the line (see [Ordering](#4-ordering) and
[Limits](#11-limits)).

### Examples (run)

"first" is `FirstStrongIsArabic`, "majority" is `ArabicMajorityUi`, "decision" is `ParaRtlDecide368`, all with
`rich = false` unless the row says otherwise.

| Text (logical order) | first | majority | decision |
|---|---|---|---|
| `salam` + ` abc` | true | true | true |
| `abc ` + `salam` (3 Latin, 4 Arabic letters) | false | true | true |
| `abcd ` + `salam` (4 and 4) | false | false | false |
| `hello ` + `salam` (5 and 4) | false | false | false |
| `123 ` + `salam` | true | true | true |
| `U+0661 U+0662 U+0663` (Arabic-Indic digits only) | false | false | false |
| `U+05E9 U+05DC U+05D5 U+05DD` (a Hebrew word) | false | false | false |
| `U+200F` + ` abc` (right-to-left mark, then Latin) | false | false | false |
| `U+D83D U+DE00` (an emoji) + space + `ain` | true | true | true |
| `(` + `ain` + `)` | true | true | true |
| `U+064E U+0640` + ` abc` (a mark and a tatweel, then Latin) | false | false | false |
| `salam` + line break + `hello world` | true | false | true |
| `<b>abc</b> ` + `salam`, `rich = false` | false | false | false |
| `<b>abc</b> ` + `salam`, `rich = true` | false | true | true |

With `UiMajorityOn = false` the decision for `abc ` + `salam` is `false`.

The decision is taken once for the whole string. The text `salam` + line break + `hello world` is one
right-to-left paragraph; its second line is not decided again.

### Markup tags

When `rich` is true, a recognised tag is skipped. `Core.HasUnityTags370(string)` tells whether a string
contains at least one recognised tag. It recognises rich-text tags in the Unity style: `b`, `i`, `size`, `color`,
`material`, `quad`.

A tag is recognised when all of this holds:

1. it starts with `<`, optionally followed by `/`;
2. then comes a name made of the letters a to z (any case) that is one of `b`, `i`, `size`, `color`, `material`, `quad`;
3. then comes `>` directly, or `=` or a space followed by any characters except `<` and a line break, up to the next `>`.

| String | `HasUnityTags370` |
|---|---|
| `<b>`, `</b>`, `<B>`, `<i>` | true |
| `<size=20>`, `<size>`, `<color=#ff0000>`, `<color red>`, `<material=1>` | true |
| `<quad material=1 size=20>`, `</quad>`, `<b >`, `<b=1>` | true |
| `a<b>c` | true |
| `<u>`, `<br>`, `<bold>` (other names) | false |
| `<b/>`, `<quad/>` | false |
| `< b>`, `<b` (no `>`), `<b` + line break + `>` | false |
| `a < b`, `null` | false |

The same recognition is used by tag-aware shaping ([section 3](#3-shaping)), by `BidiParagraph` with
`richText = true` ([section 4](#4-ordering)) and by the decoder of pre-shaped text ([section 8](#8-pre-shaped-text)).

---

## 3. Shaping

An Arabic letter has up to four shapes. Which one is drawn depends on its neighbours. A renderer without
Arabic support draws only the stand-alone shape. Shaping replaces each letter by the code point of the right
shape (an Arabic presentation form), so that such a renderer draws joined text. The order of the characters
stays logical.

| Shape | Used when |
|---|---|
| isolated | the letter joins to neither neighbour |
| initial | it joins to the next letter only |
| medial | it joins to both neighbours |
| final | it joins to the previous letter only |

### Which letters join

The shaping table has 223 letters (in `U+0620–U+08BE`) plus two special cases, hamza `U+0621` and
tatweel `U+0640`.

- 156 letters join on both sides (for example beh `U+0628`, seen `U+0633`, lam `U+0644`).
- 67 letters join only to the letter before them (for example alef `U+0627`, dal `U+062F`, reh `U+0631`, waw `U+0648`).
- Tatweel `U+0640` joins on both sides and is itself never changed.
- Hamza `U+0621` joins to nothing and always becomes `U+FE80`.

The 67 letters that join only to the letter before them are: `U+0622–U+0625`, `U+0627`, `U+0629`,
`U+062F–U+0632`, `U+0648`, `U+0671–U+0673`, `U+0675–U+0677`, `U+0688–U+0699`, `U+06C0`, `U+06C3–U+06CB`,
`U+06CD`, `U+06CF`, `U+06D2–U+06D3`, `U+06D5`, `U+06EE–U+06EF`, `U+0759–U+075B`, `U+076B–U+076C`, `U+0771`,
`U+0773–U+0774`, `U+0778–U+0779`, `U+08AA–U+08AB`, `U+08AE`, `U+08B2`, `U+08B9`.

### How the shape is chosen

For a letter of the table, the code looks at the nearest character before it and the nearest character after
it, skipping Arabic marks (`IsArabicMark`) only.

- The letter joins backwards when the character before it is a letter that joins on both sides, or a tatweel.
- The letter joins forwards when the character after it is any letter of the table, or a tatweel.

Everything else breaks joining: a space, a digit, a Latin letter, a presentation form that is already in the
input, the zero width non-joiner `U+200C`, and also the zero width joiner `U+200D`.

### Lam-alef

Lam `U+0644` followed by alef `U+0627`, `U+0623`, `U+0625` or `U+0622` becomes one ligature character.
Marks between the two letters are allowed; they are kept after the ligature.

| Alef | Ligature when lam does not join backwards | Ligature when lam joins backwards |
|---|---|---|
| `U+0627` | `U+FEFB` | `U+FEFC` |
| `U+0623` | `U+FEF7` | `U+FEF8` |
| `U+0625` | `U+FEF9` | `U+FEFA` |
| `U+0622` | `U+FEF5` | `U+FEF6` |

### Letters without a presentation form

Unicode has presentation forms for part of the Arabic letters only. The table stores private-use code points
(`U+E700–U+E8FF`) for the missing shapes. A private switch in the code (`_shapePua372`) is `false`, so those
private-use code points are never written. The letter is returned as it is in such a position. The neighbours
still join to it.

Measured through the shaper (every character `U+0600–U+08FF` that is not a mark, tried in each position it
can take):

| Group | Count | Characters |
|---|---|---|
| A presentation form in every position | 57 | `U+0621–U+063A`, `U+0641–U+064A`, `U+0679`, `U+067E`, `U+0686`, `U+0688`, `U+0691`, `U+0698`, `U+06A4`, `U+06A9`, `U+06AD`, `U+06AF`, `U+06BE`, `U+06C0–U+06C1`, `U+06C6–U+06C8`, `U+06CB–U+06CC`, `U+06D0`, `U+06D2–U+06D3` |
| A presentation form in some positions | 19 | final only: `U+0671`, `U+068C–U+068E`, `U+06C5`, `U+06C9`, `U+06D5`; initial, medial and final but not isolated: `U+067A–U+067B`, `U+067F–U+0680`, `U+0683–U+0684`, `U+0687`, `U+06A6`, `U+06B1`, `U+06B3`, `U+06BB`; isolated and final only: `U+06BA` |
| Never changed | 148 | `U+0620`, `U+063B–U+063F`, `U+066E–U+066F`, `U+0672–U+0673`, `U+0675–U+0678`, `U+067C–U+067D`, `U+0681–U+0682`, `U+0685`, `U+0689–U+068B`, `U+068F–U+0690`, `U+0692–U+0697`, `U+0699–U+06A3`, `U+06A5`, `U+06A7–U+06A8`, `U+06AA–U+06AC`, `U+06AE`, `U+06B0`, `U+06B2`, `U+06B4–U+06B9`, `U+06BC–U+06BD`, `U+06BF`, `U+06C2–U+06C4`, `U+06CA`, `U+06CD–U+06CF`, `U+06D1`, `U+06EE–U+06EF`, `U+06FA–U+06FC`, `U+06FF`, `U+0750–U+077F`, `U+08A0–U+08AB`, `U+08AE–U+08B0`, `U+08B2–U+08B4`, `U+08B6–U+08BE` |

`U+06D5` after a joining letter becomes `U+FEEA` (the final form of heh).

### The members

| Member | What it does |
|---|---|
| `Core.ShapeLogicalArabicEx(text, mode)` | Shapes plain text. Lam-alef becomes one character, so the result can be shorter. |
| `Core.ShapeTagAware(text, rich)` | `ShapeTagAwareEx(text, rich, 0)`. |
| `Core.ShapeTagAwareEx(text, rich, mode)` | With `rich = true`, recognised tags are copied unchanged and each piece of text between tags is shaped on its own. Letters do not join across a tag. A piece without Arabic letters is copied as it is. |
| `Core.ShapeTagAware373(text, rich, mode)` | With `rich = true`, the tags are taken out, the whole text is shaped as one piece, and the tags are put back at the matching places. Letters join across a tag. |
| `Core.ShapeOneToOne(text)` | Shapes and keeps one output character for every input character. The alef of a lam-alef pair becomes the placeholder `U+200B`. Tags are not recognised. |
| `ArabicText.Shape(text)`, `ArabicText.Shape(text, richText)` | `ShapeTagAware(text, false)` and `ShapeTagAware(text, richText)`. |
| `ArabicText.ShapeKeepLength(text)` | `ShapeOneToOne(text)`. |
| `Core.InputPlaceholder361`, `ArabicText.Placeholder` | The constant `U+200B`. |

All of them return the input itself for `null` and for the empty string.

### Examples (run)

Results are in logical order. "keep-length" is `ShapeOneToOne`.

| Input (logical order) | `ShapeLogicalArabicEx(text, 0)` | keep-length |
|---|---|---|
| `salam` `U+0633 U+0644 U+0627 U+0645` | `U+FEB3 U+FEFC U+FEE1` | `U+FEB3 U+FEFC U+200B U+FEE1` |
| beh, yeh, teh `U+0628 U+064A U+062A` | `U+FE91 U+FEF4 U+FE96` | same |
| beh alone `U+0628` | `U+FE8F` | same |
| dal, reh, seen `U+062F U+0631 U+0633` (the first two join only backwards) | `U+FEA9 U+FEAD U+FEB1` | same |
| heh three times `U+0647 U+0647 U+0647` | `U+FEEB U+FEEC U+FEEA` | same |
| hamza `U+0621` | `U+FE80` | same |
| beh, hamza, beh `U+0628 U+0621 U+0628` | `U+FE8F U+FE80 U+FE8F` | same |
| peh, tcheh, gaf `U+067E U+0686 U+06AF` | `U+FB58 U+FB7D U+FB93` | same |
| beh, space, beh | `U+FE8F U+0020 U+FE8F` | same |
| beh, `a`, beh | `U+FE8F U+0061 U+FE8F` | same |
| beh, `U+0661`, beh | `U+FE8F U+0661 U+FE8F` | same |
| beh, tatweel `U+0628 U+0640` | `U+FE91 U+0640` | same |
| tatweel, beh `U+0640 U+0628` | `U+0640 U+FE90` | same |
| beh, fatha, yeh, sukun, teh `U+0628 U+064E U+064A U+0652 U+062A` (marks are skipped) | `U+FE91 U+064E U+FEF4 U+0652 U+FE96` | same |
| lam, alef `U+0644 U+0627` | `U+FEFB` | `U+FEFB U+200B` |
| lam, alef with hamza above `U+0644 U+0623` | `U+FEF7` | `U+FEF7 U+200B` |
| lam, alef with hamza below `U+0644 U+0625` | `U+FEF9` | `U+FEF9 U+200B` |
| lam, alef with madda `U+0644 U+0622` | `U+FEF5` | `U+FEF5 U+200B` |
| beh, lam, alef `U+0628 U+0644 U+0627` | `U+FE91 U+FEFC` | `U+FE91 U+FEFC U+200B` |
| lam, fatha, alef `U+0644 U+064E U+0627` | `U+FEFB U+064E` | `U+FEFB U+064E U+200B` |
| lam, alef, fatha `U+0644 U+0627 U+064E` | `U+FEFB U+064E` | `U+FEFB U+200B U+064E` |
| lam, lam, alef `U+0644 U+0644 U+0627` | `U+FEDF U+FEFC` | `U+FEDF U+FEFC U+200B` |
| alef, lam, lam, heh `U+0627 U+0644 U+0644 U+0647` | `U+FE8D U+FEDF U+FEE0 U+FEEA` | same |
| beh, `U+200C`, beh | `U+FE8F U+200C U+FE8F` | same |
| beh, `U+200D`, beh (the joiner does not join) | `U+FE8F U+200D U+FE8F` | same |
| `U+FEB3`, beh (a presentation form in the input) | `U+FEB3 U+FE8F` | same |
| beh, `U+06CE`, beh (a letter without presentation forms) | `U+FE91 U+06CE U+FE90` | same |
| beh, `U+06D5` | `U+FE91 U+FEEA` | same |
| `U+06BA` alone; beh, `U+06BA`; beh, `U+06BA`, beh | `U+FB9E`; `U+FE91 U+FB9F`; `U+FE91 U+06BA U+FE90` | same |
| `(`, beh, `)` | `U+0028 U+FE8F U+0029` | same |
| `abc 123` | unchanged | unchanged |

Tags (`rich = true`), results in logical order:

| Input | Member | Result |
|---|---|---|
| beh `<b>` beh `</b>` beh | `ShapeTagAware`, `ShapeTagAwareEx`, `ArabicText.Shape(text, true)` | `U+FE8F` `<b>` `U+FE8F` `</b>` `U+FE8F` (three isolated shapes) |
| same | `ShapeTagAware373` | `U+FE91` `<b>` `U+FE92` `</b>` `U+FE90` (initial, medial, final) |
| same | `ShapeOneToOne` | `U+FE8F` `<b>` `U+FE8F` `</b>` `U+FE8F` |
| lam `<b>` alef `</b>` | `ShapeTagAware` | `U+FEDD` `<b>` `U+FE8D` `</b>` (no ligature) |
| same | `ShapeTagAware373` | `U+FEFB` `<b>` `</b>` (the ligature stands before the tag) |
| `<b>` + `salam` + `</b>` | all of them | `<b>` `U+FEB3 U+FEFC U+FEE1` `</b>` (`ShapeOneToOne`: `U+FEB3 U+FEFC U+200B U+FEE1`) |
| beh `<u>` beh (`u` is not a recognised tag) | all of them | `U+FE8F` `<u>` `U+FE8F` |

With `rich = false` both tag-aware members give the same result as `ShapeLogicalArabicEx`.

### The `mode` parameter

`mode` is `0`, `1` or `2`. With the default switches the three values give the same result (checked on every
example above).

`mode` matters only when the switch `UiComposeOn` is set to `true` (it is `false` by default) and `UiJoinOn`
is true. Then, for some letters that have no presentation form, the code writes the presentation form of a
similar base letter instead:

- `mode = 0`: nothing changes.
- `mode = 1`: the form of the base letter (only while `UiJoinInputBase` is true).
- `mode = 2`: the form of the base letter followed by one or two extra marks. The result is longer.

`ShapeOneToOne` always works like `mode = 1`.

| Letter | Base letter | Extra marks in `mode = 2` | Positions |
|---|---|---|---|
| `U+06CE` | `U+06CC` | `U+065A` | initial, medial, final |
| `U+06B5` | `U+0644` | `U+065A` | initial, medial, final |
| `U+0681` | `U+062D` | `U+0654` | initial, medial, final |
| `U+0685` | `U+062D` | `U+06DB` | initial, medial, final |
| `U+069A` | `U+0633` | `U+06EC U+065C` | initial, medial, final |
| `U+067C` | `U+062A` | `U+06EA` | initial, medial, final |
| `U+06BC` | `U+0646` | `U+06EA` | initial, medial, final |
| `U+06AB` | `U+06A9` | `U+06EB` | initial, medial, final |
| `U+0696` | `U+0631` | `U+06EC U+065C` | final |
| `U+0689` | `U+062F` | `U+06EA` | final |
| `U+0693` | `U+0631` | `U+06EA` | final |
| `U+06A0` | `U+0639` | `U+06DB` | initial, medial, final; needs `UiJoin370On` |
| `U+06AC` | `U+06A9` | `U+06EC` | initial, medial, final; needs `UiJoin370On` |
| `U+0762` | `U+06A9` | `U+06EC` | initial, medial, final; needs `UiJoin370On` |
| `U+0763` | `U+06A9` | `U+06DB` | initial, medial, final; needs `UiJoin370On` |
| `U+06BD` | `U+067E` | none | initial, medial, final; needs `UiJoin370On` |
| `U+06CF` | `U+0648` | `U+06EC` | final; needs `UiJoin370On` |
| `U+06AA` | written as `U+FEDB` (initial) or `U+FEDC` (medial) | none | initial, medial; any `mode` above 0; does not need `UiJoinInputBase` |

Examples with `UiComposeOn = true` (run, logical order):

| Input | `mode = 0` | `mode = 1` | `mode = 2` |
|---|---|---|---|
| beh, `U+06CE`, beh | `U+FE91 U+06CE U+FE90` | `U+FE91 U+FBFF U+FE90` | `U+FE91 U+FBFF U+065A U+FE90` |
| `U+06CE`, beh | `U+06CE U+FE90` | `U+FBFE U+FE90` | `U+FBFE U+065A U+FE90` |
| `U+06CE` alone | `U+06CE` | `U+06CE` | `U+06CE` |
| beh, `U+06AA`, beh | `U+FE91 U+06AA U+FE90` | `U+FE91 U+FEDC U+FE90` | `U+FE91 U+FEDC U+FE90` |
| beh, `U+0693` | `U+FE91 U+0693` | `U+FE91 U+FEAE` | `U+FE91 U+FEAE U+06EA` |
| beh, `U+069A`, beh | `U+FE91 U+069A U+FE90` | `U+FE91 U+FEB4 U+FE90` | `U+FE91 U+FEB4 U+06EC U+065C U+FE90` |
| beh, `U+0620`, beh (not in the list) | `U+FE91 U+0620 U+FE90` | same | same |

With `UiComposeOn = true` and `UiJoinInputBase = false`, beh `U+06CE` beh in `mode = 1` stays
`U+FE91 U+06CE U+FE90`, and `mode = 2` still gives `U+FE91 U+FBFF U+065A U+FE90`.
With `UiComposeOn = true` and `UiJoin370On = false`, beh `U+06A0` beh stays `U+FE91 U+06A0 U+FE90` in all modes.
With `UiComposeOn = true` and `UiJoinOn = false`, nothing is replaced; ordinary joining still works.

---

## 4. Ordering

A simple renderer draws a string from left to right. Arabic runs from right to left, but numbers and Latin
words inside it run from left to right. Ordering finds, for one line, the order in which the characters must
be given to the renderer.

The work is done in four steps: give every character a **class**, turn the classes into **levels**, reorder
each line by its levels, and swap the characters that have a mirror image.

A **level** is a small number per character:

| Level | Meaning |
|---|---|
| 0 | left-to-right text in a left-to-right paragraph |
| 1 | right-to-left text |
| 2 | left-to-right text inside right-to-left text (Latin words and numbers in an Arabic paragraph, numbers after Arabic or Hebrew letters) |

The code produces only these three values.

The steps below are a reduced form of the weak-type, bracket-pair, neutral and reordering steps of the
Unicode Bidirectional Algorithm. This file describes the code, not that algorithm.

The private members are `UClass` and `ClassNonBmp` (classes), `UbaCompute` (levels), `LineLevels` and
`ReorderIndices` (one line), `ApplyL4` (mirroring). They are reached through `BidiParagraph`,
`ArabicText.ToVisual` and the `Lab*` members.

### Using it

| Member | What it gives |
|---|---|
| `ArabicText.ToVisual(text)`, `ArabicText.ToVisual(text, richText)` | The whole job for text that is already broken into lines: shape, order each line, mirror. The result is in drawing order. |
| `new BidiParagraph(text)`, `(text, richText)`, `(text, richText, rightToLeft)` | One paragraph prepared for a host that wraps lines itself. |
| `BidiParagraph.Text` | The logical text (`""` for `null`). |
| `BidiParagraph.Display` | The characters to draw, in logical order: `ShapeOneToOne` applied, mirrored characters swapped. Same length and same indices as `Text`. |
| `BidiParagraph.Levels` | One level per character of `Display`. |
| `BidiParagraph.RightToLeft` | The paragraph direction. |
| `BidiParagraph.VisualOrder(lineStart, lineEnd)` | The indices of the line `[lineStart, lineEnd)` in drawing order. |
| `BidiParagraph.VisualLine(lineStart, lineEnd)` | The characters of that line in drawing order. Line breaks, the placeholder `U+200B` and tag characters are left out. |
| `BidiParagraph.IsTag(index)` | True when the character belongs to a recognised tag (only with `richText = true`). |

Example (run). `salam (abc) 123`, logical order
`U+0633 U+0644 U+0627 U+0645 U+0020 U+0028 U+0061 U+0062 U+0063 U+0029 U+0020 U+0031 U+0032 U+0033`:

- `ArabicText.IsRightToLeft` gives `true`.
- `ArabicText.Shape` gives, in logical order, `U+FEB3 U+FEFC U+FEE1 U+0020 U+0028 U+0061 U+0062 U+0063 U+0029 U+0020 U+0031 U+0032 U+0033`.
- `ArabicText.ToVisual` gives, in drawing order, `U+0031 U+0032 U+0033 U+0020 U+0028 U+0061 U+0062 U+0063 U+0029 U+0020 U+FEE1 U+FEFC U+FEB3`. Drawn from the left this reads `123 (abc)` followed by the joined word.

### Step 1: classes

Every character gets one class. The first matching row wins.

| Characters | Class |
|---|---|
| `a`–`z`, `A`–`Z` | L (left-to-right letter) |
| `0`–`9` | EN (European number) |
| space `U+0020` | WS (white space) |
| `U+066B`, `U+066C` | AN (Arabic number) |
| `U+060C` (Arabic comma), while `UiArabPunct393On` is true | CS (common separator) |
| `U+066A` (Arabic percent sign), while `UiArabPunct393On` is true | ET (terminator) |
| `U+06DE`, `U+06E9`, `U+0606–U+0608`, `U+060E`, `U+060F` | ON (other neutral) |
| `U+0609`, `U+060A` | ET |
| `U+0600–U+0605`, `U+06DD` | AN |
| Arabic marks (`IsArabicMark`) | NSM (mark) |
| every other character for which `IsArabicLetter` is true | AL (Arabic letter) |
| `U+0660–U+0669` | AN |
| `U+06F0–U+06F9` | EN |
| `+`, `-`, `U+2011` | ES (separator) |
| `%`, `#`, `$`, `°`, `€`, `£`, `U+00A2–U+00A5` | ET |
| `,`, `.`, `/`, `:`, `U+00A0` | CS |
| `U+200A–U+200D` | BN (ignored character) |
| `U+200E` | L |
| `U+200F` | R (right-to-left letter) |
| other hidden format characters (`U+202A–U+202E`, `U+2060–U+2064`, `U+2066–U+206F`, `U+180E`, `U+FEFF`, `U+00AD`) | BN |
| other white space (`char.IsWhiteSpace`) | WS |
| `U+0590–U+05FF` | R |
| `U+1D00–U+1DBF`, `U+A980–U+A9DF` | L |
| `( ) [ ] { } < > « » " '` and the brackets `U+3008–U+3011`, `U+3014–U+301B`, `U+FF08`, `U+FF09`, `U+FF3B`, `U+FF3D`, `U+FF5B`, `U+FF5D`, `U+FF5F`, `U+FF60`, `U+FF62`, `U+FF63`, `U+27E6–U+27EF`, `U+2329`, `U+232A` | ON |
| `=`, `U+00D7`, `U+00F7`, `U+2264`, `U+2265`, `U+2260`, `U+2248` | ON |
| `! ? ; @ & * \ \| ~ ^ _` and the grave accent, `U+00A1`, `U+00BF`, `U+00A7`, `U+00B6`, `U+2022`, `U+2026` | ON |
| the rest of `U+2000–U+206F` | ON |
| `U+FE0F` | BN |
| `U+F100–U+F10A` (private use) | EN |
| `U+F10B–U+F1FF` (private use), `U+D400–U+D7FF` | L |
| `U+0700–U+07FF` | R |
| `U+249C–U+24E9` | L |
| `U+2488–U+249B` | EN |
| characters the runtime calls a non-spacing or enclosing mark | NSM |
| characters the runtime calls a spacing combining mark | L |
| a private list of 90 ranges of symbols (first `U+0482`, last `U+ABEB`), while `UiLtrSymbolsOn` is true | L |
| `char.IsLetter` | L |
| `char.IsDigit`: `U+FF10–U+FF19` are EN, any other digit is L | EN or L |
| everything else | ON |

A surrogate pair gets one class from its code point:

| Code points | Class |
|---|---|
| `U+1F100–U+1F10A`, `U+1D7CE–U+1D7FF` | EN |
| `U+1F110–U+1F189`, `U+1F1E6–U+1F1FF`, `U+1F200–U+1F2FF`, `U+1D400–U+1D7CD` | L |
| `U+10800–U+10FFF`, `U+1E800–U+1EFFF` | R |
| `U+1F000–U+1F0FF`, `U+1F300–U+1FAFF` | ON |
| the rest of `U+10000–U+1D3FF`, `U+1D800–U+1E7FF`, `U+20000` and above | L |
| anything else | ON |

With `richText = true`, every character of a recognised tag gets class BN.

### Step 2: from classes to levels

The steps run in this order. "Line" means the text between two line breaks `U+000A`; every step that
remembers something starts again after a line break.

1. A mark takes the class of the character before it. At the start of a line it takes the paragraph direction.
2. A European number (EN) becomes an Arabic number (AN) when the nearest letter before it on the line is an Arabic letter (AL).
3. Arabic letters (AL) become R.
4. One separator between two numbers joins them: ES or CS between EN and EN becomes EN; CS between AN and AN becomes AN.
5. A run of terminators (ET) next to an EN, before it or after it, becomes EN.
6. Separators and terminators that are left become neutral (ON).
7. An EN becomes L when the nearest letter before it on the line is L. At the start of a line the paragraph direction counts as that letter.
8. An ignored character (BN) takes the class of the nearest earlier character on its line that is not BN; if there is none, of the nearest later one.
9. Bracket pairs (see below).
10. A run of neutral characters (ON, WS) takes the direction of its two sides when both sides have the same direction. Numbers count as right-to-left here. The start and the end of a line count as the paragraph direction. When the two sides differ, the run takes the paragraph direction.
11. Levels. In a left-to-right paragraph: R is 1, L is 0, numbers (EN, AN) are 2. In a right-to-left paragraph: R is 1, everything else (L, EN, AN) is 2. The line break characters `U+000A` and `U+000D` get the paragraph level (0 or 1).

Examples (run). The level string has one digit per character. "RTL" and "LTR" are the paragraph direction
given to `new BidiParagraph(text, false, rightToLeft)`. The last column is `VisualLine(0, length)`, in drawing
order. Letters are shown in their shaped form: `U+FEE1 U+FEFC U+FEB3` is `salam` drawn from the left, `U+FEC9` is `ain`.

| Text (logical order) | Paragraph | Levels | Drawing order |
|---|---|---|---|
| `salam abc` | RTL | `11111222` | `U+0061 U+0062 U+0063 U+0020 U+FEE1 U+FEFC U+FEB3` |
| `salam abc` | LTR | `11110000` | `U+FEE1 U+FEFC U+FEB3 U+0020 U+0061 U+0062 U+0063` |
| `salam 123` | RTL | `11111222` | `U+0031 U+0032 U+0033 U+0020 U+FEE1 U+FEFC U+FEB3` |
| `123 salam` | RTL | `22211111` | `U+FEE1 U+FEFC U+FEB3 U+0020 U+0031 U+0032 U+0033` |
| `abc 123` | RTL | `2222222` | `U+0061 U+0062 U+0063 U+0020 U+0031 U+0032 U+0033` |
| `abc 123` | LTR | `0000000` | same as the input |
| `U+0661 U+0662 U+0663` (Arabic-Indic digits) | RTL or LTR | `222` | same as the input |
| `abc ` + `U+0661 U+0662 U+0663` + ` def` | RTL | `22212221222` | `U+0064 U+0065 U+0066 U+0020 U+0661 U+0662 U+0663 U+0020 U+0061 U+0062 U+0063` |
| `ain 12,345` | RTL | `11222222` | `U+0031 U+0032 U+002C U+0033 U+0034 U+0035 U+0020 U+FEC9` |
| `ain 3.14` | RTL | `112222` | `U+0033 U+002E U+0031 U+0034 U+0020 U+FEC9` |
| `ain 1/2` | RTL | `11222` | `U+0031 U+002F U+0032 U+0020 U+FEC9` |
| `12:30` | RTL | `22222` | same as the input |
| `1,,2` (two separators) | RTL | `2112` | `U+0032 U+002C U+002C U+0031` |
| `1 2` | RTL | `212` | — |
| `ain 1+2` | RTL | `11212` | `U+0032 U+002B U+0031 U+0020 U+FEC9` |
| `U+05D0` (Hebrew alef) + ` 1+2` | RTL | `11222` | `U+0031 U+002B U+0032 U+0020 U+05D0` |
| `1+2` | RTL | `222` | same as the input |
| `ain 50%` | RTL | `11221` | `U+0025 U+0035 U+0030 U+0020 U+FEC9` |
| `U+05D0` + ` 50%` | RTL | `11222` | `U+0035 U+0030 U+0025 U+0020 U+05D0` |
| `50%` | RTL | `222` | same as the input |
| `$5` | RTL | `22` | same as the input |
| `-5` | RTL | `12` | `U+0035 U+002D` |
| `ain -5` | RTL | `1112` | `U+0035 U+002D U+0020 U+FEC9` |
| `ain #1` | RTL | `1112` | `U+0031 U+0023 U+0020 U+FEC9` |
| `salam!` | RTL | `11111` | `U+0021 U+FEE1 U+FEFC U+FEB3` |
| `salam!` | LTR | `11110` | `U+FEE1 U+FEFC U+FEB3 U+0021` |
| `abc!` | RTL | `2221` | `U+0021 U+0061 U+0062 U+0063` |
| `abc, salam` | LTR | `000001111` | `U+0061 U+0062 U+0063 U+002C U+0020 U+FEE1 U+FEFC U+FEB3` |
| `abc, salam` | RTL | `222111111` | `U+FEE1 U+FEFC U+FEB3 U+0020 U+002C U+0061 U+0062 U+0063` |
| `salam - abc` | RTL | `1111111222` | `U+0061 U+0062 U+0063 U+0020 U+002D U+0020 U+FEE1 U+FEFC U+FEB3` |
| `salam ! salam` | LTR | `11111111111` | — |
| `abc ! def` | RTL | `222222222` | — |
| seen, fatha, lam `U+0633 U+064E U+0644` | RTL | `111` | `U+FEDE U+064E U+FEB3` |
| a Hebrew word + ` abc` `U+05E9 U+05DC U+05D5 U+05DD U+0020 U+0061 U+0062 U+0063` | LTR | `11110000` | `U+05DD U+05D5 U+05DC U+05E9 U+0020 U+0061 U+0062 U+0063` |
| `abc ` + two Hebrew letters + ` 123` | LTR | `0000111222` | `U+0061 U+0062 U+0063 U+0020 U+0031 U+0032 U+0033 U+0020 U+05D1 U+05D0` |
| `ain`, tab, `abc` | RTL | `11222` | `U+0061 U+0062 U+0063 U+0009 U+FEC9` |

Things worth noticing in the table:

- After an Arabic letter, European digits behave as Arabic numbers (step 2). A `+` or a `%` then does not
  join the number: `ain 1+2` is drawn as `2+1`, `ain 50%` is drawn with the `%` on the other side. After a Hebrew
  letter the digits stay European and the signs stay with the number.
- A mark stays after its letter in logical order, so in a right-to-left run it comes before its letter in
  the drawing order (`U+FEDE U+064E U+FEB3`).

A line break starts the context again (run):

| Text | Paragraph | Levels |
|---|---|---|
| `salam 123` | LTR | `11111222` |
| `salam` + line break + `123` | LTR | `11110000` |
| `salam` + line break + `123` | RTL | `11111222` |
| `ab` + `U+000D U+000A` + `cd` | RTL | `221122` |

### Bracket pairs

Only these characters can form a pair: `( ) [ ] { }` and the brackets `U+3008–U+3011`, `U+3014–U+301B`,
`U+FF08`/`U+FF09`, `U+FF3B`/`U+FF3D`, `U+FF5B`/`U+FF5D`, `U+FF5F`/`U+FF60`, `U+FF62`/`U+FF63`,
`U+27E6–U+27EF`, `U+2329`/`U+232A`. The signs `< >` and `« »` are mirrored (see below) but never paired.

The code walks one line and keeps a stack of up to 64 brackets. When a bracket is the mirror image of the
bracket on top of the stack, the two form a pair. Otherwise the bracket is put on the stack.

For each pair with something inside:

1. If there is a letter or a number inside with the paragraph direction, both brackets take the paragraph direction.
2. Otherwise, if there is a letter or a number inside (of the other direction), the code looks at the nearest letter or number before the opening bracket on the line. If that has the same direction as the inside, the brackets take that direction. If not, they take the paragraph direction.
3. If there is no letter and no number inside, the pair is left to the neutral rule.

Numbers count as right-to-left in this rule.

Examples (run):

| Text (logical order) | Paragraph | Levels | Drawing order |
|---|---|---|---|
| `salam (abc) 123` | RTL | `11111122211222` | `U+0031 U+0032 U+0033 U+0020 U+0028 U+0061 U+0062 U+0063 U+0029 U+0020 U+FEE1 U+FEFC U+FEB3` |
| `abc (salam) def` | LTR | `00000111100000` | `U+0061 U+0062 U+0063 U+0020 U+0028 U+FEE1 U+FEFC U+FEB3 U+0029 U+0020 U+0064 U+0065 U+0066` |
| `(abc)` | RTL | `12221` | `U+0028 U+0061 U+0062 U+0063 U+0029` |
| `abc (def ain ghi) jkl` | RTL | `2221122211122211222` | `U+006A U+006B U+006C U+0020 U+0028 U+0067 U+0068 U+0069 U+0020 U+FEC9 U+0020 U+0064 U+0065 U+0066 U+0029 U+0020 U+0061 U+0062 U+0063` |
| `abc (ain def) ain` | LTR | `0000010000001` | `U+0061 U+0062 U+0063 U+0020 U+0028 U+FEC9 U+0020 U+0064 U+0065 U+0066 U+0029 U+0020 U+FEC9` |
| `ain (abc) ain` | RTL | `111222111` | `U+FEC9 U+0020 U+0028 U+0061 U+0062 U+0063 U+0029 U+0020 U+FEC9` |
| `ain [abc] {def}` | RTL | `1112221112221` | `U+007B U+0064 U+0065 U+0066 U+007D U+0020 U+005B U+0061 U+0062 U+0063 U+005D U+0020 U+FEC9` |
| `ain ` + `U+300C` + `abc` + `U+300D` | RTL | `1112221` | `U+300C U+0061 U+0062 U+0063 U+300D U+0020 U+FEC9` |
| `abc <def ain ghi> jkl` (not a pair) | RTL | `2222222211122222222` | `U+0067 U+0068 U+0069 U+003E U+0020 U+006A U+006B U+006C U+0020 U+FEC9 U+0020 U+0061 U+0062 U+0063 U+0020 U+003C U+0064 U+0065 U+0066` |
| `ain (a` + line break + `b) c` (a pair does not cross a line break) | RTL | `111212222` | — |
| `ain (a b) c` | RTL | `111222112` | — |

Two things in the pairing are easy to trip over (run):

- A closing bracket that has no partner is put on the stack like an opening one. A later opening bracket of the
  same kind then pairs with it. `abc )ain def( ghi` in a right-to-left paragraph gets the levels
  `222111122211222`, the same levels as `abc (ain def) ghi`. Without the last bracket, `abc ain def( ghi` gets
  `22211122222222`.
- Only the bracket on top of the stack is tried. In `ain (a [b) c] d` nothing is paired; the levels are
  `1112222222222`.

### Direction marks and controls

| Character | What the code does with it |
|---|---|
| `U+200E` left-to-right mark | Counts as a left-to-right letter in ordering. |
| `U+200F` right-to-left mark | Counts as a right-to-left letter in ordering. |
| `U+061C` Arabic letter mark | Counts as an Arabic letter in ordering. |
| `U+202A–U+202E` (embeddings, overrides and their end) and `U+2066–U+2069` (isolates and their end) | No effect of their own. They are ignored characters (BN) and take the class of a neighbour. |

None of these characters votes for the paragraph direction ([section 2](#2-paragraph-direction)).

Examples (run):

| Text (logical order) | Paragraph | Levels |
|---|---|---|
| `salam abc!` | RTL | `111112221` |
| `salam abc!` + `U+200E` | RTL | `1111122222` |
| `abc salam!` | LTR | `000011110` |
| `abc salam!` + `U+200F` | LTR | `0000111111` |
| `abc ` + `U+061C` + `!` | LTR | `000010` |
| `abc ` + `U+202E` + `def` + `U+202C` + ` ghi` (an override around `def`) | LTR | `0000000000000` |
| `ain ` + `U+202A` + `abc` + `U+202C` + ` ain` | RTL | `111222211` |
| `abc ` + `U+2067` + `ain!` + `U+2069` + ` def` | LTR | `000001000000` |
| `abc ain! def` (the same without the two controls) | LTR | `0000100000` |

### Characters outside the first 65,536 code points

Both halves of a surrogate pair get the same level, and the pair stays in the right internal order after
reordering.

| Text (logical order) | Paragraph | Levels | Drawing order |
|---|---|---|---|
| `ain`, space, `U+D83D U+DE00` (an emoji), space, `ain` | RTL | `111111` | `U+FEC9 U+0020 U+D83D U+DE00 U+0020 U+FEC9` |
| `a`, space, the same emoji, space, `b` | RTL | `222222` | same as the input |
| `ain`, space, `U+D835 U+DC00` (`U+1D400`, a mathematical letter), space, `ain` | RTL | `112211` | `U+FEC9 U+0020 U+D835 U+DC00 U+0020 U+FEC9` |
| `a`, space, `U+D802 U+DD00`, `U+D802 U+DD01` (two letters of `U+10900–U+10901`), space, `b` | LTR | `00111100` | `U+0061 U+0020 U+D802 U+DD01 U+D802 U+DD00 U+0020 U+0062` |
| `ain` + the emoji | RTL | `111` | `U+D83D U+DE00 U+FEC9`; `VisualOrder` gives `[1,2,0]` |

### Step 3: one line

`BidiParagraph.VisualOrder(lineStart, lineEnd)` orders one line. The host decides where lines break.

1. The levels of the line are copied. White space, ignored characters and line breaks at the **end of the line** take the paragraph level. (This is why a space where the host wrapped the line goes to the end side of the line.)
2. From the highest level down to 1, every stretch of characters whose level is at least that level is reversed.
3. A surrogate pair that came out in the wrong internal order is put right.

`lineStart` below 0 becomes 0, `lineEnd` above the length becomes the length. An empty range gives an empty array.

Example (run). A right-to-left paragraph of 36 characters: three Arabic words, `with English`, an Arabic word
and `2026`. In logical order:
`U+0647 U+0630 U+0627 U+0020 U+0646 U+0635 U+0020 U+0637 U+0648 U+064A U+0644 U+0020 U+0077 U+0069 U+0074 U+0068 U+0020 U+0045 U+006E U+0067 U+006C U+0069 U+0073 U+0068 U+0020 U+0648 U+0623 U+0631 U+0642 U+0627 U+0645 U+0020 U+0032 U+0030 U+0032 U+0036`.

- `Levels` is `111111111111222222222222111111112222`.
- The host breaks the line after index 16 (the space after `with`).
- `VisualOrder(0, 17)` is `[16,12,13,14,15,11,10,9,8,7,6,5,4,3,2,1,0]`. The space at index 16 has level 2 in the paragraph but stands at the end of this line, so it takes level 1 and is drawn first (at the far left).
  `VisualLine(0, 17)` in drawing order: `U+0020 U+0077 U+0069 U+0074 U+0068 U+0020 U+FEDE U+FEF3 U+FEEE U+FEC3 U+0020 U+FEBA U+FEE7 U+0020 U+FE8D U+FEAC U+FEEB`.
- `VisualOrder(17, 36)` is `[32,33,34,35,31,30,29,28,27,26,25,24,17,18,19,20,21,22,23]`.
  `VisualLine(17, 36)` in drawing order: `U+0032 U+0030 U+0032 U+0036 U+0020 U+FEE1 U+FE8E U+FED7 U+FEAD U+FE83 U+FEED U+0020 U+0045 U+006E U+0067 U+006C U+0069 U+0073 U+0068`.
- `VisualOrder(-5, 3)` is `[2,1,0]`, `VisualOrder(5, 5)` is `[]`, `VisualOrder(34, 46)` is `[34,35]`.

`ArabicText.ToVisual` treats every `U+000A` as a line end and orders each line. One direction is used for all
lines. Example (run): `salam abc`, line break, `abc salam`, `U+000D U+000A`, `ain (x)` gives, in drawing order,
`U+0061 U+0062 U+0063 U+0020 U+FEE1 U+FEFC U+FEB3 U+000A U+FEE1 U+FEFC U+FEB3 U+0020 U+0061 U+0062 U+0063 U+000A U+0028 U+0078 U+0029 U+0020 U+FEC9`.
The `U+000D` is gone: `VisualLine` leaves out `U+000A`, `U+000D` and every `U+200B`, also a `U+200B` that was in the input
(`a` + `U+200B` + `b` gives `U+0061 U+0062`). `ToVisual(null)` and `ToVisual("")` give `""`.

With `richText = true` the tag characters are ordered with the text but left out of `VisualLine` and
`ToVisual`. Example (run): `salam <b>abc</b> ain` gives `RightToLeft = true`, levels `11111111222222211`,
and in drawing order `U+FEC9 U+0020 U+0061 U+0062 U+0063 U+0020 U+FEE1 U+FEFC U+FEB3`. With `richText = false` the
same text keeps its tag characters as ordinary text:
`U+FEC9 U+0020 U+003C U+0062 U+003E U+0061 U+0062 U+0063 U+003C U+002F U+0062 U+003E U+0020 U+FEE1 U+FEFC U+FEB3`.

### Step 4: mirroring

A bracket that opens in logical order must still look like an opening bracket when its run is drawn from the
right. So a character at an odd level (1) is replaced by its mirror image.

| Member | What it does |
|---|---|
| `Core.MirrorBracketChar(char)` | The mirror of 50 bracket characters: `( ) < > [ ] { } « »`, `U+2329`/`U+232A`, `U+27E6–U+27EF`, `U+3008–U+3011`, `U+3014–U+301B`, `U+FF08`/`U+FF09`, `U+FF3B`/`U+FF3D`, `U+FF5B`/`U+FF5D`, `U+FF5F`/`U+FF60`, `U+FF62`/`U+FF63`. Any other character is returned as it is. |
| `Core.MirrorGlyph377(char)`, `ArabicText.Mirror(char)` | `MirrorBracketChar`, and, while `UiMirrorFullOn` is true, a second table of 378 pairs (private names `MirFrom377` and `MirTo377`): mathematical comparison and set signs, other brackets, single guillemets. 428 characters in all have a mirror. |

`BidiParagraph.Display` applies both tables to every character at level 1 that is not a tag character. The private
`ApplyL4` applies the 50 brackets only; `Core.LabDisplay` and `Core.LabVisual` use that.

| `c` | `MirrorBracketChar(c)` | `MirrorGlyph377(c)` |
|---|---|---|
| `(` `U+0028` | `U+0029` | `U+0029` |
| `<` `U+003C` | `U+003E` | `U+003E` |
| `«` `U+00AB` | `U+00BB` | `U+00BB` |
| `U+300C` | `U+300D` | `U+300D` |
| `U+2264` (less-than or equal) | `U+2264` | `U+2265` |
| `U+2208` (element of) | `U+2208` | `U+220B` |
| `U+2215` | `U+2215` | `U+29F5` |
| `U+2039` | `U+2039` | `U+203A` |
| `a`, `U+201C`, `U+221A`, `U+FD3E` | unchanged | unchanged |

Example (run). `salam (ain) «ain» ain ≤ ain` in a right-to-left paragraph; every character has level 1.

- `Display`, logical order: `U+FEB3 U+FEFC U+200B U+FEE1 U+0020 U+0029 U+FEC9 U+0028 U+0020 U+00BB U+FEC9 U+00AB U+0020 U+FEC9 U+0020 U+2265 U+0020 U+FEC9`.
- `VisualLine`, drawing order: `U+FEC9 U+0020 U+2265 U+0020 U+FEC9 U+0020 U+00AB U+FEC9 U+00BB U+0020 U+0028 U+FEC9 U+0029 U+0020 U+FEE1 U+FEFC U+FEB3`.
- With `UiMirrorFullOn = false` the `U+2264` stays `U+2264`; the brackets and guillemets are still swapped.

A bracket at an even level is not changed: `a (ain) b` in a left-to-right paragraph has the levels `0001000`
and is drawn as `U+0061 U+0020 U+0028 U+FEC9 U+0029 U+0020 U+0062`.

### Hiding format characters

`Core.HideFormatUi369(string)` replaces every hidden format character, and also `U+200E` and `U+200F`, by
`U+200B`. The length does not change. When nothing has to be replaced it returns the same string object.

Example (run): `a U+200C b U+200E c U+202B d U+200B e U+00AD f U+2066 g U+FEFF h U+061C i U+200F j U+200D k U+2060 l U+200A m`
(written here with spaces between the items) becomes the same string with `U+200B` in every one of those places
except `U+200A`, which stays.

---

## 5. Text-box model

A text box needs more than a drawing order. It must know where to draw the caret, which character a click
hits, where the caret goes on an arrow key, and which rectangles to paint for a selection. In mixed-direction
text these questions do not have the obvious answers.

The members of this section are pure arithmetic. They read three arrays that the host fills for its laid-out
text, and they return positions. They never touch the host's objects.

### The arrays and the parameters

All arrays have one entry per character of the display string (the one-to-one shaped string, so an index is
also an index into the logical text).

| Name | Meaning |
|---|---|
| `px[k]` | The x of the left edge of the cell where character `k` is drawn. |
| `pw[k]` | The width of that cell. 0 for a character that takes no space (a mark, the placeholder, a line break). |
| `lv[k]` | The level of character `k` on its line (after step 1 of "one line" in section 4). Only odd or even matters: odd is right-to-left. |
| `a` | Index of the first character of the line. |
| `b` | Index one past the last character of the line. The line is `[a, b)`. |
| `lineEnd` | The largest caret position allowed on this line. Results are limited to `[a, lineEnd]`. The tests pass `b`. |
| `p` | A caret position: an index between characters, `a <= p <= b`. Position `p` is "before character `p`". |
| `nb`, `cur` | A **visual boundary** of the line, `0 .. b - a`. Boundary 0 is the left end of the line, boundary `q` is after the `q`-th cell counted from the left. Cells of width 0 are counted too. `cur = -1` means "work it out from `p`". |
| `x` | A horizontal coordinate in the same unit as `px`. |
| `L`, `lineCount` | Index of the line and number of lines. |
| `paraRtl` | The paragraph direction. |

Some members have the same parameters with the names `a2`, `b2`, `lineEnd2` or `le2`.

Why two numbers for one caret? Where a right-to-left run meets a left-to-right run, one logical position can
be drawn in two places, and two logical positions can be drawn in the same place. The pair (position, visual
boundary) says exactly where the caret is.

### A worked line

The text `salam ab` in a right-to-left paragraph. `Core.LabPenTable(text, 10)` builds the three arrays with
every character 10 wide:

| Index `k` | 0 | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|---|
| Display character | `U+FEB3` seen | `U+FEFC` lam-alef | `U+200B` placeholder | `U+FEE1` meem | `U+0020` space | `a` | `b` |
| `px` | 50 | 45 | 40 | 30 | 20 | 0 | 10 |
| `pw` | 10 | 5 | 5 | 10 | 10 | 10 | 10 |
| `lv` | 1 | 1 | 1 | 1 | 1 | 2 | 2 |

From left to right the line shows: `a`, `b`, space, meem, the two halves of the ligature, seen.

```
x:        0    10    20    30    40   45   50    60
cell:     | a  | b  | sp | meem | ph | la | seen |
index:      5    6    4     3     2    1     0
boundary: 0    1    2    3      4    5    6      7
```

The lam-alef ligature is one drawn shape for two logical characters. The table gives the right half of its cell
to the ligature character (index 1) and the left half to the placeholder (index 2), so the caret can stand in
the middle of the ligature.

All results below were run on this table with `a = 0`, `b = 7`, `lineEnd = 7`.

### Where the caret is drawn

`Core.CaretXCore(px, pw, lv, a, b, p, out x)` gives the x of the caret for position `p`.

It uses the nearest character before `p` on the line that has a width: the caret is at its right edge when that
character is left-to-right and at its left edge when it is right-to-left. When there is no such character it
uses the nearest character at or after `p`: the left edge when it is left-to-right, the right edge when it is
right-to-left.

It returns `false` when the line is empty, when `p` is outside `[a, b]`, or when no character of the line has
a width.

| `p` | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|---|
| x | 60 | 50 | 45 | 40 | 30 | 20 | 10 | 20 |

Positions 5 (after the space) and 7 (after `b`) are drawn at the same x, 20.

`Core.DefaultBoundaryCore(pw, lv, a, b, p)` gives the visual boundary that belongs to the same choice.
It returns `-1` in the cases where `CaretXCore` returns `false`.

| `p` | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|---|
| boundary | 7 | 6 | 5 | 4 | 3 | 2 | 1 | 2 |

`Core.BoundaryXCore(px, pw, lv, a, b, nb, out x)` gives the x of a visual boundary: the left edge of the first
cell with a width at or after the boundary, or else the right edge of the last cell with a width before it.
It returns `false` for an empty line, for `nb` outside `0 .. b - a`, or when no cell has a width.

| `nb` | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|---|
| x | 0 | 10 | 20 | 30 | 40 | 45 | 50 | 60 |

`Core.BoundaryForPosCore(px, pw, lv, a, b, p, x)` answers "which visual boundaries does position `p` have,
and which of them is nearest to `x`". It returns `-1` when there is none.

- Position 5 has two boundaries, 0 and 2. `BoundaryForPosCore(..., 5, x)` gives 0 for `x = 0` and `x = 10`, and 2 for `x = 20` and more.
- Every other position of this line has one boundary.

### Hit testing: from x to a position

`Core.IndexFromXCore(px, pw, lv, a, b, lineEnd, x)` gives the caret position for a click at `x`.

It takes the cell that contains `x`, or the nearest one. A click in the left half of a left-to-right cell gives
the position before the character, in the right half the position after it. For a right-to-left cell it is
the other way round. A click left of all cells gives the outer side of the leftmost cell; right of all cells,
the outer side of the rightmost cell. The result then moves forward over characters of width 0, and is
limited to `[a, lineEnd]`. When no cell has a width the result is `a`.

| x | -5 to 2.5 | 5 to 12.5 | 15, 17.5 | 20, 22.5 | 25 to 32.5 | 35 to 40 | 42.5, 45 | 47.5 to 52.5 | 55 and more |
|---|---|---|---|---|---|---|---|---|---|
| position | 5 | 6 | 7 | 5 | 4 | 3 | 2 | 1 | 0 |

`Core.IndexFromXCore396(px, pw, lv, a, b, lineEnd, x, paraRtl)` is the same inside the line. A click beyond
the last cell on the right gives the logical start of the line in a right-to-left paragraph and the logical
end of the line in a left-to-right paragraph. A click beyond the first cell on the left gives the opposite.
With the switch `UiClickPastEnd396On = false` it is the same as `IndexFromXCore`.

| Click | `paraRtl = false` | `paraRtl = true` | `IndexFromXCore` |
|---|---|---|---|
| `x = -5` | 0 | 7 | 5 |
| `x = 65` | 7 | 0 | 0 |

`Core.VerticalTargetCore(px, pw, lv, a2, b2, le2, x, out nb)` is for the Up and Down keys: the caret keeps its
x and goes to another line. It returns `IndexFromXCore` for the target line and, in `nb`, the boundary of that
position nearest to `x`. For an empty line it returns `a2` and `nb = -1`.

| x | -5, 0 | 5, 10 | 15 | 20 | 25, 30 | 35, 40 | 45 | 50 | 55 and more |
|---|---|---|---|---|---|---|---|---|---|
| (position, boundary) | (5, 0) | (6, 1) | (7, 2) | (5, 2) | (4, 3) | (3, 4) | (2, 5) | (1, 6) | (0, 7) |

### Left and Right keys

The arrow keys move the caret by one cell on the screen, whatever the logical order is.

`Core.MoveStepCore(px, pw, lv, a, b, lineEnd, p, left, cur, out nbOut)` makes one step from visual boundary
`cur` (or from the default boundary of `p` when `cur` is outside `0 .. b - a`). It crosses the next cell in the
direction asked, skipping cells of width 0, and returns the logical position on the far side of that cell. `nbOut` is
the new boundary. It returns `-1` (and `nbOut = -1`) when there is no cell left in that direction.

Walking right from the left edge of the worked line, as (position, boundary):
(5, 0) → (6, 1) → (7, 2) → (4, 3) → (3, 4) → (2, 5) → (1, 6) → (0, 7) → `-1`.

Walking left from the right edge:
(0, 7) → (1, 6) → (2, 5) → (3, 4) → (4, 3) → (5, 2) → (6, 1) → (5, 0) → `-1`.

`Core.LineEdgeEntryCore(px, pw, lv, a2, b2, lineEnd2, rightEdge, out nb)` puts the caret at the left edge
(`rightEdge = false`) or the right edge of a line. On the worked line: left edge gives position 5 and
boundary 0; right edge gives position 0 and boundary 7. For an empty line it returns `-1` with `nb = -1`. When
no cell has a width it returns `a2` with `nb = -1`.

`Core.MoveEdgeCore(paraRtl, left, L, lineCount, a, lineEnd)` says where a step goes when the caret is already
at the end of a line. Left in a right-to-left paragraph and Right in a left-to-right paragraph go to the next
line: the result is `lineEnd + 1`, or `-1` on the last line. The other two cases go to the previous line: the
result is `a - 1`, or `-1` on the first line.

With `a = 10`, `lineEnd = 20` (run):

| `paraRtl` | key | line 0 of 1 | line 0 of 3 | line 1 of 3 | line 2 of 3 |
|---|---|---|---|---|---|
| false | Right | -1 | 21 | 21 | -1 |
| false | Left | -1 | -1 | 9 | 9 |
| true | Right | -1 | -1 | 9 | 9 |
| true | Left | -1 | 21 | 21 | -1 |

`Core.MoveDecideCore(px, pw, lv, a, b, lineEnd, p, left, cur, paraRtl, L, lineCount, out np, out nb)` puts the
two together:

| Return | Meaning | `np` | `nb` |
|---|---|---|---|
| 0 | The caret moved inside the line. | new position | new boundary |
| 1 | There is nowhere to go (start or end of the text). | `p` | the boundary the caret has now |
| 2 | The caret goes to another line. | the position from `MoveEdgeCore` | -1 |

On the worked line as line 0 of 2, right-to-left paragraph (run): Left from `p = 0` returns 0 with `np = 1`,
`nb = 6`. Right from `p = 0` returns 1 with `np = 0`, `nb = 7`. Left from `p = 5`, `cur = 0` returns 2 with
`np = 8`, `nb = -1`. The same on a text of one line returns 1 with `np = 5`, `nb = 0`.

### Backspace at a direction change

`Core.BackspaceTargetCore(px, pw, lv, a, b, lineEnd, p, nb)` looks at the two cells next to visual boundary `nb`.
Each of them gives a logical position. When the two positions differ, the result is the larger one if it is
larger than `p`; in every other case the result is `p`.

On the worked line only boundary 2 (between `b` and the space) changes anything: for `p` from 0 to 6 the result
is 7. A caret drawn right after `ab` then works from position 7, the position after `b`.

### Selection rectangles

`Core.HighlightRunsCore(px, pw, lo, hi, outLo, outHi)` gives the horizontal stretches to paint for the logical
range `[lo, hi)` on one line. A logical range can be several separate stretches on the screen. The stretches
come back sorted from the left in `outLo[i]`, `outHi[i]`; the return value is their number. Cells that touch, or
are no more than 0.5 apart, are merged. Characters of width 0 are skipped.

The two output arrays must be long enough for `hi - lo` entries. The code does not check this.

On the worked line (run): `[0, 7)` gives one stretch 0–60. `[0, 6)` gives two stretches, 0–10 and 20–60.
`[0, 1)` gives 50–60.

### Trailing spaces and marks

`Core.WrapSpacesCore(disp, a, m, pen, wid, out zeroWidth)` is for a line that the host wrapped. `disp` is the
display string, the line is the `m` characters from index `a`, and `pen` and `wid` are the positions and widths
of those `m` characters (index 0 is the first character of the line), before reordering.

When the line does not end with a line break, the spaces at its end (space, `U+00A0`, tab, `U+3000`) get
width 0 and all stand at the position of the first of them. While `UiWrapZeroWidthOn` is true, characters of
width 0 between and after those spaces are passed over and moved with them. The return value is the number of
characters changed; `zeroWidth` is how many of them were not spaces. A line of spaces only is not changed.

| Line | Before | After | Return |
|---|---|---|---|
| `ab` + two spaces | pen `[0,10,20,30]`, wid `[10,10,10,10]` | pen `[0,10,20,20]`, wid `[10,10,0,0]` | 2 |
| `ab`, space, `U+200B`, space, `U+064E` | pen `[0,10,20,30,30,40]`, wid `[10,10,10,0,10,0]` | pen `[0,10,20,20,20,20]`, wid `[10,10,0,0,0,0]` | 4, `zeroWidth = 2` |
| the same with `UiWrapZeroWidthOn = false` | | unchanged | 0 |
| `ab`, space, line break | | unchanged | 0 |
| `a`, `U+00A0`, tab, `U+3000` | pen `[0,10,20,30]` | pen `[0,10,10,10]`, wid `[10,0,0,0]` | 3 |

`Core.CompactMarksCore(disp, a, m, pen, wid, out marks)` is for a host whose font gives Arabic marks a width.
Every Arabic mark gets width 0 and the characters after it move left by the width taken away. It returns the
total width taken away; `marks` is the number of marks on the line.

Example (run): the display string `U+FE91 U+064E U+FEF4 U+0652 U+FE96` with pen `[0,10,14,24,28]` and wid
`[10,4,10,4,10]` becomes pen `[0,10,10,20,20]`, wid `[10,0,10,0,10]`; the return value is 8 and `marks` is 2.

### Building the arrays

`Core.LabPenTable(text, w)` shows how the arrays are meant to be built. It treats the whole text as one line and
gives every character the width `w`. It returns one array of `3 * n` numbers: the `n` values of `px`, then `pw`,
then `lv`.

1. Shape with `ShapeOneToOne`.
2. Compute levels (paragraph direction from `FirstStrongIsArabic`).
3. Width 0 for Arabic marks, the placeholder and line breaks, `w` for everything else. Positions are the running sum in logical order.
4. Apply the end-of-line rule to the levels.
5. Mirror the positions: from the highest level down to 1, inside every stretch of characters with at least that level, each cell is moved to the mirrored place.
6. Split the cell of each lam-alef ligature in two halves (right half for the ligature, left half for the placeholder).

`Core.LabPenTableWrap(text, w, softWrap, markFix)` does the same and also: gives tag characters width 0,
calls `WrapSpacesCore` when `softWrap` is true, and with `markFix = true` gives marks the width 4 and then calls
`CompactMarksCore`.

Example (run): `salam ab` + space. `LabPenTable` gives px `[60,55,50,40,30,10,20,0]`.
`LabPenTableWrap(text, 10, true, false)` gives px `[50,45,40,30,20,0,10,0]` and width 0 for the last space.

A line with marks (run): meem, fatha, reh, sukun, space, `12` gives px `[40,40,30,30,20,0,10]`,
pw `[10,0,10,0,10,10,10]`, lv `[1,1,1,1,1,2,2]`. The caret x for positions 0 to 7 is 50, 40, 40, 30, 30, 20, 10, 20.
`MoveStepCore` to the left from position 0 gives position 2: the step passes the letter and its mark together.

---

## 6. Units

A unit is what one key press or one click covers: one caret step, one word, one paragraph, one Delete.
All positions are indices into the logical text.

`TextUnits` in `src/ArabicRules/TextUnits.cs` is the short way in. The table shows what each of its members calls.

| `TextUnits` member | Calls |
|---|---|
| `CaretStops(text)` | `Core.UiClusterStarts394` |
| `NextCaretStop(text, position)`, `PreviousCaretStop(text, position)` | `Core.UiClusterStarts394` |
| `WordAt(text, index, out start, out end)` | `Core.WordBounds394` |
| `DoubleClickRange(text, index, out start, out end)` | `Core.LabDblBounds395` |
| `ParagraphAt(text, position, out start, out end)` | `Core.UiParagraphBounds393` |
| `PreviousWordStart(text, position)`, `NextWordStart(text, position)` | `Core.UiMoveWordLeft398`, `Core.UiMoveWordRight398` |
| `ForwardDeleteRange(text, position, out start, out end)` | `Core.UiDelClusterCore401`, then `Core.UiJoinerUnitCore396` |
| `BackwardDeleteRange(text, position, out start, out end)` | `Core.UiJoinerUnitCore396` |
| `DragByUnit(text, clicks, unitStart, unitEnd, position, out anchor, out focus)` | `Core.UiUnitDragRange398` |

### Caret stops

`Core.UiClusterStarts394(s)` returns `s.Length + 1` flags. Flag `i` is true when the caret may stand before
character `i`. The first and the last flag are always true. For `null` and `""` it returns `null`.
`Core.LabClusterCount394(s)` counts the units (0 for `null`).

Without a break provider the built-in rule is:

- no stop between the two halves of a surrogate pair;
- no stop before a character that the runtime calls a non-spacing, spacing combining or enclosing mark;
- no stop before `U+200C` and `U+200D`;
- a stop before everything else.

With a break provider ([section 10](#10-host-hooks)) and `UiArrowCluster394On` true, the stops come from the provider.

In both cases one more rule is applied at the end: there is always a stop before a surrogate pair whose code
point is in `U+1F000–U+1FAFF` or `U+E0020–U+E007F`.

Results (run). The second column is without a provider. The third is with `WindowsIcuBreaks.Breaks` as provider
on one Windows machine; those answers come from the system library and can differ on another system.

| Text (logical order) | Stops, built-in | Stops, with the Windows provider |
|---|---|---|
| `marhaba` + space + beh, kaf (12 characters) | 0 2 4 6 8 9 10 11 12 | same |
| `a`, `U+0301`, `b` | 0 2 3 | same |
| lam, alef | 0 1 2 | same |
| beh, `U+200C`, beh | 0 2 3 | same |
| `e`, `U+200D`, `x` | 0 2 3 | same |
| `U+D835 U+DC00`, `U+0301` | 0 3 | same |
| `U+2764 U+FE0F` (a heart and a variation selector) | 0 2 | same |
| `1 U+FE0F U+20E3` (a keycap) | 0 3 | same |
| `x`, an emoji, the same emoji, `y` (6 `char` values) | 0 1 3 5 6 | same |
| `U+D83D U+DC68 U+200D U+D83D U+DC69 U+200D U+D83D U+DC67` (three person emoji joined by `U+200D`) | 0 3 6 8 | same |
| `U+D83D U+DC4D U+D83C U+DFFD` (an emoji and a skin tone) | 0 2 4 | same |
| `U+D83C U+DDF0 U+D83C U+DDFC` (a flag: two regional indicators) | 0 2 4 | same |
| `a`, `U+000D`, `U+000A`, `b` | 0 1 2 3 4 | 0 1 3 4 |
| `U+0E01 U+0E33` (Thai) | 0 1 2 | 0 2 |
| `U+1100 U+1161` (Hangul jamo) | 0 1 2 | 0 2 |
| `U+0915 U+094D U+0937` (Devanagari) | 0 2 3 | 0 3 |
| `U+0BA8 U+0BBF` (Tamil) | 0 2 | same |

An emoji sequence joined by `U+200D`, an emoji with a skin tone and a flag are **not** one unit: the last rule
puts a stop before each emoji of the sequence, with or without a provider.

`TextUnits.NextCaretStop(text, position)` returns the first stop after `position` (the text length at the end).
`TextUnits.PreviousCaretStop(text, position)` returns the last stop before `position` (0 at the start). Both
return 0 for `null` and `""`. For `marhaba` + space + beh, kaf (run): from 0 the next stop is 2; from 1 it is 2;
from 2 it is 4; the previous stop from 3 is 2; from 12 the next stop is 12 and the previous is 11.

### Words

`Core.WordBoundsCore(text, p, out s, out e)` finds the word `[s, e)` at index `p`. `p` is first limited to
`0 .. Length - 1`. It returns `false` for `null` and `""`.

- On a space `U+0020`: the whole run of spaces.
- On a word-break character: that single character.
- Otherwise: everything up to the nearest word-break character on each side.

A word-break character is any white space, and any character that the runtime puts in one of these groups:
punctuation (other, open, close, initial quote, final quote, dash), mathematical symbol, currency symbol,
other symbol. Arabic marks, hidden format characters and surrogate halves never break a word.

`Core.WordBounds394(text, p, out s, out e)` is `WordBoundsCore`, except for scripts written without spaces:
when a break provider is set, `UiWordChrome394On` is true and the character at `p` is in `IsDictScriptUi394`, the
word comes from the provider (kind 1).

`Core.IsDictScriptUi394(char)` is true for `U+0E00–U+0EFF`, `U+1000–U+109F`, `U+1780–U+17FF`, `U+2E80–U+2FDF`,
`U+3040–U+30FF`, `U+31F0–U+31FF`, `U+3400–U+4DBF`, `U+4E00–U+9FFF`, `U+D840–U+D87F`, `U+F900–U+FAFF`, `U+FF66–U+FF9F`.

Results of `WordBoundsCore` (run), written as `start|end`:

| Text | Result per index |
|---|---|
| `hello world` | 0–4: `0\|5`; 5: `5\|6`; 6–11: `6\|11` |
| `foo_bar baz` | 0–6: `0\|7` (the underscore does not break); 7: `7\|8`; 8–11: `8\|11` |
| `don't` | 0–2: `0\|3`; 3: `3\|4`; 4–5: `4\|5` |
| `3.14` | 0: `0\|1`; 1: `1\|2`; 2–4: `2\|4` |
| `hi!` | 0–1: `0\|2`; 2–3: `2\|3` |
| `a` + two spaces + `b` | 0: `0\|1`; 1–2: `1\|3`; 3–4: `3\|4` |
| `a`, tab, `b` | 0: `0\|1`; 1: `1\|2`; 2–3: `2\|3` |
| `ab`, line break, `cd` | 0–1: `0\|2`; 2: `2\|3`; 3–5: `3\|5` |
| `x`, an emoji, `y` (4 `char` values) | all: `0\|4` |
| `ab`, `U+200C`, `cd` | all: `0\|5` |
| `x=1+2` | every character is its own word |
| five Arabic letters, space, two Arabic letters | 0–4: `0\|5`; 5: `5\|6`; 6–8: `6\|8` |
| an Arabic word of 8 characters with two marks inside, space, `ain` | 0–7: `0\|8`; 8: `8\|9`; 9–10: `9\|10` |
| `U+4F60 U+597D U+4E16 U+754C` (four Chinese characters) | all: `0\|4` |

With `WindowsIcuBreaks.Breaks` as provider (run, one Windows machine), `WordBounds394` on the four Chinese
characters gives `0|2` for index 0–1 and `2|4` for index 2–4. On the Thai text
`U+0E2A U+0E27 U+0E31 U+0E2A U+0E14 U+0E35 U+0E04 U+0E23 U+0E31 U+0E1A` it gives `0|6` and `6|10` (without a
provider: `0|10`).

### Double-click

`Core.LabDblBounds395(text, p, out s, out e)` is the word of `WordBounds394` plus the spaces after it, while
`UiWordSpace395On` is true and the word itself does not start with white space. The characters added are:
`U+0020`, `U+0009`, `U+000B`, `U+000C`, `U+000D`, `U+00A0`, `U+1680`, `U+2000–U+200A`, `U+2028`, `U+205F`, `U+3000`.
A line break `U+000A` is not added.

| Text | Result per index (run) |
|---|---|
| `hello world` | 0–4: `0\|6`; 5: `5\|6`; 6–11: `6\|11` |
| `hello` + two spaces + `world` | 0–4: `0\|7`; 5–6: `5\|7`; 7–12: `7\|12` |
| the same with `UiWordSpace395On = false` | 0–4: `0\|5` |
| `ab`, `U+00A0`, `U+2003`, tab, line break, `cd` | 0–1: `0\|5` |
| `ab, cd` | 0–1: `0\|2`; 2 (the comma): `2\|4`; 4–6: `4\|6` |

### Word starts

`Core.UiWordStart398(raw, i)` tells whether a word starts at index `i`: true for a line break `U+000A`; false for
other white space and for the second half of a surrogate pair; true for index 0 when the character there is not
white space; otherwise true when `i` is the
start of the word that `WordBounds394` finds there. Out of range gives `false`.

`Core.UiMoveWordLeft398(raw, p)` returns the nearest word start before `p` (0 when there is none).
`Core.UiMoveWordRight398(raw, p)` returns the nearest word start after `p` (the text length when there is none).

For `hello world` (run) the word starts are 0 and 6. From `p = 0`: left 0, right 6. From `p = 6`: left 0, right 11.
From `p = 7`: left 6, right 11. For `don't` the word starts are 0, 3 and 4.

### Paragraphs

`Core.UiParagraphBounds393(t, p, out s, out e)` gives the paragraph `[s, e)` that holds position `p`: from after
the previous `U+000A` up to and including the next `U+000A`. `p` is limited to `0 .. Length`. `U+000D` is not a
separator. For `null` and `""` it gives 0 and 0.

For `ab`, line break, `cd`, line break, line break, `ef` (run): positions 0–2 give `0|3`, 3–5 give `3|6`,
6 gives `6|7`, 7–9 give `7|9`. For `ab` + `U+000D U+000A` + `cd`: positions 0–3 give `0|4`, 4–6 give `4|6`.

### Dragging by words or paragraphs

`Core.UiUnitDragRange398(raw, kind, gs, ge, p, out a, out fo)` gives the selection while the pointer is dragged
after a double-click (`kind = 2`) or a triple-click (`kind = 3` or more). `[gs, ge)` is the unit that the click
selected and `p` is where the pointer is now. `a` is the fixed end (anchor) and `fo` the moving end (focus).

- `p` before the unit: the anchor is the end of the unit; the focus is the word start before `p` (`UiMoveWordLeft398`), or the start of the paragraph of `p`.
- `p` after the unit (for words: `p > ge`; for paragraphs: `p >= ge`): the anchor is the start of the unit; the focus is the next word start after `p` (`UiMoveWordRight398`), or the end of the paragraph of `p`.
- otherwise: the unit itself.

It returns `false` only for `null` text (then `a = gs`, `fo = ge`). `gs > ge` is swapped.

For `one two three four` with the unit `[4, 7)` (`two`), `kind = 2` (run), as `anchor|focus`:
`p` 0–3: `7|0`; `p` 4–7: `4|7`; `p` 8–13: `4|14`; `p` 14–18: `4|18`.
For `ab`, line break, `cd`, line break, `ef` with the unit `[3, 6)`, `kind = 3`: `p` 0–2: `6|0`; `p` 3–5: `3|6`; `p` 6–8: `3|8`.

### Delete and Backspace

Three helpers decide what belongs together.

**Joiner unit.** `Core.UiJoinerUnitCore396(tx, sp, back, out a, out b)` pairs a joiner (`U+200C` or `U+200D`)
with the character next to it. Forward (`back = false`) it looks at the character at `sp`: a joiner is paired
with the character after it; another character is paired with a joiner right after it. Backward it does the same
with the character before `sp`. The partner must not be white space or a surrogate half
(`Core.UiJoinerPartner396(char)`). It returns `true` when the range `[a, b)` has two characters; otherwise the
range is the single character.

For meem, `U+06CC`, `U+200C`, khah (`U+0645 U+06CC U+200C U+062E`) (run): forward at 1 gives `[1, 3)`, forward
at 2 gives `[2, 4)`; backward at 3 gives `[1, 3)`, backward at 4 gives `[2, 4)`; forward at 0 and 3 give `false`.

**Delete cluster.** `Core.UiDelClusterCore401(tx, p, out a, out b)` finds a letter together with everything
that hangs on it. It returns `true` and `[a, b)` when the character at `p` is followed by at least one mark (or
joiner, see below). It returns `false`, and the caller falls back, when:

- the character at `p` is a surrogate half, a joiner, a variation selector `U+FE00–U+FE0F`, `U+20E3`, or a "break" character (`Core.UiDelBreak401`);
- the character at `p` is itself a mark that hangs on the character before it;
- nothing hangs on it.

While `UiZwnjDelete396On` is true, a joiner next to the first character and joiners between the marks are taken
into the range.

The helpers:

| Member | True for |
|---|---|
| `Core.UiDelBreak401(char)` | Line breaks and control characters, and `U+0000–U+001F`, `U+007F–U+009F`, `U+00AD`, `U+061C`, `U+180E`, `U+200B`, `U+200E–U+200F`, `U+2028–U+202E`, `U+2060–U+206F`, `U+FEFF`, `U+FFF0–U+FFFB`. A cluster never starts or continues over one of these. |
| `Core.UiDelPrepend401(char)` | `U+0600–U+0605`, `U+06DD`, `U+070F`, `U+0890–U+0891`, `U+08E2`. A character after one of these is not treated as a mark. |
| `Core.UiDelMark401(tx, i)` | The character at `i` hangs on the one before it: an Arabic mark (`IsArabicMark`, `U+0897–U+089F`, `U+08CA–U+08D2`), or a character from `U+0300` on that is not a joiner, surrogate half, variation selector, `U+20E3`, break character, hidden format character or Arabic-block character, does not follow a `UiDelPrepend401` character, and is not a caret stop (`UiClusterStarts394`). |

**The two keys.**

`TextUnits.ForwardDeleteRange(text, position, out start, out end)` (the Delete key) tries, in this order: the
delete cluster (while `UiDelCluster401On` is true), the joiner unit (while `UiZwnjDelete396On` is true), one
character or one surrogate pair.

`TextUnits.BackwardDeleteRange(text, position, out start, out end)` (the Backspace key) tries the joiner unit,
then one character or one surrogate pair. It does not use the delete cluster, so it removes one mark at a time.

Both give an empty range (`start = end = position`) when there is nothing to delete.

Results (run), written as `[start, end)`:

| Text (logical order) | `ForwardDeleteRange` | `BackwardDeleteRange` |
|---|---|---|
| `marhaba` + space + beh, kaf | at 0: `[0,2)`; at 1: `[1,2)`; at 2: `[2,4)`; at 4: `[4,6)`; at 6: `[6,8)`; at 8: `[8,9)`; at 12: `[12,12)` | at 0: `[0,0)`; at 1: `[0,1)`; at 2: `[1,2)`; at 3: `[2,3)` |
| lam, fatha, alef | at 0: `[0,2)` | at 2: `[1,2)` |
| `a`, `U+0301`, `b` | at 0: `[0,2)` | at 2: `[1,2)` |
| beh with three marks `U+0628 U+064E U+064F U+0650` | at 0: `[0,4)` | at 4: `[3,4)` |
| beh, shadda, fatha, `U+200C`, beh | at 0: `[0,4)`; at 2: `[2,4)`; at 3: `[3,5)` | at 4: `[2,4)`; at 5: `[3,5)` |
| meem, `U+06CC`, `U+200C`, khah | at 0: `[0,1)`; at 1: `[1,3)`; at 2: `[2,4)` | at 3: `[1,3)`; at 4: `[2,4)` |
| `e`, `U+200D`, `x` | at 0: `[0,2)`; at 1: `[1,3)` | at 2: `[0,2)`; at 3: `[1,3)` |
| `x`, `U+200D`, `U+200D`, `y` | at 0: `[0,3)` | at 2: `[0,2)` |
| an emoji `U+D83D U+DE00`, `U+0301` | at 0: `[0,2)` | at 2: `[0,2)`; at 3: `[2,3)` |
| beh, fatha, line break | at 0: `[0,2)` | — |
| line break, fatha | at 0: `[0,1)`; at 1: `[1,2)` | — |
| `ab` | at 0: `[0,1)` | at 1: `[0,1)` |

With `UiDelCluster401On = false`, Delete on meem, fatha, reh, sukun removes one character at a time
(`[0,1)`, `[1,2)`, ...). With `UiZwnjDelete396On = false`, the joiner units are off and the cluster of
beh, shadda, fatha, `U+200C`, beh is `[0,3)`.

`UiDelMark401` asks `UiClusterStarts394`, so with a break provider the Delete range can be wider. With
`WindowsIcuBreaks.Breaks` (run, one Windows machine), Delete at 0 of `U+0915 U+094D U+0937` removes `[0,3)`;
without a provider it removes `[0,2)`.

A Delete range is not always a whole caret unit. Emoji sequences (run):

| Text | Caret stops | Delete at 0 |
|---|---|---|
| `1 U+FE0F U+20E3` (keycap) | 0 3 | `[0,1)` |
| `U+2764 U+FE0F` | 0 2 | `[0,1)` |
| three person emoji joined by `U+200D` | 0 3 6 8 | `[0,2)`; then the `U+200D` at 2 alone: `[2,3)` |

`Core.LabUiDeleteUnit401(tx, p)` shows which rule gave the range: `"0,2,cluster"`, `"1,3,joiner"`,
`"1,2,orig"` (one character; it does not widen a surrogate pair), `"12,12,none"` (at the end), or `"-"` for a
`null` or empty text or a position out of range.

### Home and End on a wrapped line

When a line was wrapped at a space, that space "hangs" at the end of the line. In mixed-direction text the place
that Home and End should go to is then not always the first or last index of the line.

`Core.UiLineVisual398(lv, lf, n)` returns the drawing order of the `n` characters from index `lf`, as indices
into `lv`. (Unlike `VisualOrder` it reverses down to the lowest odd level only.)
`UiLineVisual398([1,1,1,2,2,1,1], 0, 7)` is `[6,5,3,4,2,1,0]`; with `lf = 2, n = 4` it is `[5,3,4,2]`; levels without
an odd value give the indices in order; `lv = null` gives an array of zeros; `n < 0` gives an empty array.

`Core.UiLineHomeCore398(lv, lf, ce, hangLv, paraRtl)` looks at the line `[lf .. ce]` (both included) and returns
the logical index to use for Home.

- It takes the character drawn at the start side of the line (the right side for `paraRtl = true`, the left side otherwise).
- If that character has the paragraph's direction, the result is its index.
- If not, the line starts, on the screen, with a run of the other direction. The code walks along that run. If the run is the whole line and the hanging space has at least the run's level (`hangLv`), the result is `ce + 1`. Otherwise the result is the far end of that run.
- Bad arguments give `lf`.

Results (run): `[2,2,2,2,2]`, right-to-left paragraph, `hangLv = 2` gives 5; with `hangLv = 1` or `-1` it gives 0.
`[1,1,1,1,2,2,2]` gives 4 in a left-to-right paragraph and 0 in a right-to-left one.
The levels of `salam 123 abc` in a left-to-right paragraph (`111112220000`) give 5, the index of the digit `1`,
which is the character drawn at the left.

`Core.UiSpaceAtParaLevel398(text, si, paraRtl)` guesses, without levels, whether the space at index `si` has the
paragraph's direction: it looks for the nearest letter on each side (a digit after the space counts like the
letter before it) and compares. Bad arguments give `true`.
`("salam abc", 4, true)` gives `true`; `("abc def", 3, true)` gives `false`; `("abc def", 3, false)` gives `true`.

`Core.UiW3Adjust398(starts, lc, L, toStart, text, ds, paraRtl, tgt, lv, lvN)` is the member a host calls. It takes
the position the host would use (`tgt`) and returns the same position or a corrected one.

| Parameter | Meaning |
|---|---|
| `starts` | Index of the first character of every line. |
| `lc` | Number of lines. |
| `L` | The line the caret is on. |
| `toStart` | `true` for Home, `false` for End. |
| `text` | The text. |
| `ds` | The number to add to a line index to get the index of the same character in `text` (0 when they are the same). |
| `paraRtl` | The paragraph direction. |
| `tgt` | The position the host computed. |
| `lv`, `lvN` | Levels per character and how many of them are valid. `lv` may be `null`. |

- **Home** (while `UiW3HomeOppWrap398On` is true and `lv` is not `null`): the result is `UiLineHomeCore398` for the line without its hanging spaces, when that is inside the line and not its first index. Otherwise `tgt`.
- **End** (while `UiW3Gate398On` is true): only when the line ends with a hanging space whose direction is not the paragraph's direction and `tgt` is the start of the next line. Then the result is the index of the first hanging space. Otherwise `tgt`.

Example (run): `hello world foo` wrapped as three lines starting at 0, 6 and 12, in a right-to-left paragraph
(all levels are 2).

| Call | `tgt` | Result |
|---|---|---|
| Home on line 0 | 0 | 5 |
| Home on line 1 | 6 | 11 |
| Home on line 2 (no hanging space) | 12 | 12 |
| End on line 0 | 6 | 5 |
| End on line 1 | 12 | 11 |
| End on line 2 | 15 | 15 |
| Home on line 0 with `UiW3HomeOppWrap398On = false` | 0 | 0 |
| End on line 0 with `UiW3Gate398On = false` | 6 | 6 |
| Home and End on line 0 in a left-to-right paragraph | 0 and 6 | 0 and 6 |

The members `Core.LabUiW3Home398`, `LabUiW3HomeLine398`, `LabUiW3HomeVis398` and `LabUiW3End398` call
`UiW3Adjust398` for a text with one wrap point; see [API.md](API.md).

---

## 7. Undo history

The history is a pair of stacks, one for undo and one for redo. Its classes (`Hist362`, `HistState362`) are
private. One history object is reachable through four public members:

| Member | What it does |
|---|---|
| `Core.LabHistReset()` | Starts a new, empty history. |
| `Core.LabHistRecord(text, a, f)` | Tells the history the current text and selection (`a` anchor, `f` focus). Call it after every change of text or selection. |
| `Core.LabHistStep(undo, cur, a, f)` | Undo (`undo = true`) or redo. `cur`, `a`, `f` are the present text and selection. Returns `"text\|A\|F"` for the state to restore, or `""` when there is nothing to undo or redo. |
| `Core.LabHistCounts()` | `"undo/redo"`: the sizes of the two stacks. |

The rules:

- The first record only remembers the text.
- When a record brings a text that differs from the last one, the **last** text is put on the undo stack, with the last selection seen for it, and the redo stack is emptied. A record with the same text only updates the remembered selection.
- The same text is not put on the undo stack twice in a row.
- Each stack holds at most 100 states; the oldest is dropped.
- A step takes the top state of one stack and puts the present state on the other.
- `null` text counts as `""`.

Example (run). After `LabHistReset()`, record `""`, `"a"`, `"ab"`, `"ab"`, `"abc"`, `"abc d"`, `"abc"`, each
with the caret at the end. `LabHistCounts()` after each record: `0/0`, `1/0`, `2/0`, `2/0`, `3/0`, `4/0`, `5/0`.

| Call | Returns | Counts |
|---|---|---|
| `LabHistStep(true, "abc", 3, 3)` | `"abc d\|5\|5"` | `4/1` |
| `LabHistStep(true, "abc d", 5, 5)` | `"abc\|3\|3"` | `3/2` |
| `LabHistStep(false, "abc", 3, 3)` | `"abc d\|5\|5"` | `4/1` |
| `LabHistRecord("abc x", 1, 5)` | | `5/0` |
| `LabHistStep(false, ...)` | `""` | `5/0` |

Recording 150 different texts leaves `100/0`. Recording `("a",1,1)`, `("a",0,1)`, `("ab",2,2)` and then undoing
returns `"a|0|1"`: the state carries the last selection seen before the text changed.

---

## 8. Pre-shaped text

Some text arrives already prepared for a simple renderer by another tool: its letters are presentation forms,
and often it is stored in drawing order. Shaping and ordering such text again breaks it.

### Recognising it

| Member | True when |
|---|---|
| `Core.HasPresentationForms(s)` | The string has at least two presentation forms. |
| `Core.PreShapedMajority378(s)`, `ArabicText.LooksPreShaped(s)` | The string has at least two presentation forms and more presentation forms than ordinary Arabic letters. (With `UiPreShapedMajorityOn = false`: the same as `HasPresentationForms`.) |

| Text | `PreShapedMajority378` |
|---|---|
| `U+FEB3 U+FEFC` | true |
| `U+FEB3` | false |
| `U+FEB3 U+FEFC` + two ordinary letters | false (true with `UiPreShapedMajorityOn = false`) |
| `U+FEB3 U+FEFC U+FEE1` + two ordinary letters | true |
| `abc`, `null` | false |

### Turning it back into logical text (experimental)

This part is experimental. The switch `UiUnhackOn` is `false` by default and no rule calls the decoder by
itself. The decoder guesses, and it is not an exact inverse of the ordering in section 4.

`Core.DetectVisual371(body, out reversed, out votesRev, out votesLog)` returns `true` when the text has at
least two presentation forms and more of them than ordinary Arabic letters. It then decides whether the text is
in drawing order: every run of two or more presentation forms votes with its first and its last form. A run
that starts with a final or medial form, or ends with an initial or medial form, looks reversed. A run that
starts with an initial form or ends with a final form looks logical. `reversed` is `true` when the reversed
votes are at least as many as the logical votes.

The count in `DetectVisual371` is not the count of `PreShapedMajority378`. Here a presentation form is a
character of `U+FB50–U+FDFF` (except `U+FD3E` and `U+FD3F`) or `U+FE70–U+FEFC`, and an ordinary letter is any
other character of the Arabic blocks (`IsArabicLetter`) that is not a mark and not a hidden format character, so
a tatweel or an Arabic comma counts. Run: for `U+FEB3 U+FEFC U+FEE1`, space, beh, beh, tatweel,
`PreShapedMajority378` is `true` and `DetectVisual371` is `false`. For `U+FDF2 U+FDF2` it is the other way round.

`Core.DecodeVisual371(body, reversed)` turns every presentation form back into its letter (a lam-alef ligature
into two letters). With `reversed = true` it first reverses every line, then reverses back each run of
characters that are not Arabic (so Latin words and numbers read correctly again). It throws for `null`.

Three members put detection and decoding together. Each returns its input when the text is `null`, empty,
longer than 8000 characters, not detected, or detected as logical.

| Member | Tags | Notes |
|---|---|---|
| `Core.UnhackUi371(text)` | not recognised | The plain decoder. |
| `Core.UnhackUi372(text)` | recognised | Works line by line. A line with more Latin letters than Arabic letters is kept in place and only its Arabic runs are reversed. An opening tag, its content and its closing tag move as one piece. |
| `Core.UnhackUi373(text)`, `ArabicText.DecodePreShaped(text)` | recognised | Every character remembers which tags were open around it; after reordering the tags are written again where that changes. While `UiUnhackSymbolsOn` is true, symbols at the edges of a Latin run stay with the Arabic direction and are mirrored back, and a line without presentation forms is left alone. |

Examples (run). The input column is text in drawing order as `ArabicText.ToVisual` produces it.

| Logical text | Input (drawing order) | Result |
|---|---|---|
| `salam abc 123` | `U+0061 U+0062 U+0063 U+0020 U+0031 U+0032 U+0033 U+0020 U+FEE1 U+FEFC U+FEB3` | `DetectVisual371`: true, `reversed = true`, votes 1 and 0. All three decoders give the logical text `U+0633 U+0644 U+0627 U+0645 U+0020 U+0061 U+0062 U+0063 U+0020 U+0031 U+0032 U+0033`. |
| `salam alaykum` | `U+FEE2 U+FEDC U+FEF4 U+FEE0 U+FECB U+0020 U+FEE1 U+FEFC U+FEB3` | votes 3 and 0; all three give the logical text. |
| `salam`, line break, `alaykum 12` | `U+FEE1 U+FEFC U+FEB3 U+000A U+0031 U+0032 U+0020 U+FEE2 U+FEDC U+FEF4 U+FEE0 U+FECB` | all three give the logical text. |
| `marhaba` (with marks) | `U+FE8E U+064B U+FE92 U+064E U+FEA3 U+0652 U+FEAE U+064E U+FEE3` | `UnhackUi373` gives the logical text. |
| `abc salam def ghi jkl` (a left-to-right paragraph) | `U+0061 U+0062 U+0063 U+0020 U+FEE1 U+FEFC U+FEB3 U+0020 U+0064 U+0065 U+0066 U+0020 U+0067 U+0068 U+0069 U+0020 U+006A U+006B U+006C` | `UnhackUi372` and `UnhackUi373` give the logical text. `UnhackUi371` does not: it gives `def ghi jkl salam abc`. |
| `salam (ain) abc!` | `U+0021 U+0061 U+0062 U+0063 U+0020 U+0028 U+FEC9 U+0029 U+0020 U+FEE1 U+FEFC U+FEB3` | `UnhackUi373` gives the logical text. With `UiUnhackSymbolsOn = false` it gives `U+0633 U+0644 U+0627 U+0645 U+0020 U+0029 U+0639 U+0021 U+0061 U+0062 U+0063 U+0020 U+0028`. |
| `salam (ain) abc! 50%` | `U+0061 U+0062 U+0063 U+0021 U+0020 U+0035 U+0030 U+0025 U+0020 U+0028 U+FEC9 U+0029 U+0020 U+FEE1 U+FEFC U+FEB3` | `UnhackUi373` gives `U+0633 U+0644 U+0627 U+0645 U+0020 U+0028 U+0639 U+0029 U+0020 U+0025 U+0061 U+0062 U+0063 U+0021 U+0020 U+0035 U+0030`. This is **not** the logical text: the `%` has moved. |

Text that is shaped but still in logical order is detected as logical and returned unchanged:
`U+FEB3 U+FEFC U+FEE1 U+0020 U+0061 U+0062 U+0063` gives `reversed = false` (votes 0 and 1).
`DecodeVisual371(text, false)` only turns the forms back into letters.

With tags (run). The input is `<color=#ff0000>` + `alaykum` in drawing order + `</color>`, space, `<b>` + `salam` in
drawing order + `</b>`:

- `UnhackUi371` moves the tag characters around with the text and breaks the tags.
- `UnhackUi372` and `UnhackUi373` give `<b>` + `salam` + `</b>`, space, `<color=#ff0000>` + `alaykum` + `</color>`, with the words in logical order.

Things to know (run):

- A tie counts as reversed. Two isolated forms with a space between them, `U+FE8D U+0020 U+FE8F`, give no votes at all (0 and 0), `reversed = true`, and `UnhackUi373` returns `U+0628 U+0020 U+0627`: the two letters change places.
- Ordinary Arabic text is not detected (`DetectVisual371` is `false`) and is returned unchanged.
- A text of 8004 characters is returned unchanged; a text of exactly 8000 characters is decoded.
- Forms that are not in the shaping table stay as they are: `DecodeVisual371` of `U+FDF2 U+FE70 U+FEB3` gives `U+FDF2 U+FE70 U+0633`.
- The switch `UiPairInReversed393On` protects surrogate pairs inside a Latin run. With it, `a`, emoji, emoji, `b`, space, `salam` in drawing order decodes to `salam a` emoji emoji `b` with both pairs whole (`U+D83D U+DE00 U+D83D U+DE00`). With the switch off the result contains `U+D83D U+D83D U+DE00 U+DE00`, which is broken.

---

## 9. Switches

Every switch is a `public static bool` field of `Core`. A switch is global: it changes the behaviour for every
caller in the process. Results that were cached before a switch changed are not thrown away
(see [Host hooks](#10-host-hooks)).

The descriptions say only what can be seen in the code and in the runs.

| Switch | Default | What changes when it is set the other way |
|---|---|---|
| `UiMajorityOn` | true | `false`: `ParaRtlDecide368` uses the first letter only. `abc ` + `salam` becomes left-to-right. |
| `UiJoinOn` | true | `false`: the approximations of [section 3](#the-mode-parameter) are off even with `UiComposeOn`. Ordinary joining is not affected. |
| `UiHideFormatOn` | true | Read only by `LabInputDisplay`. `false`: it does not call `HideFormatUi369`; beh `U+200C` beh stays `U+FE8F U+200C U+FE8F` instead of `U+FE8F U+200B U+FE8F`. |
| `UiJoinInputBase` | true | `false` (with `UiComposeOn`): `mode = 1` and `ShapeOneToOne` no longer write the base-letter form; `mode = 2` still does. `U+06AA` is not affected. |
| `UiWrapZeroWidthOn` | true | `false`: `WrapSpacesCore` stops at a character of width 0 instead of passing over it. |
| `UiTagMajorityOn` | true | Read only by `LabInputPara`. `false`: tags are not skipped; `<b>abc</b> ` + `salam` becomes left-to-right there. |
| `UiJoin370On` | true | `false`: the approximations for `U+06A0`, `U+06AC`, `U+0762`, `U+0763`, `U+06BD`, `U+06CF` are off. |
| `UiUnhackOn` | false | Read only by `LabPreShapedUntouched`, which then returns `false`. The decoder members do not read it. |
| `UiComposeOn` | false | `true`: `mode = 1` and `mode = 2` write approximations for letters without presentation forms ([section 3](#the-mode-parameter)). |
| `UiMirrorFullOn` | true | `false`: `MirrorGlyph377`, `BidiParagraph.Display` and `LabVisualMirror377` mirror the 50 brackets only. |
| `UiUnhackSymbolsOn` | true | `false`: `UnhackUi373` treats symbols like `UnhackUi372` does (only spaces are trimmed from a Latin run, nothing is mirrored back). |
| `UiPreShapedMajorityOn` | true | `false`: `PreShapedMajority378` is the same as `HasPresentationForms`. |
| `UiArabPunct393On` | true | `false`: `U+060C` and `U+066A` are Arabic letters for ordering. `12` + `U+060C` + `34` in a left-to-right paragraph gets the levels `00122` instead of `00000`; `50` + `U+066A` in a right-to-left paragraph gets `221` instead of `222`. |
| `UiPairInReversed393On` | true | `false`: `UnhackUi373` can break two emoji that stand side by side in a Latin run ([section 8](#8-pre-shaped-text)). |
| `UiLetterOnlySide394On` | true | `false`: `HasArabic`, `FirstStrongIsArabic`, `ArabicMajorityUi` and `PreShapedMajority378` use the block test `IsArabicLetter` instead of `IsArabicLetter394`, and `IsOtherLetterUi394` no longer excludes the Arabic blocks. Then `HasArabic` of `U+060C` and of `U+0640` is `true`, and `U+060C` + ` abc` is right-to-left. |
| `UiPuaLetter394On` | true | `false`: `IsArabicLetter394` is `false` for `U+E700–U+E8FF`. |
| `UiArrowCluster394On` | true | `false`: `UiClusterStarts394` does not ask the break provider. |
| `UiWordChrome394On` | true | `false`: `WordBounds394` does not ask the break provider. |
| `UiLtrSymbolsOn` | true | `false`: the private list of symbols is no longer class L. `ain`, space, `U+2160` (a Roman numeral), space, `ain` gets the levels `11111` instead of `11211`. |
| `UiWordSpace395On` | true | `false`: `LabDblBounds395` does not add the spaces after the word. |
| `UiClickPastEnd396On` | true | `false`: `IndexFromXCore396` is the same as `IndexFromXCore`. |
| `UiZwnjDelete396On` | true | `false`: no joiner units in `ForwardDeleteRange`, `BackwardDeleteRange`, `LabUiDeleteUnit401`, and `UiDelClusterCore401` does not take joiners into a cluster. |
| `UiW3Gate398On` | true | `false`: `UiW3Adjust398` does not change the End position. |
| `UiW3HomeOppWrap398On` | true | `false`: `UiW3Adjust398` does not change the Home position. |
| `UiDelCluster401On` | true | `false`: `ForwardDeleteRange` and `LabUiDeleteUnit401` do not use `UiDelClusterCore401`. (`UiDelClusterCore401` itself does not read the switch.) |

---

## 10. Host hooks

Three public static fields of `Core` are not rules.

### `Core.TraceSink`

`System.Action<string, string>`, `null` by default. When it is set, the code calls it with a category and a
message that explains a decision.

In this version only the three decoders of [section 8](#8-pre-shaped-text) write to it, with the category
`"UIUNHACK"`, and each of them at most 20 times per process. Messages look like this (run; the Arabic
characters of the first message are written here as code points in square brackets, and the quoted texts of
the other two, which were the same, are left out):

```
UIUNHACK | reversed votes=1/0 'abc 123 [U+FEE1 U+FEFC U+FEB3]' -> '[U+0633 U+0644 U+0627 U+0645] abc 123'
UIUNHACK | tag-aware reversed votes=1/0 tokens=1 '...' -> '...'
UIUNHACK | v3 tag-carry reversed votes=1/0 chars=11 stacks=1 '...' -> '...'
```

The two quoted texts are the input and the result. In them a `U+000A` is written as `U+00B6`, a `U+000D` as a
space, and a text longer than 70 characters is cut and ends with `U+2026`.

The call is not wrapped in `try`/`catch`.

### `Core.EnableLogging`

A `bool` field, `false` by default. Nothing in the four source files reads it. Setting it to `true` produced no
call to `TraceSink` in the runs.

### `Core.BreakProvider`

`System.Func<string, int, bool[]>`, `null` by default. It lets a host supply the boundaries of user-perceived
characters and of words from a library that knows more scripts. The function gets a text and a kind and must
return `text.Length + 1` flags, `true` where a boundary is. Kind 0 asks for user-perceived characters, kind 1
for words.

- `UiClusterStarts394` calls it with kind 0. The text it passes has every surrogate pair replaced by the single character `U+E000`; the code maps the answer back.
- `WordBounds394` calls it with kind 1 and the original text, and only when the character at the index is in `IsDictScriptUi394`.
- When the provider returns `null`, an array of another length, or throws, the built-in rule is used.

`WindowsIcuBreaks.Breaks` in `src/Optional/WindowsIcuBreaks.cs` is a ready provider for Windows. It asks the
system library `icu.dll`. `WindowsIcuBreaks.IsAvailable()` tells whether that library answers.

```csharp
if (ArabicRules.WindowsIcuBreaks.IsAvailable())
    ArabicRules.Core.BreakProvider = ArabicRules.WindowsIcuBreaks.Breaks;
```

**The results are cached by string object.** `UiClusterStarts394` and `WordBounds394` remember the last string
object they were given and the answer for it. Run: the stops of `a`, `U+0301`, `b` were computed without a
provider (`1011`); then a provider was set; the same string object still gave `1011`, and the same array object;
a new string with equal text gave the provider's answer. So set the provider and the switches before the first
use. The array that `UiClusterStarts394` returns is the cached one; do not write into it.

---

## 11. Limits

Only limits that the code or the runs confirm are listed.

**Ordering**

- Only the levels 0, 1 and 2 exist.
- Explicit direction controls are not applied. Embeddings, overrides and isolates (`U+202A–U+202E`, `U+2066–U+2069`) have no effect of their own; each takes the class of a neighbouring character. The marks `U+200E`, `U+200F` and `U+061C` do work as invisible letters.
- The paragraph direction is decided once for the whole string, not for each line or paragraph inside it. Numbers, neutral characters and bracket pairs do start again after every `U+000A`.
- Classes come from a hand-written list. For a character that the list does not name, the code asks the runtime (`char.IsLetter`, `char.IsDigit`, `char.IsWhiteSpace`, `char.GetUnicodeCategory`). The answer depends on the Unicode tables of that runtime.
- Superscript and subscript digits are neutral: `char.IsDigit` is false for them. In a right-to-left paragraph `ain`, space, `a`, `U+00B2`, space, `ain` gets the levels `112111`, while `a2` in the same place gets `112211`. Decimal digits of other scripts are left-to-right letters, except the fullwidth digits `U+FF10–U+FF19`.
- Bracket pairs: only the characters listed in section 4; a stack of 64; `< >` and `« »` are never paired; an unmatched closing bracket can pair with a later opening one; only the top of the stack is tried.
- A mark is not moved to the other side of its letter. In a right-to-left run it comes before its letter in the drawing-order string.
- `VisualLine` and `ToVisual` drop `U+000D` and every `U+200B`.
- `BidiParagraph.Levels` are paragraph levels. The end-of-line rule is applied inside `VisualOrder`; no public member returns the levels of a wrapped line.

**Direction**

- Hebrew and other right-to-left scripts are ordered right to left inside a line (`U+0590–U+05FF`, `U+0700–U+07FF`, `U+10800–U+10FFF`, `U+1E800–U+1EFFF`), but for the paragraph direction they count as "other letters". A Hebrew-only string is a left-to-right paragraph.
- `U+200F`, `U+200E` and `U+061C` do not vote for the paragraph direction.

**Shaping**

- The table has 223 letters, all in `U+0620–U+08BE`. 148 of them are never changed and 19 are changed in some positions only, because their shapes have no presentation form.
- No joining across a markup tag, except with `ShapeTagAware373`. `BidiParagraph` and `ShapeOneToOne` do not join across a tag.
- The joiner `U+200D` does not make letters join. It breaks joining like `U+200C`.
- Presentation forms that are already in the input are not joined with their neighbours.
- Only six tag names are recognised, and `<b/>` or `<quad/>` are not.

**Units**

- An emoji sequence joined by `U+200D`, an emoji with a skin tone, and a flag are several caret units, with or without a break provider.
- Without a break provider, `U+000D U+000A` is two caret units, and scripts written without spaces are one word.
- A Delete range can be smaller than a caret unit (keycap, emoji with a variation selector, emoji sequences).
- Results of `UiClusterStarts394` and `WordBounds394` are cached by string object and are not refreshed when a switch or the provider changes.

**Pre-shaped text**

- The decoder is experimental and guesses. A tie counts as reversed. It is not an exact inverse of the ordering (see the `50%` example in section 8). Text longer than 8000 characters is returned unchanged.

**General**

- All state is static: switches, hooks, the cache of the last string, work buffers, the one history object. The code has no locks. Use it from one thread at a time.
- The geometry members do not check their arrays for `null` or for length.
- Several `Lab*` members and `DecodeVisual371` throw `NullReferenceException` for a `null` text; [API.md](API.md) says which.
