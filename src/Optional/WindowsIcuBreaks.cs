// Copyright 2026 Reem (7T2)
// Licensed under the Apache License, Version 2.0. See the LICENSE file in the repository root.
//
// ArabicRules - WindowsIcuBreaks.cs (OPTIONAL, Windows only)
// Gives the rules the Unicode boundaries of user-perceived characters and of words (UAX #29) from the ICU
// library that ships with Windows (icu.dll, Windows 10 version 1903 and later).
//
//     ArabicRules.Core.BreakProvider = ArabicRules.WindowsIcuBreaks.Breaks;
//
// Leave this file out on other platforms and plug your own provider there, or none: without a provider the
// rules use their built-in fallback (a letter with its marks, a surrogate pair, a letter with a joiner).

using System;
using System.Runtime.InteropServices;

namespace ArabicRules
{
    public static class WindowsIcuBreaks
    {
        [DllImport("icu.dll", CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr ubrk_open(int type, IntPtr locale, IntPtr text, int textLength, ref int status);
        [DllImport("icu.dll", CallingConvention = CallingConvention.Cdecl)] private static extern void ubrk_close(IntPtr bi);
        [DllImport("icu.dll", CallingConvention = CallingConvention.Cdecl)] private static extern int ubrk_first(IntPtr bi);
        [DllImport("icu.dll", CallingConvention = CallingConvention.Cdecl)] private static extern int ubrk_next(IntPtr bi);

        private static bool _unavailable;

        /// <summary>True when the system library is present and answers.</summary>
        public static bool IsAvailable() { return Breaks("a", 0) != null; }

        /// <summary>
        /// kind 0 = user-perceived characters, kind 1 = words. Returns text.Length + 1 flags (true = a boundary before
        /// that index), or null when the library is not available or refuses the text.
        /// </summary>
        public static bool[] Breaks(string text, int kind)
        {
            if (_unavailable || string.IsNullOrEmpty(text)) return null;
            IntPtr txt = IntPtr.Zero, loc = IntPtr.Zero, bi = IntPtr.Zero;
            try
            {
                txt = Marshal.StringToHGlobalUni(text);
                loc = Marshal.StringToHGlobalAnsi("en_US");
                int status = 0;
                bi = ubrk_open(kind, loc, txt, text.Length, ref status);
                if (status > 0 || bi == IntPtr.Zero) return null;
                bool[] b = new bool[text.Length + 1];
                int p = ubrk_first(bi);
                while (p != -1) { if (p >= 0 && p <= text.Length) b[p] = true; p = ubrk_next(bi); }
                return b;
            }
            catch (DllNotFoundException) { _unavailable = true; return null; }
            catch (EntryPointNotFoundException) { _unavailable = true; return null; }
            catch (BadImageFormatException) { _unavailable = true; return null; }
            catch (Exception) { return null; }
            finally
            {
                try { if (bi != IntPtr.Zero) ubrk_close(bi); } catch { }
                if (txt != IntPtr.Zero) Marshal.FreeHGlobal(txt);
                if (loc != IntPtr.Zero) Marshal.FreeHGlobal(loc);
            }
        }
    }
}
