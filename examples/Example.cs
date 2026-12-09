// Copyright 2026 Reem (7T2)
// Licensed under the Apache License, Version 2.0. See the LICENSE file in the repository root.
//
// ArabicRules - examples/Example.cs
// The smallest use of the rules. Build and run on Windows, from this folder:
//   %SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /out:%TEMP%\Example.exe ..\src\ArabicRules\*.cs Example.cs
//   %TEMP%\Example.exe
// Every result is printed twice: as text, and as code points, because a console may itself reorder Arabic text.

using System;
using System.Text;
using ArabicRules;

public static class Example
{
    static string Points(string s)
    {
        StringBuilder sb = new StringBuilder();
        foreach (char c in s) { if (sb.Length > 0) sb.Append(' '); sb.Append(((int)c).ToString("X4")); }
        return sb.ToString();
    }

    static void Show(string title, string s) { Console.WriteLine(title + ": " + s + "\n    [" + Points(s) + "]"); }

    public static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        // 1. A label. The renderer draws characters from left to right and knows nothing about Arabic.
        string logical = "سلام (abc) 123";           // typed: seen, lam, alef, meem, space, (abc), space, 123
        Show("logical ", logical);
        Console.WriteLine("right-to-left: " + ArabicText.IsRightToLeft(logical));
        Show("shaped  ", ArabicText.Shape(logical));                        // joining forms, still in typing order
        Show("visual  ", ArabicText.ToVisual(logical));                     // draw this from left to right, aligned to the right

        // 2. A paragraph that the host wraps itself.
        string para = "هذا نص طويل with English وأرقام 2026";
        BidiParagraph p = new BidiParagraph(para);
        int breakAt = para.IndexOf("English", StringComparison.Ordinal);      // pretend the host broke the line here
        Show("line 1  ", p.VisualLine(0, breakAt));
        Show("line 2  ", p.VisualLine(breakAt, para.Length));

        // 3. Editing units. Positions are indices into the logical text.
        string marked = "مَرْحَبًا بك";   // letters with marks, a space, a word
        bool[] stops = TextUnits.CaretStops(marked);
        StringBuilder st = new StringBuilder();
        for (int i = 0; i < stops.Length; i++) if (stops[i]) st.Append(i).Append(' ');
        Console.WriteLine("caret stops: " + st.ToString().Trim());

        int a, b;
        TextUnits.ForwardDeleteRange(marked, 0, out a, out b);
        Console.WriteLine("Delete at 0 removes [" + a + ", " + b + ")");       // the letter and its mark together
        TextUnits.BackwardDeleteRange(marked, 2, out a, out b);
        Console.WriteLine("Backspace at 2 removes [" + a + ", " + b + ")");    // only the mark
        TextUnits.DoubleClickRange(marked, 3, out a, out b);
        Console.WriteLine("double-click at 3 selects [" + a + ", " + b + ")"); // the word and the space after it
    }
}
