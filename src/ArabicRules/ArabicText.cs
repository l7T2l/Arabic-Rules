// Copyright 2026 Reem (7T2)
// Licensed under the Apache License, Version 2.0. See the LICENSE file in the repository root.
//
// ArabicRules - ArabicText.cs
// The documented entry points for DISPLAYING text. They only call the rules in Core.cs.

using System;
using System.Text;

namespace ArabicRules
{
    /// <summary>
    /// Prepares a string for a renderer that has no Arabic support: one that draws the characters of a
    /// string one after another from left to right and does not join letters.
    /// "Logical" text is text in typing order (what the keyboard produced, what you store and send).
    /// </summary>
    public static class ArabicText
    {
        /// <summary>True when the text has at least one Arabic-script letter (Arabic, Persian, Urdu, Kurdish, Pashto ...).</summary>
        public static bool HasArabic(string text) { return Core.HasArabic(text); }

        /// <summary>
        /// Paragraph direction. Right-to-left when the first letter is Arabic; when the first letter is not Arabic,
        /// right-to-left only if the text has more Arabic letters than other letters. Digits, marks and symbols do not vote.
        /// </summary>
        public static bool IsRightToLeft(string text) { return Core.ParaRtlDecide368(text, false); }

        /// <summary>Same, for text that carries markup tags (b, i, size, color, material, quad between angle brackets): the tags do not vote.</summary>
        public static bool IsRightToLeft(string text, bool richText) { return Core.ParaRtlDecide368(text, richText); }

        /// <summary>
        /// Replaces each Arabic letter by its joining form (isolated, initial, medial, final) and each lam + alef pair by its
        /// ligature. A letter that has no joining form in the Unicode presentation-form blocks is left as it is.
        /// The order stays logical. The result can be shorter than the input (a ligature is one character).
        /// </summary>
        public static string Shape(string text) { return Core.ShapeTagAware(text, false); }

        /// <summary>Same, leaving markup tags untouched. Letters do not join across a tag.</summary>
        public static string Shape(string text, bool richText) { return Core.ShapeTagAware(text, richText); }

        /// <summary>
        /// Shaping that keeps one output character for every input character, for text boxes where every index must keep
        /// its meaning: the alef of a lam-alef pair becomes <see cref="Placeholder"/> (zero width).
        /// </summary>
        public static string ShapeKeepLength(string text) { return Core.ShapeOneToOne(text); }

        /// <summary>The zero-width character (U+200B) that stands for the second half of a lam-alef ligature in <see cref="ShapeKeepLength"/>.</summary>
        public const char Placeholder = Core.InputPlaceholder361;

        /// <summary>
        /// The whole job for a single-direction renderer: shape, order every line for drawing from left to right, and swap
        /// the characters that mirror (brackets, guillemets, comparison signs ...) inside right-to-left runs.
        /// Draw the result as it is; align it to the right when <see cref="IsRightToLeft(string)"/> is true.
        /// Line breaks (\n) are kept and every line is ordered on its own. Carriage returns (\r) and zero-width spaces
        /// (U+200B) are left out of the result. Break long text into lines BEFORE calling this,
        /// or use <see cref="BidiParagraph"/> to order each line after your own wrapping.
        /// </summary>
        public static string ToVisual(string text) { return ToVisual(text, false); }

        /// <summary>Same for text with markup tags. The tags are recognised and skipped by the rules, and they are left out of the result.</summary>
        public static string ToVisual(string text, bool richText)
        {
            if (string.IsNullOrEmpty(text)) return "";
            BidiParagraph p = new BidiParagraph(text, richText);
            string d = p.Display;
            int n = d.Length;
            StringBuilder sb = new StringBuilder(n);
            int a = 0;
            while (a <= n)
            {
                int b = a;
                while (b < n && d[b] != '\n') b++;
                sb.Append(p.VisualLine(a, b));
                if (b < n) sb.Append('\n');
                a = b + 1;
            }
            return sb.ToString();
        }

        /// <summary>The character to draw instead of <paramref name="c"/> inside a right-to-left run: ( becomes ), &lt; becomes &gt; and so on. Returns c when it has no mirror.</summary>
        public static char Mirror(char c) { return Core.MirrorGlyph377(c); }

        /// <summary>
        /// True when the text looks like it was already shaped by another tool: it has at least two Arabic presentation forms
        /// (U+FB50..U+FD3D, U+FD40..U+FDEF, U+FE70..U+FEFE) and more of them than ordinary Arabic letters.
        /// Such text should be shown as it is: shaping and ordering it again would break it.
        /// </summary>
        public static bool LooksPreShaped(string text) { return Core.PreShapedMajority378(text); }

        /// <summary>
        /// Experimental: it guesses, and it is not an exact inverse of <see cref="ToVisual(string)"/>. Turns text that another
        /// tool shaped and reversed for display back into logical text. Returns the input when it does not detect such text.
        /// Its detection is not the test of <see cref="LooksPreShaped"/>, and it can be wrong for very short text.
        /// </summary>
        public static string DecodePreShaped(string text) { return Core.UnhackUi373(text); }
    }

