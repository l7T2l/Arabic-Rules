# ArabicRules: API reference

This file lists every public member of the four source files of the library. What the rules do, with
examples, is explained in [RULES.md](RULES.md).

| Source file | Public types |
|---|---|
| `src/ArabicRules/ArabicText.cs` | [`ArabicText`](#arabictext), [`BidiParagraph`](#bidiparagraph) |
| `src/ArabicRules/TextUnits.cs` | [`TextUnits`](#textunits) |
| `src/Optional/WindowsIcuBreaks.cs` | [`WindowsIcuBreaks`](#windowsicubreaks) |
| `src/ArabicRules/Core.cs` | [`Core`](#core) |

All types are in the namespace `ArabicRules`. Every member is `static`, except the members of `BidiParagraph`.

Contents:

- [How to read this file](#how-to-read-this-file)
- [ArabicText](#arabictext)
- [BidiParagraph](#bidiparagraph)
- [TextUnits](#textunits)
- [WindowsIcuBreaks](#windowsicubreaks)
- [Core](#core)
  - [1. Characters](#1-characters)
  - [2. Paragraph direction](#2-paragraph-direction)
  - [3. Shaping](#3-shaping)
  - [4. Ordering](#4-ordering)
  - [5. Text-box model](#5-text-box-model)
  - [6. Units](#6-units)
  - [7. Undo history](#7-undo-history)
  - [8. Pre-shaped text](#8-pre-shaped-text)
  - [9. Switches](#9-switches)
  - [10. Host hooks](#10-host-hooks)
  - [Lab members](#lab-members)
- [Exceptions](#exceptions)

## How to read this file

- Signatures are copied from the code.
- **Logical order** is typing order: the order of the characters in the string you store. **Drawing order** is
  the order for a renderer that draws the first character of a string at the left and the next one to its right.
  Strings are in logical order unless the text says "drawing order".
- Indices, positions and lengths count `char` values (UTF-16). A character outside the first 65,536 code points
  takes two of them (a surrogate pair).
- A range written `[s, e)` starts at index `s` and ends before index `e`.
- A code point is written `U+0633`.
- A **recognised tag** is a markup tag that `Core.HasUnityTags370` recognises ([RULES.md, section 2](RULES.md#2-paragraph-direction)).
- The **placeholder** is the character `U+200B`. It stands for the alef of a lam-alef pair in text that was shaped
  without changing its length.
- A **mark** is a character drawn on top of or under the letter before it.
- Many member names end in a number. [RULES.md](RULES.md#how-to-read-this-file) says what that number is.
- A special result (`null`, `-1`, `NaN`, an empty string or array) is listed only where it was read in the code or
  seen when the code was run on the .NET Framework 4 runtime.

---

## ArabicText

```csharp
public static class ArabicText
```

The short entry points for displaying text, in `src/ArabicRules/ArabicText.cs`. Every member calls `Core`.

#### HasArabic

```csharp
public static bool HasArabic(string text)
```

- `text`: the text to test.
- Returns `Core.HasArabic(text)`: `true` when the text has at least one Arabic letter. `false` for `null` and `""`.

#### IsRightToLeft

```csharp
public static bool IsRightToLeft(string text)
public static bool IsRightToLeft(string text, bool richText)
```

- `text`: the text.
- `richText`: `true` when the text carries markup tags; the characters of recognised tags then do not vote.
- Returns `Core.ParaRtlDecide368(text, false)` and `Core.ParaRtlDecide368(text, richText)`: `true` for a right-to-left
  paragraph. `false` for `null` and `""`.
- Rule: [RULES.md, section 2](RULES.md#2-paragraph-direction).

#### Shape

```csharp
public static string Shape(string text)
public static string Shape(string text, bool richText)
```

- `text`: the text.
- `richText`: `true` to copy recognised tags unchanged. Letters then do not join across a tag.
- Returns `Core.ShapeTagAware(text, false)` and `Core.ShapeTagAware(text, richText)`: the shaped text in logical order.
  A lam-alef pair becomes one character, so the result can be shorter than the input.
- Returns the input itself for `null` and `""`.
- Rule: [RULES.md, section 3](RULES.md#3-shaping).

#### ShapeKeepLength

```csharp
public static string ShapeKeepLength(string text)
```

- `text`: the text.
- Returns `Core.ShapeOneToOne(text)`: the shaped text with one output character for every input character. The alef of
  a lam-alef pair becomes `Placeholder`. Tags are not recognised.
- Returns the input itself for `null` and `""`.

#### Placeholder

```csharp
public const char Placeholder = Core.InputPlaceholder361;
```

The character `U+200B`.

#### ToVisual

```csharp
public static string ToVisual(string text)
public static string ToVisual(string text, bool richText)
```

- `text`: the text, already broken into lines with `U+000A`.
- `richText`: `true` when the text carries markup tags. The first form is `ToVisual(text, false)`.
- Returns the text shaped, ordered line by line and mirrored, in drawing order. It builds
  `new BidiParagraph(text, richText)`, so one paragraph direction is used for all lines, and joins the
  `VisualLine` of every line with `U+000A`.
- Left out of the result: every `U+000D`, every `U+200B` (also one that was in the input), and, with
  `richText = true`, the characters of recognised tags.
- Returns `""` for `null` and `""`.
- Rule: [RULES.md, section 4](RULES.md#4-ordering).

Example (run). Input, logical order: `U+0633 U+0644 U+0627 U+0645 U+0020 U+0061 U+0062` (an Arabic word, a space,
`ab`). Result, drawing order: `U+0061 U+0062 U+0020 U+FEE1 U+FEFC U+FEB3`.

#### Mirror

```csharp
public static char Mirror(char c)
```

- `c`: a character.
- Returns `Core.MirrorGlyph377(c)`: the character to draw in place of `c` inside right-to-left text, or `c` itself when
  it has no mirror. `Mirror('(')` is `)`; `Mirror('a')` is `a`.

#### LooksPreShaped

```csharp
public static bool LooksPreShaped(string text)
```

- `text`: the text to test.
- Returns `Core.PreShapedMajority378(text)`: `true` when the text has at least two Arabic presentation forms and more
  presentation forms than ordinary Arabic letters. `false` for `null` and `""`.
- Rule: [RULES.md, section 8](RULES.md#8-pre-shaped-text).

#### DecodePreShaped

```csharp
public static string DecodePreShaped(string text)
```

- `text`: text that another tool shaped and put in drawing order.
- Returns `Core.UnhackUi373(text)`: the text turned back into logical order with ordinary letters. Experimental; see
  [RULES.md, section 8](RULES.md#8-pre-shaped-text) for what it gets wrong.
- Returns the input itself when the text is `null`, empty, longer than 8000 characters, not detected as pre-shaped, or
  detected as being in logical order.

---

## BidiParagraph

```csharp
public sealed class BidiParagraph
```

One paragraph prepared for a host that wraps lines itself, in `src/ArabicRules/ArabicText.cs`. The host wraps
`Display`, then asks for the drawing order of each line. Rule: [RULES.md, section 4](RULES.md#4-ordering).

#### Constructors

```csharp
public BidiParagraph(string text) : this(text, false, Core.ParaRtlDecide368(text, false)) { }
public BidiParagraph(string text, bool richText) : this(text, richText, Core.ParaRtlDecide368(text, richText)) { }
public BidiParagraph(string text, bool richText, bool rightToLeft)
```

- `text`: the logical text. `null` is taken as `""`.
- `richText`: `true` to recognise markup tags. Tag characters are then ignored by the ordering rules, and `IsTag` is
  `true` for them.
- `rightToLeft`: the paragraph direction, given by the host. The first two forms take it from
  `Core.ParaRtlDecide368`.

The constructor shapes with `Core.ShapeOneToOne`, computes the levels and mirrors. Letters do not join across a tag.

#### Text

```csharp
public readonly string Text;
```

The text given to the constructor; `""` when `null` was given.

#### Display

```csharp
public readonly string Display;
```

The characters to draw, in logical order: joining forms applied, and every character at level 1 that has a mirror
image replaced by it (tag characters are not replaced). It has the same length and the same indices as `Text`.

#### RightToLeft

```csharp
public readonly bool RightToLeft;
```

The paragraph direction that was used. `false` for `new BidiParagraph(null)`.

#### Levels

```csharp
public readonly byte[] Levels;
```

One level per character of `Display`: 0, 1 or 2 (see [RULES.md, section 4](RULES.md#4-ordering)). The length is 0 for
an empty text. These are the levels of the paragraph; the rule for the end of a line is applied inside `VisualOrder`.
The field holds the object's own array, not a copy.

#### IsTag

```csharp
public bool IsTag(int index)
```

- `index`: an index into `Display`.
- Returns `true` when the paragraph was built with `richText = true` and the character belongs to a recognised tag.
  `false` for an index outside the text and for a paragraph built with `richText = false`.

#### VisualOrder

```csharp
public int[] VisualOrder(int lineStart, int lineEnd)
```

- `lineStart`, `lineEnd`: the line `[lineStart, lineEnd)`, as indices into `Display`. `lineStart` below 0 becomes 0;
  `lineEnd` above the length becomes the length.
- Returns a new array with the indices of the line in drawing order, the leftmost character first.
- Returns an empty array when the range is empty or reversed.

#### VisualLine

```csharp
public string VisualLine(int lineStart, int lineEnd)
```

- `lineStart`, `lineEnd`: as for `VisualOrder`.
- Returns the characters of the line in drawing order. `U+000A`, `U+000D`, the placeholder `U+200B` and tag characters
  are left out.
- Returns `""` when the range is empty.

Example (run). `new BidiParagraph(text)` for the logical text `U+0633 U+0644 U+0627 U+0645 U+0020 U+0061 U+0062`:

| Member | Value |
|---|---|
| `Display` (logical order) | `U+FEB3 U+FEFC U+200B U+FEE1 U+0020 U+0061 U+0062` |
| `RightToLeft` | `true` |
| `Levels` | `1 1 1 1 1 2 2` |
| `VisualOrder(0, 7)` | `[5, 6, 4, 3, 2, 1, 0]` |
| `VisualLine(0, 7)` (drawing order) | `U+0061 U+0062 U+0020 U+FEE1 U+FEFC U+FEB3` |
| `IsTag(0)` | `false` |

---

## TextUnits

```csharp
public static class TextUnits
```

The short entry points for editing text, in `src/ArabicRules/TextUnits.cs`. All positions are indices into the
logical text. Rule: [RULES.md, section 6](RULES.md#6-units).

#### CaretStops

```csharp
public static bool[] CaretStops(string text)
```

- `text`: the text.
- Returns `Core.UiClusterStarts394(text)`: `text.Length + 1` flags. Flag `i` is `true` when the caret may stand
  before character `i`; the last flag is the end of the text. The first and the last flag are always `true`.
- Returns `null` for `null` and `""`.
- The array is a cached one that the library keeps. Do not write into it.

#### NextCaretStop

```csharp
public static int NextCaretStop(string text, int position)
```

- `text`: the text. `position`: a caret position.
- Returns the first caret stop after `position`.
- Returns `text.Length` when `position` is at or after the end. Returns 0 when `position` is below 0.
  Returns 0 for `null` and `""`.

#### PreviousCaretStop

```csharp
public static int PreviousCaretStop(string text, int position)
```

- `text`: the text. `position`: a caret position.
- Returns the last caret stop before `position`.
- Returns 0 when `position` is 0 or less. Returns `text.Length` when `position` is above `text.Length`.
  Returns 0 for `null` and `""`.

#### WordAt

```csharp
public static bool WordAt(string text, int index, out int start, out int end)
```

- `text`: the text. `index`: the index of a character; it is limited to `0 .. text.Length - 1`.
- `start`, `end`: the word, the run of spaces or the single punctuation character `[start, end)` that holds the character.
- Returns `Core.WordBounds394(text, index, out start, out end)`. `false`, with `start = end = 0`, for `null` and `""`.

#### DoubleClickRange

```csharp
public static bool DoubleClickRange(string text, int index, out int start, out int end)
```

- `text`, `index`: as for `WordAt`.
- `start`, `end`: the word of `WordAt` plus the spaces after it.
- Returns `Core.LabDblBounds395(text, index, out start, out end)`. `false`, with `start = end = 0`, for `null` and `""`.

#### ParagraphAt

```csharp
public static void ParagraphAt(string text, int position, out int start, out int end)
```

- `text`: the text. `position`: a caret position; it is limited to `0 .. text.Length`.
- `start`, `end`: the paragraph `[start, end)` that holds the position, from after the previous `U+000A` up to and
  including the next `U+000A`. Both are 0 for `null` and `""`.
- Calls `Core.UiParagraphBounds393`.

#### PreviousWordStart

```csharp
public static int PreviousWordStart(string text, int position)
```

- `text`: the text. `position`: a caret position.
- Returns `Core.UiMoveWordLeft398(text, position)`: the start of the nearest word before `position`; 0 when there is
  none; 0 for `null`.

#### NextWordStart

```csharp
public static int NextWordStart(string text, int position)
```

- `text`: the text. `position`: a caret position.
- Returns `Core.UiMoveWordRight398(text, position)`: the start of the nearest word after `position`; `text.Length`
  when there is none; 0 for `null`.

#### ForwardDeleteRange

```csharp
public static void ForwardDeleteRange(string text, int position, out int start, out int end)
```

- `text`: the text. `position`: the caret position.
- `start`, `end`: the range `[start, end)` that the Delete key removes. It is the first of these that applies:
  the delete cluster of `Core.UiDelClusterCore401` (while `Core.UiDelCluster401On` is true), the joiner unit of
  `Core.UiJoinerUnitCore396` (while `Core.UiZwnjDelete396On` is true), one character or one surrogate pair.
- The range is empty (`start = end = position`) when the text is `null` or empty, or `position` is below 0 or at or
  after the end.

#### BackwardDeleteRange

```csharp
public static void BackwardDeleteRange(string text, int position, out int start, out int end)
```

- `text`: the text. `position`: the caret position.
- `start`, `end`: the range `[start, end)` that the Backspace key removes: the joiner unit of
  `Core.UiJoinerUnitCore396` (while `Core.UiZwnjDelete396On` is true), or else one character or one surrogate pair.
- The range is empty (`start = end = position`) when the text is `null` or empty, or `position` is 0 or less, or
  above `text.Length`.

#### DragByUnit

```csharp
public static void DragByUnit(string text, int clicks, int unitStart, int unitEnd, int position, out int anchor, out int focus)
```

- `text`: the text.
- `clicks`: 3 or more to grow the selection by paragraphs; any smaller value grows it by words.
- `unitStart`, `unitEnd`: the range that the double-click or triple-click selected. They are swapped when
  `unitStart` is larger than `unitEnd`.
- `position`: where the pointer is now; it is limited to `0 .. text.Length`.
- `anchor`: the fixed end of the selection. `focus`: the moving end.
- Calls `Core.UiUnitDragRange398` and drops its return value. For a `null` text, `anchor = unitStart` and
  `focus = unitEnd`.

Examples (run):

| Call | Result |
|---|---|
| `WordAt("hello world", 7, ...)` | `true`, `[6, 11)` |
| `DoubleClickRange("hello world", 1, ...)` | `true`, `[0, 6)` |
| `PreviousWordStart("hello world", 7)` | 6 |
| `NextWordStart("hello world", 7)` | 11 |
| `NextWordStart("hello world", 0)` | 6 |
| `ParagraphAt` for `ab`, `U+000A`, `cd`, `U+000A`, `ef` at position 4 | `[3, 6)` |
| `ForwardDeleteRange` at 0 of `U+0645 U+064E U+0631 U+0652` (a letter, a mark, a letter, a mark) | `[0, 2)` |
| `BackwardDeleteRange` at 2 of the same text | `[1, 2)` |

---

## WindowsIcuBreaks

```csharp
public static class WindowsIcuBreaks
```

An optional provider of text boundaries, in `src/Optional/WindowsIcuBreaks.cs`. The header of the file marks it as
optional and Windows only. It calls the functions `ubrk_open`, `ubrk_first`, `ubrk_next` and `ubrk_close` of the
system library `icu.dll`, with the locale `"en_US"`. How it is plugged in: [RULES.md, section 10](RULES.md#10-host-hooks).

#### IsAvailable

```csharp
public static bool IsAvailable()
```

Returns `Breaks("a", 0) != null`: `true` when the library is present and answers.

#### Breaks

```csharp
public static bool[] Breaks(string text, int kind)
```

- `text`: the text.
- `kind`: 0 for user-perceived characters, 1 for words. The value is passed to `ubrk_open` as it is; the code does not
  check it.
- Returns `text.Length + 1` flags, `true` at every boundary the library reports. Run on one Windows machine:
  `Breaks("ab", 0)` gives `true true true`; `Breaks("ab", 1)` gives `true false true`.
- Returns `null` when the text is `null` or empty; when the library cannot be loaded (after that, every later call
  returns `null` without trying again); when the library reports an error or gives no iterator (run:
  `Breaks("ab", 7)` is `null`); and when any other exception is caught.

The signature fits `Core.BreakProvider`:

```csharp
ArabicRules.Core.BreakProvider = ArabicRules.WindowsIcuBreaks.Breaks;
```

---

## Core

```csharp
public static partial class Core
```

The rule set, in `src/ArabicRules/Core.cs`. A second part of the class in `src/ArabicRules/ArabicText.cs` has only
`internal` members. `Core` has no public nested types. All of its public members are `static`.

The groups below follow the sections of [RULES.md](RULES.md).

### 1. Characters

Rules: [RULES.md, section 1](RULES.md#1-characters). `c` is the character to test, `s` the string to test.

| Signature | Returns |
|---|---|
| `public static bool IsArabicLetter(char c)` | `true` for a character of the Arabic blocks, the digits `U+0660–U+0669` and `U+06F0–U+06F9` excepted. This is a block test: it is also `true` for marks, Arabic punctuation, the tatweel `U+0640` and presentation forms. |
| `public static bool IsArabicLetter394(char c)` | `true` for an Arabic letter (the 19 ranges listed in RULES.md). With `UiPuaLetter394On = false` it is `false` for `U+E700–U+E8FF`. |
| `public static bool IsArabicMark(char c)` | `true` for an Arabic mark. |
| `public static bool IsPresentationForm(char c)` | `true` for an Arabic presentation form: `U+FB50–U+FD3D`, `U+FD40–U+FDEF`, `U+FE70–U+FEFE`. |
| `public static bool IsArabicBlockUi394(char c)` | `true` for any character of `U+0600–U+06FF`, `U+0750–U+077F`, `U+08A0–U+08FF`, `U+FB50–U+FDFF`, `U+FE70–U+FEFF`, `U+E700–U+E8FF`. |
| `public static bool IsOtherLetterUi394(char c)` | `true` when `char.IsLetter(c)` is true and, while `UiLetterOnlySide394On` is true, `IsArabicBlockUi394(c)` is false. |
| `public static bool HasArabic(string s)` | `true` when at least one character is an Arabic letter (`IsArabicLetter394`; with `UiLetterOnlySide394On = false`, a character for which `IsArabicLetter` is true that is not a mark and not a hidden format character). `false` for `null` and `""`. |

### 2. Paragraph direction

Rules: [RULES.md, section 2](RULES.md#2-paragraph-direction). `text` is the text; `rich` is `true` to skip the
characters of recognised tags.

| Signature | Returns |
|---|---|
| `public static bool FirstStrongIsArabic(string text, bool rich)` | `true` when the first letter of the text is an Arabic letter. `false` when the first letter belongs to another script, when there is no letter, and for `null` and `""`. |
| `public static bool ArabicMajorityUi(string text, bool rich)` | `true` when the text has more Arabic letters than letters of other scripts. A tie is `false`. `false` for `null` and `""`. |
| `public static bool ParaRtlDecide368(string text, bool rich)` | The paragraph direction, `true` for right-to-left: `FirstStrongIsArabic(text, rich)`, or else, while `UiMajorityOn` is true, `ArabicMajorityUi(text, rich)`. |
| `public static bool HasUnityTags370(string s)` | `true` when the string `s` has at least one recognised tag. It recognises rich-text tags in the Unity style: `b`, `i`, `size`, `color`, `material`, `quad`. `false` for `null` and `""`. |

### 3. Shaping

Rules: [RULES.md, section 3](RULES.md#3-shaping). `text` is the text in logical order, and the result is in logical
order too. Every member of this group returns the input itself for `null` and `""`.

`mode` is 0, 1 or 2 ([RULES.md, "The mode parameter"](RULES.md#the-mode-parameter)). The code tests `mode > 0` and
`mode >= 2`, so a value below 1 works like 0 and a value above 2 works like 2. With the default switches all values
give the same result.

`rich` is `true` to recognise markup tags. With `rich = false`, or for a text without the character `<`, the three
tag-aware members return `ShapeLogicalArabicEx(text, mode)`.

| Signature | Returns |
|---|---|
| `public static string ShapeLogicalArabicEx(string text, int mode)` | The shaped text. A lam-alef pair becomes one character, so the result can be shorter than the input. In `mode = 2` with `UiComposeOn = true` it can be longer. |
| `public static string ShapeTagAware(string text, bool rich)` | `ShapeTagAwareEx(text, rich, 0)`. |
| `public static string ShapeTagAwareEx(string text, bool rich, int mode)` | Recognised tags are copied unchanged; each piece of text between tags is shaped on its own, so letters do not join across a tag. A piece without Arabic letters is copied as it is. |
| `public static string ShapeTagAware373(string text, bool rich, int mode)` | The tags are taken out, the text is shaped as one piece, and the tags are put back. Letters join across a tag. |
| `public static string ShapeOneToOne(string text)` | The shaped text with the same length as the input: the alef of a lam-alef pair becomes `InputPlaceholder361`. It works like `mode = 1`. Tags are not recognised. |

```csharp
public const char InputPlaceholder361 = '\u200B';
```

The placeholder character, `U+200B`.

### 4. Ordering

Rules: [RULES.md, section 4](RULES.md#4-ordering).

The members that compute classes and levels and reorder a line are private. They are reached through
[`BidiParagraph`](#bidiparagraph), [`ArabicText.ToVisual`](#tovisual) and some of the [Lab members](#lab-members).
The public members of this area are:

| Signature | Returns |
|---|---|
| `public static char MirrorBracketChar(char c)` | The mirror image of `c` for 50 bracket characters (`( ) < > [ ] { } « »` and the other brackets listed in RULES.md). Any other character is returned as it is. |
| `public static char MirrorGlyph377(char c)` | `MirrorBracketChar(c)` when that differs from `c`. Otherwise, while `UiMirrorFullOn` is true, the partner of `c` in a second table of 378 pairs. Otherwise `c`. |
| `public static string HideFormatUi369(string s)` | A string of the same length in which every hidden format character, and also `U+200E` and `U+200F`, is replaced by `U+200B`. The same string object when nothing has to be replaced. The input itself for `null` and `""`. |

### 5. Text-box model

Rules: [RULES.md, section 5](RULES.md#5-text-box-model). These members are arithmetic on arrays that the host fills.
They do not check the arrays for `null` or for length.

Parameters shared by the members of this group:

| Name | Meaning |
|---|---|
| `px` | `px[k]` is the x of the left edge of the cell where character `k` is drawn. |
| `pw` | `pw[k]` is the width of that cell; 0 for a character that takes no space. |
| `lv` | `lv[k]` is the level of character `k` on its line. An odd level means right-to-left. |
| `a`, `a2` | Index of the first character of the line. |
| `b`, `b2` | Index one past the last character of the line. The line is `[a, b)`. It is empty when `b <= a`. |
| `lineEnd`, `lineEnd2`, `le2` | The largest caret position allowed on the line. Returned positions are limited to `[a, lineEnd]`. |
| `p` | A caret position on the line, `a <= p <= b`. |
| `nb`, `cur`, `nbOut` | A visual boundary of the line, from 0 (the left end) to `b - a` (the right end). |
| `x` | A horizontal coordinate in the unit of `px`. |
| `paraRtl` | The paragraph direction, `true` for right-to-left. |
| `left` | `true` for the Left key, `false` for the Right key. |
| `L`, `lineCount` | The index of the line and the number of lines. |

The arrays have one entry per character of the display string, and `a`, `b`, `p` are indices into them.

#### CaretXCore

```csharp
public static bool CaretXCore(float[] px, float[] pw, byte[] lv, int a, int b, int p, out float x)
```

- `x`: the x at which to draw the caret for position `p`.
- Returns `true` when `x` was found.
- Returns `false`, with `x = 0`, when the line is empty, when `p` is outside `[a, b]`, or when no character of the
  line has a width.

#### DefaultBoundaryCore

```csharp
public static int DefaultBoundaryCore(float[] pw, byte[] lv, int a, int b, int p)
```

- Returns the visual boundary at which `CaretXCore` draws the caret for position `p`.
- Returns `-1` in the cases where `CaretXCore` returns `false`.

#### BoundaryXCore

```csharp
public static bool BoundaryXCore(float[] px, float[] pw, byte[] lv, int a, int b, int nb, out float x)
```

- `x`: the x of visual boundary `nb`: the left edge of the first cell with a width at or after the boundary, or else the
  right edge of the last cell with a width before it.
- Returns `false`, with `x = 0`, when the line is empty, when `nb` is outside `0 .. b - a`, or when no cell has a width.

#### BoundaryForPosCore

```csharp
public static int BoundaryForPosCore(float[] px, float[] pw, byte[] lv, int a, int b, int p, float x)
```

- Returns the visual boundary that belongs to position `p` and is nearest to `x`. A position at a change of direction
  can have two boundaries.
- Returns `-1` when the line is empty or no boundary belongs to `p`.

#### IndexFromXCore

```csharp
public static int IndexFromXCore(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, float x)
```

- Returns the caret position for a click at `x`, limited to `[a, lineEnd]`.
- Returns `a` when no character of the line has a width.

#### IndexFromXCore396

```csharp
public static int IndexFromXCore396(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, float x, bool paraRtl)
```

- Returns the same as `IndexFromXCore` for an `x` inside the cells of the line.
- For an `x` to the right of all cells it returns `a` when `paraRtl` is true and the end of the line when it is false.
  For an `x` to the left of all cells it returns the opposite. "The end of the line" is `lineEnd`, limited to `[a, b]`.
- Returns `a` when no character of the line has a width.
- With `UiClickPastEnd396On = false` it returns `IndexFromXCore(px, pw, lv, a, b, lineEnd, x)`.

#### VerticalTargetCore

```csharp
public static int VerticalTargetCore(float[] px, float[] pw, byte[] lv, int a2, int b2, int le2, float x, out int nb)
```

- `a2`, `b2`, `le2`: the line the caret goes to. `x`: the x the caret keeps.
- Returns `IndexFromXCore` for that line.
- `nb`: `BoundaryForPosCore` for the returned position and `x`; it can be `-1`.
- For an empty line it returns `a2` with `nb = -1`.

#### MoveStepCore

```csharp
public static int MoveStepCore(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, bool left, int cur, out int nbOut)
```

- `p`: the present caret position. `cur`: the present visual boundary. When `cur` is below 0 or above `b - a`, the code
  uses `DefaultBoundaryCore` for `p`.
- Returns the caret position after one step across the next cell that has a width, limited to `[a, lineEnd]`. A result
  that stands before characters of width 0 moves forward over them.
- `nbOut`: the new visual boundary.
- Returns `-1`, with `nbOut = -1`, when the line is empty, when no boundary is found for `p`, or when no cell with a
  width is left in that direction.

#### LineEdgeEntryCore

```csharp
public static int LineEdgeEntryCore(float[] px, float[] pw, byte[] lv, int a2, int b2, int lineEnd2, bool rightEdge, out int nb)
```

- `rightEdge`: `true` to put the caret at the right edge of the line, `false` for the left edge.
- Returns the caret position at the outer side of the outermost cell that has a width, limited to `[a2, lineEnd2]`.
- `nb`: the visual boundary of that place.
- For an empty line it returns `-1` with `nb = -1`. When no cell has a width it returns `a2` with `nb = -1`.

#### MoveEdgeCore

```csharp
public static int MoveEdgeCore(bool paraRtl, bool left, int L, int lineCount, int a, int lineEnd)
```

- Says where a step goes that leaves the line. `a` and `lineEnd` are those of line `L`.
- A step towards the next line (Left in a right-to-left paragraph, Right in a left-to-right one) returns `lineEnd + 1`,
  or `-1` on the last line.
- A step towards the previous line returns `a - 1`, or `-1` on the first line.

#### MoveDecideCore

```csharp
public static int MoveDecideCore(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, bool left, int cur, bool paraRtl, int L, int lineCount, out int np, out int nb)
```

Calls `MoveStepCore`, and `MoveEdgeCore` when the step leaves the line.

| Return | Meaning | `np` | `nb` |
|---|---|---|---|
| 0 | The caret moved inside the line. | the new position | the new boundary |
| 1 | There is nowhere to go. | `p` | `cur` when it is 0 or more, else `DefaultBoundaryCore` for `p` |
| 2 | The caret goes to another line. | the result of `MoveEdgeCore` | `-1` |

#### BackspaceTargetCore

```csharp
public static int BackspaceTargetCore(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, int nb)
```

- `p`: the caret position. `nb`: the visual boundary at which the caret is drawn.
- Returns the position from which Backspace should work. The two cells next to the boundary each give a logical
  position. When both cells have a width and the positions differ, the result is the larger one, limited to
  `[a, lineEnd]`, if that is larger than `p`.
- Returns `p` in every other case, also for an empty line and for `nb` outside `0 .. b - a`.

#### HighlightRunsCore

```csharp
public static int HighlightRunsCore(float[] px, float[] pw, int lo, int hi, float[] outLo, float[] outHi)
```

- `lo`, `hi`: the logical range `[lo, hi)` to paint, on one line.
- `outLo`, `outHi`: arrays that receive the left and the right x of each stretch, sorted from the left. They must be long
  enough for `hi - lo` entries. The code does not check this.
- Returns the number of stretches. Characters of width 0 are skipped; stretches that touch or are no more than 0.5
  apart are merged.
- Returns 0 when `lo >= hi`.

#### WrapSpacesCore

```csharp
public static int WrapSpacesCore(string disp, int a, int m, float[] pen, float[] wid, out int zeroWidth)
```

- `disp`: the display string. `a`: index of the first character of the line in `disp`. `m`: the number of characters
  of the line.
- `pen`, `wid`: the positions and widths of the characters of the line, before reordering. Entry `k` belongs to
  character `a + k`. Both arrays are changed.
- The code looks for the run of spaces (`U+0020`, `U+00A0`, `U+0009`, `U+3000`) that ends the line. While
  `UiWrapZeroWidthOn` is true, characters of width 0 between and after those spaces are passed over and belong to the
  run. Every character from the first space of the run to the end of the line gets width 0 and the position of that
  first space.
- Returns the number of entries changed. `zeroWidth`: how many of them are not spaces.
- Returns 0, and changes nothing, when `m` is 0 or less, when the line ends with `U+000A` or `U+000D`, when there is no
  such run, and when the run starts at the first character of the line.

#### CompactMarksCore

```csharp
public static float CompactMarksCore(string disp, int a, int m, float[] pen, float[] wid, out int marks)
```

- `disp`, `a`, `m`, `pen`, `wid`: as for `WrapSpacesCore`. Both arrays are changed.
- Every Arabic mark (`IsArabicMark`) that has a width gets width 0, and the characters after it move left by the width
  taken away.
- Returns the total width taken away. `marks`: the number of Arabic marks on the line.

### 6. Units

Rules: [RULES.md, section 6](RULES.md#6-units). All positions are indices into the logical text.

#### UiClusterStarts394

```csharp
public static bool[] UiClusterStarts394(string s)
```

- `s`: the text.
- Returns `s.Length + 1` flags; flag `i` is `true` when the caret may stand before character `i`. The first and the
  last flag are always `true`.
- Returns `null` for `null` and `""`.
- The result is cached by string object: a second call with the same string object returns the same array, also after
  a switch or `BreakProvider` changed. Do not write into the array.

#### WordBoundsCore

```csharp
public static bool WordBoundsCore(string text, int p, out int s, out int e)
```

- `text`: the text. `p`: the index of a character; it is limited to `0 .. text.Length - 1`.
- `s`, `e`: the word `[s, e)` at `p`: a run of `U+0020`, a single word-break character, or everything up to the
  nearest word-break character on each side.
- Returns `true` when a word was found. `false`, with `s = e = 0`, for `null` and `""`.

#### WordBounds394

```csharp
public static bool WordBounds394(string text, int p, out int s, out int e)
```

- Parameters and result as for `WordBoundsCore`.
- When `BreakProvider` is set, `UiWordChrome394On` is true and the character at `p` is one for which
  `IsDictScriptUi394` is true, the word comes from the provider (kind 1). In every other case, and when the provider
  gives no usable answer, the result is that of `WordBoundsCore`.
- The provider's answer is cached by string object.

#### IsDictScriptUi394

```csharp
public static bool IsDictScriptUi394(char c)
```

Returns `true` for a character of `U+0E00–U+0EFF`, `U+1000–U+109F`, `U+1780–U+17FF`, `U+2E80–U+2FDF`,
`U+3040–U+30FF`, `U+31F0–U+31FF`, `U+3400–U+4DBF`, `U+4E00–U+9FFF`, `U+D840–U+D87F`, `U+F900–U+FAFF`, `U+FF66–U+FF9F`.

#### UiWordStart398

```csharp
public static bool UiWordStart398(string raw, int i)
```

- `raw`: the text. `i`: an index.
- Returns `true` when a word starts at `i`: for a `U+000A`; for index 0 when it is not white space; and for an index
  that is the start of the word `WordBounds394` finds there. `false` for other white space and for the second half of
  a surrogate pair.
- Returns `false` for `null` and for `i` outside the text.

#### UiMoveWordLeft398

```csharp
public static int UiMoveWordLeft398(string raw, int p)
```

- `raw`: the text. `p`: a caret position; a value above the length is taken as the length.
- Returns the nearest index before `p` at which a word starts (`UiWordStart398`).
- Returns 0 when there is none, and 0 for `null`.

#### UiMoveWordRight398

```csharp
public static int UiMoveWordRight398(string raw, int p)
```

- `raw`: the text. `p`: a caret position; a value below 0 is taken as 0.
- Returns the nearest index after `p` at which a word starts.
- Returns `raw.Length` when there is none, and 0 for `null`.

#### UiParagraphBounds393

```csharp
public static void UiParagraphBounds393(string t, int p, out int s, out int e)
```

- `t`: the text. `p`: a caret position; it is limited to `0 .. t.Length`.
- `s`, `e`: the paragraph `[s, e)` that holds `p`: from after the previous `U+000A` up to and including the next
  `U+000A`. `U+000D` is not a separator.
- `s = e = 0` for `null` and `""`.

#### UiUnitDragRange398

```csharp
public static bool UiUnitDragRange398(string raw, int kind, int gs, int ge, int p, out int a, out int fo)
```

- `raw`: the text.
- `kind`: 3 or more for paragraphs; any smaller value for words.
- `gs`, `ge`: the unit `[gs, ge)` that the click selected. They are swapped when `gs > ge`.
- `p`: where the pointer is now; it is limited to `0 .. raw.Length`.
- `a`: the fixed end of the selection (anchor). `fo`: the moving end (focus).
- Returns `true`. Returns `false` only for a `null` text; then `a = gs` and `fo = ge`.

#### UiJoinerUnitCore396

```csharp
public static bool UiJoinerUnitCore396(string tx, int sp, bool back, out int a, out int b)
```

- `tx`: the text. `sp`: the caret position.
- `back`: `false` to look at the character at `sp` (Delete), `true` to look at the character before `sp` (Backspace).
- `a`, `b`: the range `[a, b)`: a joiner (`U+200C` or `U+200D`) together with the character next to it, or else the
  single character.
- Returns `true` when the range has two characters.
- Returns `false` with `a = b = sp` for `null`; for `back = false` with `sp` outside `0 .. tx.Length - 1`; and for
  `back = true` with `sp` outside `1 .. tx.Length`.

#### UiJoinerPartner396

```csharp
public static bool UiJoinerPartner396(char c)
```

Returns `true` when `c` can form a joiner unit with a joiner: it is not white space and not half of a surrogate pair.

#### UiDelClusterCore401

```csharp
public static bool UiDelClusterCore401(string tx, int p, out int a, out int b)
```

- `tx`: the text. `p`: the caret position.
- `a`, `b`: the range `[a, b)` of the character at `p` with the marks (and, while `UiZwnjDelete396On` is true, the
  joiners) that hang on it.
- Returns `true` when at least one character hangs on the character at `p`.
- Returns `false`, with `a = b = p`, for `null`, for `p` outside `0 .. tx.Length - 1`, and when the rule does not apply
  (the cases are listed in RULES.md).
- This member does not read `UiDelCluster401On`. Its callers do.

#### UiDelBreak401

```csharp
public static bool UiDelBreak401(char c)
```

Returns `true` for a character over which a delete cluster never starts or continues: `U+000A`, `U+000D`, control
characters (`char.IsControl`), `U+00AD`, `U+061C`, `U+180E`, `U+200B`, `U+200E`, `U+200F`, `U+2028–U+202E`,
`U+2060–U+206F`, `U+FEFF`, `U+FFF0–U+FFFB`.

#### UiDelPrepend401

```csharp
public static bool UiDelPrepend401(char c)
```

Returns `true` for `U+0600–U+0605`, `U+06DD`, `U+070F`, `U+0890`, `U+0891`, `U+08E2`. A character that follows one of
these is not treated as a mark by `UiDelMark401`.

#### UiDelMark401

```csharp
public static bool UiDelMark401(string tx, int i)
```

- `tx`: the text. `i`: an index.
- Returns `true` when the character at `i` hangs on the character before it (the conditions are listed in RULES.md).
- Returns `false` for `null`, for `i` of 0 or less, and for `i` at or after the end.
- It can call `UiClusterStarts394`, so its answer can depend on `BreakProvider`.

#### UiLineVisual398

```csharp
public static int[] UiLineVisual398(byte[] lv, int lf, int n)
```

- `lv`: levels. `lf`: index of the first character of the line. `n`: the number of characters of the line.
- Returns a new array of `n` indices into `lv` (the values `lf .. lf + n - 1`) in drawing order.
- When no level of the line is odd, the indices come back in logical order.
- Returns an empty array when `n` is 0 or less. Returns an array of `n` zeros when `lv` is `null`.

#### UiLineHomeCore398

```csharp
public static int UiLineHomeCore398(byte[] lv, int lf, int ce, int hangLv, bool paraRtl)
```

- `lv`: levels. `lf`: index of the first character of the line. `ce`: index of the last character of the line (included).
- `hangLv`: the level of the space that hangs after the line, or `-1` when there is none.
- `paraRtl`: the paragraph direction.
- Returns the logical index to use for the Home key on that line. It can be `ce + 1`.
- Returns `lf` when `lv` is `null`, `lf` is below 0, `ce` is below `lf`, or `ce` is not an index of `lv`.

#### UiSpaceAtParaLevel398

```csharp
public static bool UiSpaceAtParaLevel398(string text, int si, bool paraRtl)
```

- `text`: the text. `si`: the index of a space. `paraRtl`: the paragraph direction.
- Returns `true` when the space is judged to have the paragraph's direction. The judgement uses the nearest letter on
  each side on the same line, not levels.
- Returns `true` for `null` and for `si` outside the text.

#### UiW3Adjust398

```csharp
public static int UiW3Adjust398(int[] starts, int lc, int L, bool toStart, string text, int ds, bool paraRtl, int tgt, byte[] lv, int lvN)
```

| Parameter | Meaning |
|---|---|
| `starts` | Index of the first character of every line. |
| `lc` | The number of lines. |
| `L` | The line the caret is on. |
| `toStart` | `true` for the Home key, `false` for the End key. |
| `text` | The text. |
| `ds` | The number to add to a line index to get the index of the same character in `text` (0 when they are the same). |
| `paraRtl` | The paragraph direction. |
| `tgt` | The position the host would use. |
| `lv`, `lvN` | The levels per character, and how many of them are valid. `lv` may be `null`. |

- Returns `tgt`, or a corrected position for a line that was wrapped at a space
  ([RULES.md, "Home and End on a wrapped line"](RULES.md#home-and-end-on-a-wrapped-line)).
- Returns `tgt` when `starts` or `text` is `null`, when `L` is not a line (`L < 0`, `L >= lc` or `L >= starts.Length`),
  for Home when `UiW3HomeOppWrap398On` is false or `lv` is `null`, and for End when the line has no hanging space.

The double-click rule of this area is the Lab member `LabDblBounds395`; see the [table](#lab-members).

### 7. Undo history

Rules: [RULES.md, section 7](RULES.md#7-undo-history).

The history classes are private. The public members of this area are four Lab members that work on one shared
history object: `LabHistReset`, `LabHistRecord`, `LabHistStep` and `LabHistCounts`. They are in the
[table of Lab members](#lab-members).

### 8. Pre-shaped text

Rules: [RULES.md, section 8](RULES.md#8-pre-shaped-text). The decoding members are experimental.

| Signature | Parameters | Returns |
|---|---|---|
| `public static bool HasPresentationForms(string s)` | `s`: the text | `true` when the text has at least two characters for which `IsPresentationForm` is true. `false` for `null` and `""`. |
| `public static bool PreShapedMajority378(string s)` | `s`: the text | `true` when the text has at least two presentation forms and more presentation forms than ordinary Arabic letters. With `UiPreShapedMajorityOn = false`: `HasPresentationForms(s)`. `false` for `null` and `""`. |
| `public static bool DetectVisual371(string body, out bool reversed, out int votesRev, out int votesLog)` | `body`: the text | `true` when the text counts as pre-shaped (its own count; see RULES.md). `reversed`: `true` when the text is judged to be in drawing order; a tie counts as reversed. `votesRev`, `votesLog`: the votes for "drawing order" and for "logical order". When the result is `false`: `reversed = false` and both votes are 0. `false` for `null` and `""`. |
| `public static string DecodeVisual371(string body, bool reversed)` | `body`: the text; `reversed`: `true` when the text is in drawing order | The text with every presentation form of the shaping table turned back into its letter (a lam-alef ligature into two letters). With `reversed = true` every line is first reversed, and each run of characters that are not Arabic is then reversed back. With `reversed = false` the order is kept. It does not detect anything itself. `""` for `""`. Throws `NullReferenceException` for `null`. |
| `public static string UnhackUi371(string text)` | `text`: the text | Detects and decodes; tags are not recognised. |
| `public static string UnhackUi372(string text)` | `text`: the text | Detects and decodes line by line; recognised tags are kept whole. |
| `public static string UnhackUi373(string text)` | `text`: the text | Detects and decodes; recognised tags are written again around the characters they covered. |

The three `UnhackUi` members return the input itself when the text is `null`, empty, longer than 8000 characters, not
detected, or detected as logical. None of them reads the switch `UiUnhackOn`.

### 9. Switches

Rules: [RULES.md, section 9](RULES.md#9-switches), which says what each switch changes.

Every switch is a `public static bool` field. A switch is global to the process.

```csharp
public static bool UiMajorityOn = true;
public static bool UiJoinOn = true;
public static bool UiHideFormatOn = true;
public static bool UiJoinInputBase = true;
public static bool UiWrapZeroWidthOn = true;
public static bool UiTagMajorityOn = true;
public static bool UiJoin370On = true;
public static bool UiUnhackOn = false;
public static bool UiComposeOn = false;
public static bool UiMirrorFullOn = true;
public static bool UiUnhackSymbolsOn = true;
public static bool UiPreShapedMajorityOn = true;
public static bool UiArabPunct393On = true;
public static bool UiPairInReversed393On = true;
public static bool UiLetterOnlySide394On = true;
public static bool UiPuaLetter394On = true;
public static bool UiArrowCluster394On = true;
public static bool UiWordChrome394On = true;
public static bool UiLtrSymbolsOn = true;
public static bool UiWordSpace395On = true;
public static bool UiClickPastEnd396On = true;
public static bool UiZwnjDelete396On = true;
public static bool UiW3Gate398On = true;
public static bool UiW3HomeOppWrap398On = true;
public static bool UiDelCluster401On = true;
```

| Switch | Default | Read by |
|---|---|---|
| `UiMajorityOn` | `true` | `ParaRtlDecide368` |
| `UiJoinOn` | `true` | shaping with `mode` above 0 (the approximations of RULES.md, section 3) |
| `UiHideFormatOn` | `true` | `LabInputDisplay` only |
| `UiJoinInputBase` | `true` | the approximations in `mode = 1` and in `ShapeOneToOne` |
| `UiWrapZeroWidthOn` | `true` | `WrapSpacesCore` |
| `UiTagMajorityOn` | `true` | `LabInputPara` only |
| `UiJoin370On` | `true` | the approximations for six letters |
| `UiUnhackOn` | `false` | `LabPreShapedUntouched` only |
| `UiComposeOn` | `false` | shaping with `mode` above 0: turns the approximations on |
| `UiMirrorFullOn` | `true` | `MirrorGlyph377`, `BidiParagraph.Display`, `LabVisualMirror377` |
| `UiUnhackSymbolsOn` | `true` | `UnhackUi373` |
| `UiPreShapedMajorityOn` | `true` | `PreShapedMajority378` |
| `UiArabPunct393On` | `true` | the classes of `U+060C` and `U+066A` in ordering |
| `UiPairInReversed393On` | `true` | `UnhackUi373` |
| `UiLetterOnlySide394On` | `true` | `HasArabic`, `FirstStrongIsArabic`, `ArabicMajorityUi`, `PreShapedMajority378`, `IsOtherLetterUi394` |
| `UiPuaLetter394On` | `true` | `IsArabicLetter394` |
| `UiArrowCluster394On` | `true` | `UiClusterStarts394` |
| `UiWordChrome394On` | `true` | `WordBounds394` |
| `UiLtrSymbolsOn` | `true` | the class of a private list of symbols in ordering |
| `UiWordSpace395On` | `true` | `LabDblBounds395` |
| `UiClickPastEnd396On` | `true` | `IndexFromXCore396` |
| `UiZwnjDelete396On` | `true` | `UiDelClusterCore401`, `LabUiDeleteUnit401`, `TextUnits.ForwardDeleteRange`, `TextUnits.BackwardDeleteRange` |
| `UiW3Gate398On` | `true` | `UiW3Adjust398` (End) |
| `UiW3HomeOppWrap398On` | `true` | `UiW3Adjust398` (Home) |
| `UiDelCluster401On` | `true` | `LabUiDeleteUnit401`, `TextUnits.ForwardDeleteRange` |

### 10. Host hooks

Rules: [RULES.md, section 10](RULES.md#10-host-hooks).

#### EnableLogging

```csharp
public static bool EnableLogging = false;
```

No code in the four source files reads this field.

#### TraceSink

```csharp
public static System.Action<string, string> TraceSink;
```

`null` by default. When it is set, the code calls it with a category and a message. In this version only
`UnhackUi371`, `UnhackUi372` and `UnhackUi373` call it, with the category `"UIUNHACK"`, each at most 20 times per
process. An exception thrown by the function is not caught.

#### BreakProvider

```csharp
public static System.Func<string, int, bool[]> BreakProvider;
```

`null` by default. The function gets a text and a kind (0 for user-perceived characters, 1 for words) and must return
`text.Length + 1` flags, `true` where a boundary is. `UiClusterStarts394` calls it with kind 0 and `WordBounds394` with
kind 1. When it returns `null` or an array of another length, or throws, the built-in rule is used.
[`WindowsIcuBreaks.Breaks`](#breaks) has this signature.

### Lab members

The members whose names start with `Lab` are small wrappers. Comments in `src/ArabicRules/Core.cs` call them checks
used by the tests, and `tests/VectorTool.cs` calls them. Most of them only pass their arguments to a member described
above and return its result in another form.

The column "Area" gives the section of [RULES.md](RULES.md). The array parameters `px`, `pw`, `lv` and the parameters
`a`, `b`, `lineEnd`, `p`, `nb`, `cur`, `x` are those of [group 5](#5-text-box-model).

| Signature | Area | What it wraps and what it returns |
|---|---|---|
| `public static int LabLetterRanges394()` | 1 | The number of ranges in the letter table of `IsArabicLetter394`: 19. |
| `public static bool LabParaRtl(string text, bool rich)` | 2 | `FirstStrongIsArabic(text, rich)`. |
| `public static bool LabMajority(string text, bool rich)` | 2 | `ArabicMajorityUi(text, rich)`. |
| `public static bool LabParaRtl368(string text, bool rich)` | 2 | `ParaRtlDecide368(text, rich)`. |
| `public static bool LabHasTags(string s)` | 2 | `HasUnityTags370(s)`. |
| `public static bool LabInputPara(string full)` | 2 | `ParaRtlDecide368(full, rich)`, where `rich` is `true` when `UiTagMajorityOn` is true and `full` has a recognised tag. `false` for `null`. |
| `public static string LabShape(string text, bool rich)` | 3 | `ShapeTagAware(text, rich)`. |
| `public static string LabShapeMode(string text, int mode)` | 3 | `ShapeLogicalArabicEx(text, mode)`. |
| `public static string LabShapeInput(string text)` | 3 | `ShapeOneToOne(text)`. |
| `public static string LabShapeTags373(string text, bool rich, int mode)` | 3 | `ShapeTagAware373(text, rich, mode)`. |
| `public static string LabShapeTagsOld(string text, bool rich, int mode)` | 3 | `ShapeTagAwareEx(text, rich, mode)`. |
| `public static string LabInputDisplay(string text)` | 3, 4 | `ShapeOneToOne(text)`, then `HideFormatUi369` while `UiHideFormatOn` is true. `null` for `null`. |
| `public static string LabHideFormat(string s)` | 4 | `HideFormatUi369(s)`. |
| `public static char LabMirrorGlyph(char c)` | 4 | `MirrorGlyph377(c)`. |
| `public static string LabDisplay(string text, bool rich, bool l4)` | 4 | The text shaped with `ShapeTagAware`, in logical order. With `l4 = true` the 50 bracket characters at level 1 are replaced by their mirror image. The paragraph direction is `FirstStrongIsArabic(text, rich)`. `""` for `""`. Throws for `null`. |
| `public static string LabVisual(string text, bool rich, bool l4)` | 4 | The same preparation, then the whole text in drawing order, each line (split at `U+000A`) ordered on its own. Tag characters stay in the result and are ordered like text. In a right-to-left paragraph the `U+000A` that ends a line comes out before the characters of that line. `""` for `""`. Throws for `null`. |
| `public static string LabVisualStrip(string text, bool rich, bool l4)` | 4 | Like `LabVisual`, with the characters of recognised tags left out when `rich` is true. |
| `public static string LabLevels(string text, bool rich)` | 4 | The levels as a string of digits, one for each character of the `ShapeTagAware` result (a lam-alef pair has one digit). A result longer than 80 digits is cut to 80 digits followed by `U+2026`. The paragraph direction is `FirstStrongIsArabic(text, rich)`. `""` for `""`. Throws for `null`. |
| `public static string LabVisualMirror377(string text, bool rich, bool majority)` | 4 | The text shaped with `ShapeTagAware`, mirrored with the 50 brackets and, while `UiMirrorFullOn` is true, the table of 378 pairs, in drawing order, with the characters of recognised tags left out when `rich` is true. The paragraph direction is `ParaRtlDecide368(text, rich)` when `majority` is true, else `FirstStrongIsArabic(text, rich)`. The `U+000A` of a line is placed as in `LabVisual`. `""` for `""`. Throws for `null`. |
| `public static float[] LabPenTable(string text, float w)` | 5 | Builds the arrays of group 5 for the text as one line, every character `w` wide (marks, the placeholder and line breaks 0 wide). Returns one array of `3 * n` numbers for a text of `n` characters: the `n` values of `px`, then `pw`, then `lv`. The paragraph direction is `FirstStrongIsArabic(text, false)`. An empty array for `""`. Throws for `null`. |
| `public static float[] LabPenTableWrap(string text, float w, bool softWrap, bool markFix)` | 5 | Like `LabPenTable`, and also: the characters of recognised tags are 0 wide; with `softWrap = true` it calls `WrapSpacesCore`; with `markFix = true` marks are first 4 wide and then `CompactMarksCore` is called. Throws for `null`. |
| `public static float LabCaretX(float[] px, float[] pw, byte[] lv, int a, int b, int p)` | 5 | `CaretXCore`: the `x`, or `float.NaN` when it returns `false`. |
| `public static float LabBoundaryX(float[] px, float[] pw, byte[] lv, int a, int b, int nb)` | 5 | `BoundaryXCore`: the `x`, or `float.NaN` when it returns `false`. |
| `public static int LabDefaultBoundary(float[] pw, byte[] lv, int a, int b, int p)` | 5 | `DefaultBoundaryCore`. |
| `public static int LabIndexFromX(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, float x)` | 5 | `IndexFromXCore`. |
| `public static int LabIndexFromX396(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, float x, bool paraRtl)` | 5 | `IndexFromXCore396`. |
| `public static string LabVerticalTarget(float[] px, float[] pw, byte[] lv, int a2, int b2, int le2, float x)` | 5 | `VerticalTargetCore`: `"np\|nb"`, the position and the boundary. `"3\|-1"` for an empty line with `a2 = 3`. |
| `public static int[] LabMoveStep(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, bool left, int cur)` | 5 | `MoveStepCore`: `{ np, nb }`, the new position and the new boundary. `{ -1, -1 }` when there is no step. |
| `public static string LabEdgeEntry(float[] px, float[] pw, byte[] lv, int a2, int b2, int le2, bool rightEdge)` | 5 | `LineEdgeEntryCore`: `"np\|nb"`. `"-1\|-1"` for an empty line. |
| `public static int LabMoveEdge(bool paraRtl, bool left, int L, int lineCount, int a, int lineEnd)` | 5 | `MoveEdgeCore`. |
| `public static int[] LabMoveDecide(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, bool left, int cur, bool paraRtl, int L, int lineCount)` | 5 | `MoveDecideCore`: `{ result, np, nb }`. |
| `public static int LabBackspaceTarget(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, int nb)` | 5 | `BackspaceTargetCore`. |
| `public static float[] LabHighlightRuns(float[] px, float[] pw, int lo, int hi)` | 5 | `HighlightRunsCore` with output arrays of `hi - lo + 1` entries: `{ lo0, hi0, lo1, hi1, ... }`, two numbers for each stretch. An empty array when there is no stretch. Throws `OverflowException` when `hi` is below `lo - 1`. |
| `public static int LabClusterCount394(string s)` | 6 | The number of caret units of `s`: the `true` flags of `UiClusterStarts394(s)`, the last one not counted. 0 for `null` and `""`. |
| `public static string LabWordBounds(string text, int p)` | 6 | `WordBoundsCore`: `"s\|e"`, or `""` when it returns `false`. |
| `public static bool LabDblBounds395(string text, int p, out int s, out int e)` | 6 | The double-click range: the word of `WordBounds394(text, p, ...)` and, while `UiWordSpace395On` is true and the word does not start with white space, the spaces after it. `s`, `e`: the range `[s, e)`. `false`, with `s = e = 0`, for `null` and `""`. `TextUnits.DoubleClickRange` calls it. |
| `public static string LabUiUnitDrag398(string raw, int kind, int gs, int ge, int p)` | 6 | `UiUnitDragRange398`: `"a\|fo"`, the anchor and the focus. For a `null` text: `"gs\|ge"` with the two numbers given. |
| `public static string LabUiDeleteUnit401(string tx, int p)` | 6 | Which rule gives the Delete range at `p`, as `"a,b,rule"`: `"0,2,cluster"` (`UiDelClusterCore401`, while `UiDelCluster401On` is true), `"1,3,joiner"` (`UiJoinerUnitCore396`, while `UiZwnjDelete396On` is true), `"1,2,orig"` (one `char`; a surrogate pair is not widened), `"9,9,none"` (`p` at the end). `"-"` for `null`, `""` and `p` outside `0 .. tx.Length`. |
| `public static int LabUiW3HomeLine398(string text, int wrap, int L, bool paraRtl)` | 6 | Computes the levels of `ShapeOneToOne(text)` for the direction `paraRtl`, takes the text as two lines that start at 0 and at `wrap`, and returns `UiW3Adjust398` for Home on line `L`, with `tgt = 0` for `L <= 0` and `tgt = wrap` otherwise. Throws for `null`. |
| `public static int LabUiW3Home398(string text, int wrap, bool paraRtl)` | 6 | `LabUiW3HomeLine398(text, wrap, 0, paraRtl)`. |
| `public static int LabUiW3HomeVis398(string text, bool paraRtl, int visEnd)` | 6 | The same for a text of one line, with `tgt = 0` and only the first `visEnd` levels given as valid. Throws for `null`. |
| `public static int LabUiW3End398(string text, int wrap, bool paraRtl)` | 6 | The same two lines as `LabUiW3HomeLine398`; returns `UiW3Adjust398` for End on line 0, with `tgt = wrap`. Throws for `null`. |
| `public static void LabHistReset()` | 7 | Replaces the shared history by a new, empty one. |
| `public static void LabHistRecord(string text, int a, int f)` | 7 | Tells the history the present text and selection (`a` anchor, `f` focus). A `null` text counts as `""`. |
| `public static string LabHistStep(bool undo, string cur, int a, int f)` | 7 | One undo (`undo = true`) or redo step. `cur`, `a`, `f`: the present text and selection. Returns the state to restore as `"text\|A\|F"`, or `""` when there is nothing to undo or redo. |
| `public static string LabHistCounts()` | 7 | `"undo/redo"`: the number of states on the two stacks, for example `"2/0"`. |
| `public static bool LabPreShapedMajority(string text)` | 8 | `PreShapedMajority378(text)`. |
| `public static bool LabPreShapedUntouched(string text)` | 8 | `PreShapedMajority378(text) && !UiUnhackOn`. |
| `public static string LabUnhackUi(string text)` | 8 | `UnhackUi371(text)`. |
| `public static string LabUnhackUi2(string text)` | 8 | `UnhackUi372(text)`. |
| `public static string LabUnhackUi3(string text)` | 8 | `UnhackUi373(text)`. |

The four `LabUiW3...` members also have the return value `-99`, for a shaped text whose length differs from the length
of `text`. `ShapeOneToOne` keeps the length, so this value does not come back.

Examples (run), for the logical text `U+0633 U+0644 U+0627 U+0645 U+0020 U+0028 U+0639 U+0029` (an Arabic word, a
space, and one Arabic letter in parentheses):

| Call | Result |
|---|---|
| `LabDisplay(text, false, false)` (logical order) | `U+FEB3 U+FEFC U+FEE1 U+0020 U+0028 U+FEC9 U+0029` |
| `LabDisplay(text, false, true)` (logical order) | `U+FEB3 U+FEFC U+FEE1 U+0020 U+0029 U+FEC9 U+0028` |
| `LabVisual(text, false, true)` (drawing order) | `U+0028 U+FEC9 U+0029 U+0020 U+FEE1 U+FEFC U+FEB3` |

`LabLevels` of `U+0633 U+0644 U+0627 U+0645 U+0020 U+0061 U+0062` is `"111122"`: six digits for seven characters,
because the lam-alef pair is one character after `ShapeTagAware`.

---

## Exceptions

The library does not define exceptions of its own. These were seen in the runs:

- `NullReferenceException` for a `null` text: `Core.DecodeVisual371`, `Core.LabDisplay`, `Core.LabVisual`,
  `Core.LabVisualStrip`, `Core.LabLevels`, `Core.LabVisualMirror377`, `Core.LabPenTable`, `Core.LabPenTableWrap`,
  `Core.LabUiW3Home398`, `Core.LabUiW3HomeLine398`, `Core.LabUiW3HomeVis398`, `Core.LabUiW3End398`.
- `OverflowException`: `Core.LabHighlightRuns` with `hi` below `lo - 1`.
- `NullReferenceException` or `IndexOutOfRangeException` from the members of [group 5](#5-text-box-model) when an array
  is `null` or too short for the line: seen with `CaretXCore`, `IndexFromXCore` and `HighlightRunsCore`. The other
  members of the group use their arrays in the same way (read in the code). An empty line is answered before the
  arrays are used: `CaretXCore` with `null` arrays and `a = b` returned `false`.
- `NullReferenceException` or `IndexOutOfRangeException` from `Core.WrapSpacesCore` and `Core.CompactMarksCore` when
  `disp` is `null` or shorter than the line and `m` is above 0. With `m = 0` both returned 0.
- `IndexOutOfRangeException` from `Core.UiLineVisual398` when `lv` is shorter than `lf + n`.

In the runs, every other member that takes a text returned a value for `null` and for `""`: all members of
`ArabicText` and `TextUnits`, the constructors of `BidiParagraph`, `WindowsIcuBreaks.Breaks`, and the members of
`Core` not named in this section.

All state of the library is static and the code has no locks; see [RULES.md, section 11](RULES.md#11-limits).
