// Copyright 2026 Reem (7T2)
// Licensed under the Apache License, Version 2.0. See the LICENSE file in the repository root.
//
// ArabicRules - TextUnits.cs
// The documented entry points for EDITING text: what one arrow press, one Delete, one double-click covers.
// All positions are indices into the LOGICAL text (the string you store), counted in UTF-16 code units.
// They only call the rules in Core.cs.

using System;

namespace ArabicRules
{
    /// <summary>Units of text for a text box: user-perceived characters, words, paragraphs, delete ranges.</summary>
    public static class TextUnits
    {
        /// <summary>
        /// Where a caret may stand. Returns text.Length + 1 flags; flag i is true when a caret may stand before character i
        /// (the last flag is the end of the text). A letter with its marks, the two halves of a surrogate pair, a symbol with
        /// the variation selector U+FE0F after it and a keycap sequence are one unit each. An emoji sequence joined by U+200D,
        /// an emoji with a skin tone and a flag are several units, also when a break provider is set.
        /// Returns null for an empty text. Uses <see cref="Core.BreakProvider"/> when one is set.
        /// </summary>
        public static bool[] CaretStops(string text) { return Core.UiClusterStarts394(text); }

        /// <summary>The next caret stop after <paramref name="position"/> (text.Length at the end).</summary>
        public static int NextCaretStop(string text, int position)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            bool[] st = Core.UiClusterStarts394(text);
            int i = position + 1; if (i < 0) i = 0;
            while (i < text.Length && !st[i]) i++;
            return i > text.Length ? text.Length : i;
        }

        /// <summary>The previous caret stop before <paramref name="position"/> (0 at the start).</summary>
        public static int PreviousCaretStop(string text, int position)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            bool[] st = Core.UiClusterStarts394(text);
            int i = position - 1; if (i > text.Length) i = text.Length;
            while (i > 0 && !st[i]) i--;
            return i < 0 ? 0 : i;
        }

        /// <summary>
        /// The word (or run of spaces, or single punctuation mark) that holds the character at <paramref name="index"/>.
        /// With a break provider, words of scripts written without spaces (Chinese, Japanese, Thai ...) come from it.
        /// </summary>
        public static bool WordAt(string text, int index, out int start, out int end) { return Core.WordBounds394(text, index, out start, out end); }

        /// <summary>What a double-click selects: the word plus the spaces after it.</summary>
        public static bool DoubleClickRange(string text, int index, out int start, out int end) { return Core.LabDblBounds395(text, index, out start, out end); }

        /// <summary>What a triple-click selects: the paragraph that holds <paramref name="position"/>, with its line break.</summary>
        public static void ParagraphAt(string text, int position, out int start, out int end) { Core.UiParagraphBounds393(text, position, out start, out end); }

        /// <summary>The start of the nearest word before <paramref name="position"/> (0 when there is none). Used to grow a word selection backwards.</summary>
        public static int PreviousWordStart(string text, int position) { return Core.UiMoveWordLeft398(text, position); }

        /// <summary>The start of the nearest word after <paramref name="position"/> (text.Length when there is none). Used to grow a word selection forwards.</summary>
        public static int NextWordStart(string text, int position) { return Core.UiMoveWordRight398(text, position); }

        /// <summary>
        /// The range the Delete key removes when the caret is at <paramref name="position"/>: a letter goes with all of its
        /// marks, a letter goes with the joiner (ZWJ / ZWNJ) next to it, a surrogate pair goes whole.
        /// A symbol followed by U+FE0F and a keycap sequence are not kept together here: only their first character is removed.
        /// </summary>
        public static void ForwardDeleteRange(string text, int position, out int start, out int end)
        {
            start = position; end = position;
            if (string.IsNullOrEmpty(text) || position < 0 || position >= text.Length) return;
            if (Core.UiDelCluster401On && Core.UiDelClusterCore401(text, position, out start, out end)) return;
            if (Core.UiZwnjDelete396On && Core.UiJoinerUnitCore396(text, position, false, out start, out end)) return;
            start = position; end = position + 1;
            if (char.IsHighSurrogate(text[position]) && end < text.Length && char.IsLowSurrogate(text[end])) end++;
        }

        /// <summary>
        /// The range the Backspace key removes when the caret is at <paramref name="position"/>: one mark at a time
        /// (the last mark first, then the letter), a letter with the joiner next to it, a surrogate pair whole.
        /// </summary>
        public static void BackwardDeleteRange(string text, int position, out int start, out int end)
        {
            start = position; end = position;
            if (string.IsNullOrEmpty(text) || position <= 0 || position > text.Length) return;
            if (Core.UiZwnjDelete396On && Core.UiJoinerUnitCore396(text, position, true, out start, out end)) return;
            start = position - 1; end = position;
            if (char.IsLowSurrogate(text[start]) && start > 0 && char.IsHighSurrogate(text[start - 1])) start--;
        }

        /// <summary>
        /// The selection while dragging after a double-click (clicks = 2) or a triple-click (clicks = 3).
        /// [unitStart, unitEnd) is what the click selected; <paramref name="position"/> is where the pointer is now.
        /// The selection grows by whole words or whole paragraphs and keeps the first unit selected.
        /// anchor is the fixed end of the selection, focus the moving end.
        /// </summary>
        public static void DragByUnit(string text, int clicks, int unitStart, int unitEnd, int position, out int anchor, out int focus)
        {
            Core.UiUnitDragRange398(text, clicks, unitStart, unitEnd, position, out anchor, out focus);
        }
    }
}