    /// <summary>
    /// One paragraph prepared for a host that wraps lines itself. Wrap <see cref="Display"/> (it has the same length and the
    /// same indices as the logical text), then ask for the drawing order of each line.
    /// </summary>
    public sealed class BidiParagraph
    {
        /// <summary>The logical text as given (null becomes an empty string).</summary>
        public readonly string Text;
        /// <summary>The characters to draw: joining forms applied, mirrored characters swapped. Same length as <see cref="Text"/>.</summary>
        public readonly string Display;
        /// <summary>Paragraph direction.</summary>
        public readonly bool RightToLeft;
        /// <summary>One level per character of <see cref="Display"/>: 0 = left-to-right, 1 = right-to-left, 2 = left-to-right inside right-to-left (numbers, Latin words in an Arabic paragraph).</summary>
        public readonly byte[] Levels;

        private readonly byte[] _classes;
        private readonly bool[] _tags;

        /// <summary>Direction decided from the text (see <see cref="ArabicText.IsRightToLeft(string)"/>).</summary>
        public BidiParagraph(string text) : this(text, false, Core.ParaRtlDecide368(text, false)) { }

        /// <summary>Direction decided from the text, markup tags skipped.</summary>
        public BidiParagraph(string text, bool richText) : this(text, richText, Core.ParaRtlDecide368(text, richText)) { }

        /// <summary>Direction given by the host (for example a text box whose direction the user chose).</summary>
        public BidiParagraph(string text, bool richText, bool rightToLeft)
        {
            Text = text ?? "";
            RightToLeft = rightToLeft;
            string shaped = Core.ShapeOneToOne(Text) ?? "";
            int n = shaped.Length;
            Levels = new byte[n];
            _classes = new byte[n];
            _tags = richText ? Core.BridgeTags(shaped) : null;
            Core.BridgeLevels(shaped, _tags, !rightToLeft, Levels, _classes);
            Display = Core.BridgeMirror(shaped, Levels, _tags);
        }

        /// <summary>True when the character at <paramref name="index"/> belongs to a markup tag.</summary>
        public bool IsTag(int index) { return _tags != null && index >= 0 && index < _tags.Length && _tags[index]; }

        /// <summary>
        /// Drawing order of the line [lineStart, lineEnd): the indices into <see cref="Display"/> from the leftmost character
        /// to the rightmost. Spaces at the end of the line take the paragraph direction, as the Unicode rule for line ends says.
        /// </summary>
        public int[] VisualOrder(int lineStart, int lineEnd)
        {
            int n = Display.Length;
            if (lineStart < 0) lineStart = 0;
            if (lineEnd > n) lineEnd = n;
            if (lineEnd <= lineStart) return new int[0];
            return Core.BridgeLineOrder(Display, Levels, _classes, !RightToLeft, lineStart, lineEnd);
        }

        /// <summary>The characters of the line [lineStart, lineEnd) in drawing order. Tag characters, line breaks (\n and \r) and every U+200B are left out.</summary>
        public string VisualLine(int lineStart, int lineEnd)
        {
            int[] order = VisualOrder(lineStart, lineEnd);
            StringBuilder sb = new StringBuilder(order.Length);
            for (int k = 0; k < order.Length; k++)
            {
                int q = order[k];
                char c = Display[q];
                if (c == '\n' || c == '\r' || c == ArabicText.Placeholder) continue;
                if (_tags != null && _tags[q]) continue;
                sb.Append(c);
            }
            return sb.ToString();
        }
    }

    public static partial class Core
    {
        // Bridges for the classes above (the members they call are private in Core.cs). No rule lives here.
        internal static bool[] BridgeTags(string s) { return (s != null && s.IndexOf('<') >= 0) ? MarkTags(s) : null; }

        internal static void BridgeLevels(string display, bool[] tags, bool paraLtr, byte[] levels, byte[] classes)
        {
            byte[] work = new byte[display.Length];
            UbaCompute(display, tags, paraLtr, work, levels, classes);
        }

        internal static string BridgeMirror(string s, byte[] lvl, bool[] tag)
        {
            char[] d = ApplyL4(s, lvl, tag).ToCharArray();
            if (UiMirrorFullOn)
                for (int i = 0; i < d.Length; i++)
                    if ((lvl[i] & 1) == 1 && (tag == null || !tag[i]) && MirIndex377(d[i]) >= 0) d[i] = MirTo377[MirIndex377(d[i])];
            return new string(d);
        }

        internal static int[] BridgeLineOrder(string disp, byte[] lvl, byte[] cls0, bool paraLtr, int a, int b)
        {
            int m = b - a;
            byte[] lv = new byte[m]; int[] idx = new int[m];
            LineLevels(lvl, cls0, disp, a, b, paraLtr, lv);
            ReorderIndices(lv, m, idx);
            for (int k = 0; k + 1 < m; k++)
            {
                char c1 = disp[a + idx[k]], c2 = disp[a + idx[k + 1]];
                if (char.IsLowSurrogate(c1) && char.IsHighSurrogate(c2) && idx[k] == idx[k + 1] + 1) { int tmp = idx[k]; idx[k] = idx[k + 1]; idx[k + 1] = tmp; k++; }
            }
            for (int k = 0; k < m; k++) idx[k] += a;
            return idx;
        }
    }
}
