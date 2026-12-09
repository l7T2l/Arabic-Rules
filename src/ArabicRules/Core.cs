// Copyright 2026 Reem (7T2)
// Licensed under the Apache License, Version 2.0. See the LICENSE file in the repository root.
//
// ArabicRules - Core.cs
// The rule set itself: plain C#, no engine, no platform call, no reference besides the base class library.
// The members below were taken unchanged from the working code they were developed and tested in; only the
// comments were removed, so the names keep their original numbering (for example IndexFromXCore396).
// Start from ArabicText.cs and TextUnits.cs (the documented entry points); docs/RULES.md explains every rule
// and docs/API.md lists every public member of this file.

using System;
using System.Collections.Generic;
using System.Text;

namespace ArabicRules
{
    public static partial class Core
    {
        // ---- Host hooks (the only lines of this file that are not rules) ----
        // TraceSink: optional; receives (category, message) lines. In this version only the decoders of pre-shaped text write to it.
        // Leave null for none. EnableLogging is not read by any member of this file.
        public static bool EnableLogging = false;
        public static System.Action<string, string> TraceSink;
        static void Log(string category, string msg) { System.Action<string, string> s = TraceSink; if (s != null) s(category, msg); }
        static int UiLogCap398(int cap) { return cap; }
        // BreakProvider: optional; (text, kind) -> bool[text.Length + 1], true where a boundary is. kind 0 = user-perceived characters
        // (UAX #29 grapheme clusters), kind 1 = words. With no provider the built-in fallback rules of this file are used.
        public static System.Func<string, int, bool[]> BreakProvider;
        private static bool _icuDead394 { get { return BreakProvider == null; } }
        private static bool[] IcuBreaksUi394(string s, int type)
        {
            System.Func<string, int, bool[]> p = BreakProvider;
            if (p == null || string.IsNullOrEmpty(s)) return null;
            try { bool[] b = p(s, type); return (b != null && b.Length == s.Length + 1) ? b : null; } catch { return null; }
        }
        // Private-use joining forms (U+E700..U+E8FF in the shaping table) need a font that draws them. None ships here, so this stays off
        // and letters that have no Unicode presentation form are returned as they are.
        private static readonly bool _shapePua372 = false;

        // ---- Switches (true/false defaults = the behaviour described in docs/RULES.md) ----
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

        // ---- Character classes: Arabic letters, marks, presentation forms, paragraph direction ----
        public static bool IsArabicLetter(char c)
        {
            if (c >= '٠' && c <= '٩') return false;
            if (c >= '۰' && c <= '۹') return false;
            return (c >= '؀' && c <= 'ۿ') || (c >= 'ݐ' && c <= 'ݿ') || (c >= 'ࢠ' && c <= 'ࣿ')
                || (c >= 'ﭐ' && c <= '﷿') || (c >= 'ﹰ' && c <= '﻾');
        }
        public static bool HasArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++) if (UiLetterOnlySide394On ? IsArabicLetter394(s[i]) : (IsArabicLetter(s[i]) && !IsArabicMark(s[i]) && !IsHiddenFormat(s[i]))) return true;
            return false;
        }
        public static bool IsArabicMark(char c)
        {
            int u = (int)c;
            return (u >= 0x0610 && u <= 0x061A) || (u >= 0x064B && u <= 0x065F) || u == 0x0670
                || (u >= 0x06D6 && u <= 0x06DC) || (u >= 0x06DF && u <= 0x06E4) || u == 0x06E7 || u == 0x06E8
                || (u >= 0x06EA && u <= 0x06ED) || (u >= 0x08D3 && u <= 0x08FF && u != 0x08E2);
        }
        public static bool IsPresentationForm(char c)
        {
            if (c >= 'ﹰ' && c <= '﻾') return true;
            if (c >= 'ﭐ' && c <= '﷿') return !(c >= 'ﷰ' && c <= '﷿') && c != '﴾' && c != '﴿';
            return false;
        }
        public static bool PreShapedMajority378(string s)
        {
            if (!UiPreShapedMajorityOn) return HasPresentationForms(s);
            if (string.IsNullOrEmpty(s)) return false;
            int pf = 0, baseL = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (IsPresentationForm(c)) pf++;
                else if (UiLetterOnlySide394On ? IsArabicLetter394(c) : (c != (char)0x0640 && IsArabicLetter(c) && !IsArabicMark(c) && !IsHiddenFormat(c))) baseL++;
            }
            return pf >= 2 && pf > baseL;
        }
        public static bool HasPresentationForms(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            int n = 0;
            for (int i = 0; i < s.Length; i++) if (IsPresentationForm(s[i])) { n++; if (n >= 2) return true; }
            return false;
        }
        private static bool IsUnityTagAt(string s, int i, out int end)
        {
            end = -1;
            if (s[i] != '<') return false;
            int j = i + 1, n = s.Length;
            if (j < n && s[j] == '/') j++;
            int ns = j;
            while (j < n && ((s[j] >= 'a' && s[j] <= 'z') || (s[j] >= 'A' && s[j] <= 'Z'))) j++;
            int nl = j - ns;
            if (nl == 0 || j >= n) return false;
            string nm = s.Substring(ns, nl).ToLowerInvariant();
            if (nm != "b" && nm != "i" && nm != "size" && nm != "color" && nm != "material" && nm != "quad") return false;
            if (s[j] == '>') { end = j; return true; }
            if (s[j] != '=' && s[j] != ' ') return false;
            while (j < n && s[j] != '>' && s[j] != '<' && s[j] != '\n') j++;
            if (j >= n || s[j] != '>') return false;
            end = j; return true;
        }
        public static bool FirstStrongIsArabic(string text, bool rich)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (rich && c == '<') { int e; if (IsUnityTagAt(text, i, out e)) { i = e; continue; } }
                if (IsArabicMark(c) || IsHiddenFormat(c)) continue;
                if (UiLetterOnlySide394On ? IsArabicLetter394(c) : IsArabicLetter(c)) return true;
                if (IsOtherLetterUi394(c)) return false;
            }
            return false;
        }
        public static bool ArabicMajorityUi(string text, bool rich)
        {
            if (string.IsNullOrEmpty(text)) return false;
            int ar = 0, lt = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (rich && c == '<') { int e; if (IsUnityTagAt(text, i, out e)) { i = e; continue; } }
                if (UiLetterOnlySide394On ? IsArabicLetter394(c) : IsArabicLetter(c)) { if (UiLetterOnlySide394On || (!IsArabicMark(c) && !IsHiddenFormat(c))) ar++; }
                else if (IsOtherLetterUi394(c)) lt++;
            }
            return ar > lt;
        }
        public static bool ParaRtlDecide368(string text, bool rich)
        {
            if (FirstStrongIsArabic(text, rich)) return true;
            return UiMajorityOn && ArabicMajorityUi(text, rich);
        }

        // ---- Shaping: joining forms and lam-alef ----
        private static readonly string left_connectors = "ٹہگڤچپـئظشسيبلتنمكطضصثقفغعهخحج" + "\u06A9\u06CC\u06BE\u06D0\u06AD\u0649\u069A\u067C\u06BC\u0685\u0681\u06AB\u06CE\u06B5" + "\u06BA" + "\u0620\u063B\u063C\u063D\u063E\u063F\u066E\u066F\u0678\u067A\u067B\u067D\u067F\u0680\u0682\u0683\u0684\u0687\u069B\u069C\u069D\u069E\u069F\u06A0\u06A1\u06A2\u06A3\u06A5\u06A6\u06A7\u06A8\u06AA\u06AC\u06AE\u06B0\u06B1\u06B2\u06B3\u06B4\u06B6\u06B7\u06B8\u06B9\u06BB\u06BD\u06BF\u06C2\u06D1\u06FA\u06FB\u06FC\u06FF\u0750\u0751\u0752\u0753\u0754\u0755\u0756\u0757\u0758\u075C\u075D\u075E\u075F\u0760\u0761\u0762\u0763\u0764\u0765\u0766\u0767\u0768\u0769\u076A\u076D\u076E\u076F\u0770\u0772\u0775\u0776\u0777\u077A\u077B\u077C\u077D\u077E\u077F\u08A0\u08A1\u08A2\u08A3\u08A4\u08A5\u08A6\u08A7\u08A8\u08A9\u08AF\u08B0\u08B3\u08B4\u08B6\u08B7\u08B8\u08BA\u08BB\u08BC\u08BD\u08BE";
        private static readonly string right_connectors = "ٹہےڈڑگڤژچپـئؤرلالآىآةوزظشسيبللأاأتنمكطضصثقفغعهخحجدذلإإۇۆۈ" + "\u06A9\u06CC\u06BE\u06D0\u06AD\u0649\u069A\u067C\u06BC\u0685\u0681\u06AB\u06CE\u06B5" + "\u06C0\u06BA\u06D3\u06CB\u06D5\u0689\u0693\u0696\u06CD\u0695\u06C3" + "\u0620\u063B\u063C\u063D\u063E\u063F\u066E\u066F\u0671\u0672\u0673\u0675\u0676\u0677\u0678\u067A\u067B\u067D\u067F\u0680\u0682\u0683\u0684\u0687\u068A\u068B\u068C\u068D\u068E\u068F\u0690\u0692\u0694\u0697\u0699\u069B\u069C\u069D\u069E\u069F\u06A0\u06A1\u06A2\u06A3\u06A5\u06A6\u06A7\u06A8\u06AA\u06AC\u06AE\u06B0\u06B1\u06B2\u06B3\u06B4\u06B6\u06B7\u06B8\u06B9\u06BB\u06BD\u06BF\u06C2\u06C4\u06C5\u06C9\u06CA\u06CF\u06D1\u06EE\u06EF\u06FA\u06FB\u06FC\u06FF\u0750\u0751\u0752\u0753\u0754\u0755\u0756\u0757\u0758\u0759\u075A\u075B\u075C\u075D\u075E\u075F\u0760\u0761\u0762\u0763\u0764\u0765\u0766\u0767\u0768\u0769\u076A\u076B\u076C\u076D\u076E\u076F\u0770\u0771\u0772\u0773\u0774\u0775\u0776\u0777\u0778\u0779\u077A\u077B\u077C\u077D\u077E\u077F\u08A0\u08A1\u08A2\u08A3\u08A4\u08A5\u08A6\u08A7\u08A8\u08A9\u08AA\u08AB\u08AE\u08AF\u08B0\u08B2\u08B3\u08B4\u08B6\u08B7\u08B8\u08B9\u08BA\u08BB\u08BC\u08BD\u08BE";
        private static readonly string brackets = "(){}[]";
        private static readonly string arabic_chars = "آأإابتثجحخدذرزسشصضطظعغفقكلمنهويةؤئىپچژڤگٹہےڈڑۇۆۈ" + "\u06A9\u06CC\u06C0\u06BA\u06BE\u06D3\u06CB\u06D0\u06AD\u06D5\u069A\u067C\u06BC\u0685\u0681\u06AB\u06CE\u06B5\u0689\u0693\u0696\u06CD\u0695\u06C3" + "\u0620\u063B\u063C\u063D\u063E\u063F\u066E\u066F\u0671\u0672\u0673\u0675\u0676\u0677\u0678\u067A\u067B\u067D\u067F\u0680\u0682\u0683\u0684\u0687\u068A\u068B\u068C\u068D\u068E\u068F\u0690\u0692\u0694\u0697\u0699\u069B\u069C\u069D\u069E\u069F\u06A0\u06A1\u06A2\u06A3\u06A5\u06A6\u06A7\u06A8\u06AA\u06AC\u06AE\u06B0\u06B1\u06B2\u06B3\u06B4\u06B6\u06B7\u06B8\u06B9\u06BB\u06BD\u06BF\u06C2\u06C4\u06C5\u06C9\u06CA\u06CF\u06D1\u06EE\u06EF\u06FA\u06FB\u06FC\u06FF\u0750\u0751\u0752\u0753\u0754\u0755\u0756\u0757\u0758\u0759\u075A\u075B\u075C\u075D\u075E\u075F\u0760\u0761\u0762\u0763\u0764\u0765\u0766\u0767\u0768\u0769\u076A\u076B\u076C\u076D\u076E\u076F\u0770\u0771\u0772\u0773\u0774\u0775\u0776\u0777\u0778\u0779\u077A\u077B\u077C\u077D\u077E\u077F\u08A0\u08A1\u08A2\u08A3\u08A4\u08A5\u08A6\u08A7\u08A8\u08A9\u08AA\u08AB\u08AE\u08AF\u08B0\u08B2\u08B3\u08B4\u08B6\u08B7\u08B8\u08B9\u08BA\u08BB\u08BC\u08BD\u08BE";
        private static readonly string unicode_map =
            "ﺁ ﺁ ﺂ ﺂ " + "ﺃ ﺃ ﺄ ﺄ " + "ﺇ ﺇ ﺈ ﺈ " + "ﺍ ﺍ ﺎ ﺎ " + "ﺏ ﺑ ﺒ ﺐ " + "ﺕ ﺗ ﺘ ﺖ " + "ﺙ ﺛ ﺜ ﺚ " + "ﺝ ﺟ ﺠ ﺞ " + "ﺡ ﺣ ﺤ ﺢ " + "ﺥ ﺧ ﺨ ﺦ " +
            "ﺩ ﺩ ﺪ ﺪ " + "ﺫ ﺫ ﺬ ﺬ " + "ﺭ ﺭ ﺮ ﺮ " + "ﺯ ﺯ ﺰ ﺰ " + "ﺱ ﺳ ﺴ ﺲ " + "ﺵ ﺷ ﺸ ﺶ " + "ﺹ ﺻ ﺼ ﺺ " + "ﺽ ﺿ ﻀ ﺾ " + "ﻁ ﻃ ﻄ ﻂ " + "ﻅ ﻇ ﻈ ﻆ " +
            "ﻉ ﻋ ﻌ ﻊ " + "ﻍ ﻏ ﻐ ﻎ " + "ﻑ ﻓ ﻔ ﻒ " + "ﻕ ﻗ ﻘ ﻖ " + "ﻙ ﻛ ﻜ ﻚ " + "ﻝ ﻟ ﻠ ﻞ " + "ﻡ ﻣ ﻤ ﻢ " + "ﻥ ﻧ ﻨ ﻦ " + "ﻩ ﻫ ﻬ ﻪ " + "ﻭ ﻭ ﻮ ﻮ " +
            "ﻱ ﻳ ﻴ ﻲ " + "ﺓ ﺓ ﺔ ﺔ " + "ﺅ ﺅ ﺆ ﺆ " + "ﺉ ﺋ ﺌ ﺊ " + "\uFEEF \uFBE8 \uFBE9 \uFEF0 " + "ﭖ ﭘ ﭙ ﭗ " + "ﭺ ﭼ ﭽ ﭻ " + "ﮊ ﮊ ﮋ ﮋ " + "ﭪ ﭬ ﭭ ﭫ " + "ﮒ ﮔ ﮕ ﮓ " +
            "ﭦ ﭨ ﭩ ﭧ " + "ﮦ ﮨ ﮩ ﮧ " + "\uFBAE \uFBAE \uFBAF \uFBAF " + "ﮈ ﮈ ﮉ ﮉ " + "ﮌ ﮌ ﮍ ﮍ " + "ﯗ ﯗ ﯘ ﯘ " + "ﯙ ﯙ ﯚ ﯚ " + "ﯛ ﯛ ﯜ ﯜ "
            + "\uFB8E \uFB90 \uFB91 \uFB8F " + "\uFBFC \uFBFE \uFBFF \uFBFD " + "\uFBA4 \uFBA4 \uFBA5 \uFBA5 " + "\uFB9E \uE786 \uE787 \uFB9F " + "\uFBAA \uFBAC \uFBAD \uFBAB " + "\uFBB0 \uFBB0 \uFBB1 \uFBB1 " + "\uFBDE \uFBDE \uFBDF \uFBDF " + "\uFBE4 \uFBE6 \uFBE7 \uFBE5 " + "\uFBD3 \uFBD5 \uFBD6 \uFBD4 " + "\u06D5 \u06D5 \uE7A0 \uE7A0 " + "\u069A \uE73B \uE73C \uE73D " + "\u067C \uE720 \uE721 \uE722 " + "\u06BC \uE789 \uE78A \uE78B " + "\u0685 \uE72C \uE72D \uE72E " + "\u0681 \uE726 \uE727 \uE728 " + "\u06AB \uE765 \uE766 \uE767 " + "\u06CE \uE799 \uE79A \uE79B " + "\u06B5 \uE777 \uE778 \uE779 " + "\u0689 \u0689 \uE72F \uE72F " + "\u0693 \u0693 \uE735 \uE735 " + "\u0696 \u0696 \uE738 \uE738 " + "\u06CD \u06CD \uE798 \uE798 " + "\u0695 \u0695 \uE737 \uE737 " + "\u06C3 \u06C3 \uE795 \uE795 "
            + "\u0620 \uE700 \uE701 \uE702 " + "\u063B \uE703 \uE704 \uE705 " + "\u063C \uE706 \uE707 \uE708 " + "\u063D \uE709 \uE70A \uE70B " + "\u063E \uE70C \uE70D \uE70E " + "\u063F \uE70F \uE710 \uE711 " + "\u066E \uE712 \uE713 \uE714 " + "\u066F \uE715 \uE716 \uE717 "
            + "\u0671 \u0671 \uFB51 \uFB51 " + "\u0672 \u0672 \uE718 \uE718 " + "\u0673 \u0673 \uE719 \uE719 " + "\u0675 \u0675 \uE71A \uE71A " + "\u0676 \u0676 \uE71B \uE71B " + "\u0677 \u0677 \uE71C \uE71C " + "\u0678 \uE71D \uE71E \uE71F " + "\u067A \uFB60 \uFB61 \uFB5F "
            + "\u067B \uFB54 \uFB55 \uFB53 " + "\u067D \uE723 \uE724 \uE725 " + "\u067F \uFB64 \uFB65 \uFB63 " + "\u0680 \uFB5C \uFB5D \uFB5B " + "\u0682 \uE729 \uE72A \uE72B " + "\u0683 \uFB78 \uFB79 \uFB77 " + "\u0684 \uFB74 \uFB75 \uFB73 " + "\u0687 \uFB80 \uFB81 \uFB7F "
            + "\u068A \u068A \uE730 \uE730 " + "\u068B \u068B \uE731 \uE731 " + "\u068C \u068C \uFB85 \uFB85 " + "\u068D \u068D \uFB83 \uFB83 " + "\u068E \u068E \uFB87 \uFB87 " + "\u068F \u068F \uE732 \uE732 " + "\u0690 \u0690 \uE733 \uE733 " + "\u0692 \u0692 \uE734 \uE734 "
            + "\u0694 \u0694 \uE736 \uE736 " + "\u0697 \u0697 \uE739 \uE739 " + "\u0699 \u0699 \uE73A \uE73A " + "\u069B \uE73E \uE73F \uE740 " + "\u069C \uE741 \uE742 \uE743 " + "\u069D \uE744 \uE745 \uE746 " + "\u069E \uE747 \uE748 \uE749 " + "\u069F \uE74A \uE74B \uE74C "
            + "\u06A0 \uE74D \uE74E \uE74F " + "\u06A1 \uE750 \uE751 \uE752 " + "\u06A2 \uE753 \uE754 \uE755 " + "\u06A3 \uE756 \uE757 \uE758 " + "\u06A5 \uE759 \uE75A \uE75B " + "\u06A6 \uFB70 \uFB71 \uFB6F " + "\u06A7 \uE75C \uE75D \uE75E " + "\u06A8 \uE75F \uE760 \uE761 "
            + "\u06AA \uE762 \uE763 \uE764 " + "\u06AC \uE768 \uE769 \uE76A " + "\u06AE \uE76B \uE76C \uE76D " + "\u06B0 \uE76E \uE76F \uE770 " + "\u06B1 \uFB9C \uFB9D \uFB9B " + "\u06B2 \uE771 \uE772 \uE773 " + "\u06B3 \uFB98 \uFB99 \uFB97 " + "\u06B4 \uE774 \uE775 \uE776 "
            + "\u06B6 \uE77A \uE77B \uE77C " + "\u06B7 \uE77D \uE77E \uE77F " + "\u06B8 \uE780 \uE781 \uE782 " + "\u06B9 \uE783 \uE784 \uE785 " + "\u06BB \uFBA2 \uFBA3 \uFBA1 " + "\u06BD \uE78C \uE78D \uE78E " + "\u06BF \uE78F \uE790 \uE791 " + "\u06C2 \uE792 \uE793 \uE794 "
            + "\u06C4 \u06C4 \uE796 \uE796 " + "\u06C5 \u06C5 \uFBE1 \uFBE1 " + "\u06C9 \u06C9 \uFBE3 \uFBE3 " + "\u06CA \u06CA \uE797 \uE797 " + "\u06CF \u06CF \uE79C \uE79C " + "\u06D1 \uE79D \uE79E \uE79F " + "\u06EE \u06EE \uE7A1 \uE7A1 " + "\u06EF \u06EF \uE7A2 \uE7A2 "
            + "\u06FA \uE7A3 \uE7A4 \uE7A5 " + "\u06FB \uE7A6 \uE7A7 \uE7A8 " + "\u06FC \uE7A9 \uE7AA \uE7AB " + "\u06FF \uE7AC \uE7AD \uE7AE " + "\u0750 \uE7AF \uE7B0 \uE7B1 " + "\u0751 \uE7B2 \uE7B3 \uE7B4 " + "\u0752 \uE7B5 \uE7B6 \uE7B7 " + "\u0753 \uE7B8 \uE7B9 \uE7BA "
            + "\u0754 \uE7BB \uE7BC \uE7BD " + "\u0755 \uE7BE \uE7BF \uE7C0 " + "\u0756 \uE7C1 \uE7C2 \uE7C3 " + "\u0757 \uE7C4 \uE7C5 \uE7C6 " + "\u0758 \uE7C7 \uE7C8 \uE7C9 " + "\u0759 \u0759 \uE7CA \uE7CA " + "\u075A \u075A \uE7CB \uE7CB " + "\u075B \u075B \uE7CC \uE7CC "
            + "\u075C \uE7CD \uE7CE \uE7CF " + "\u075D \uE7D0 \uE7D1 \uE7D2 " + "\u075E \uE7D3 \uE7D4 \uE7D5 " + "\u075F \uE7D6 \uE7D7 \uE7D8 " + "\u0760 \uE7D9 \uE7DA \uE7DB " + "\u0761 \uE7DC \uE7DD \uE7DE " + "\u0762 \uE7DF \uE7E0 \uE7E1 " + "\u0763 \uE7E2 \uE7E3 \uE7E4 "
            + "\u0764 \uE7E5 \uE7E6 \uE7E7 " + "\u0765 \uE7E8 \uE7E9 \uE7EA " + "\u0766 \uE7EB \uE7EC \uE7ED " + "\u0767 \uE7EE \uE7EF \uE7F0 " + "\u0768 \uE7F1 \uE7F2 \uE7F3 " + "\u0769 \uE7F4 \uE7F5 \uE7F6 " + "\u076A \uE7F7 \uE7F8 \uE7F9 " + "\u076B \u076B \uE7FA \uE7FA "
            + "\u076C \u076C \uE7FB \uE7FB " + "\u076D \uE7FC \uE7FD \uE7FE " + "\u076E \uE7FF \uE800 \uE801 " + "\u076F \uE802 \uE803 \uE804 " + "\u0770 \uE805 \uE806 \uE807 " + "\u0771 \u0771 \uE808 \uE808 " + "\u0772 \uE809 \uE80A \uE80B " + "\u0773 \u0773 \uE80C \uE80C "
            + "\u0774 \u0774 \uE80D \uE80D " + "\u0775 \uE80E \uE80F \uE810 " + "\u0776 \uE811 \uE812 \uE813 " + "\u0777 \uE814 \uE815 \uE816 " + "\u0778 \u0778 \uE817 \uE817 " + "\u0779 \u0779 \uE818 \uE818 " + "\u077A \uE819 \uE81A \uE81B " + "\u077B \uE81C \uE81D \uE81E "
            + "\u077C \uE81F \uE820 \uE821 " + "\u077D \uE822 \uE823 \uE824 " + "\u077E \uE825 \uE826 \uE827 " + "\u077F \uE828 \uE829 \uE82A " + "\u08A0 \uE82B \uE82C \uE82D " + "\u08A1 \uE82E \uE82F \uE830 " + "\u08A2 \uE831 \uE832 \uE833 " + "\u08A3 \uE834 \uE835 \uE836 "
            + "\u08A4 \uE837 \uE838 \uE839 " + "\u08A5 \uE83A \uE83B \uE83C " + "\u08A6 \uE83D \uE83E \uE83F " + "\u08A7 \uE840 \uE841 \uE842 " + "\u08A8 \uE843 \uE844 \uE845 " + "\u08A9 \uE846 \uE847 \uE848 " + "\u08AA \u08AA \uE849 \uE849 " + "\u08AB \u08AB \uE84A \uE84A "
            + "\u08AE \u08AE \uE84B \uE84B " + "\u08AF \uE84C \uE84D \uE84E " + "\u08B0 \uE84F \uE850 \uE851 " + "\u08B2 \u08B2 \uE852 \uE852 " + "\u08B3 \uE853 \uE854 \uE855 " + "\u08B4 \uE856 \uE857 \uE858 " + "\u08B6 \uE859 \uE85A \uE85B " + "\u08B7 \uE85C \uE85D \uE85E "
            + "\u08B8 \uE85F \uE860 \uE861 " + "\u08B9 \u08B9 \uE862 \uE862 " + "\u08BA \uE863 \uE864 \uE865 " + "\u08BB \uE866 \uE867 \uE868 " + "\u08BC \uE869 \uE86A \uE86B " + "\u08BD \uE86C \uE86D \uE86E " + "\u08BE \uE86F \uE870 \uE871 ";
        private static readonly string lamAlefLigs = "ﻵﻶﻷﻸﻹﻺﻻﻼ";
        private static readonly int[] _shapeIdx = BuildShapeIdx();
        private static readonly bool[] _leftConn = BuildConnSet(left_connectors);
        private static readonly bool[] _rightConn = BuildConnSet(right_connectors);
        private static int[] BuildShapeIdx() { int[] a = new int[0x900]; for (int i = 0; i < a.Length; i++) a[i] = -1; for (int i = 0; i < arabic_chars.Length; i++) { int c = arabic_chars[i]; if (c < a.Length && a[c] < 0) a[c] = i; } return a; }
        private static bool[] BuildConnSet(string s) { bool[] a = new bool[0x900]; for (int i = 0; i < s.Length; i++) { int c = s[i]; if (c < a.Length) a[c] = true; } return a; }
        private static int ShapeIdx(char c) { return c < (char)0x900 ? _shapeIdx[c] : -1; }
        private static bool LeftConn(char c) { return c < (char)0x900 && _leftConn[c]; }
        private static bool RightConn(char c) { return c < (char)0x900 && _rightConn[c]; }
        private static char ShapeSingleEx(string text, int i, int mode, out string extra)
        {
            extra = null;
            int N = text.Length;
            char current = text[i];
            if (current == 'ء') return 'ﺀ';
            int bidx = brackets.IndexOf(current);
            if (bidx >= 0) return (bidx % 2 == 0) ? brackets[bidx + 1] : brackets[bidx - 1];
            int ai = ShapeIdx(current);
            if (ai < 0) return current;
            int pj = i - 1;
            while (pj >= 0 && IsArabicMark(text[pj])) pj--;
            bool prevConn = (pj >= 0 && LeftConn(text[pj]));
            int nj = i + 1;
            while (nj < N && IsArabicMark(text[nj])) nj++;
            bool nextConn = (nj < N && RightConn(text[nj]));
            int pos = 0;
            if (prevConn && nextConn) pos = 4;
            else if (prevConn) pos = 6;
            else if (nextConn) pos = 2;
            char shp = unicode_map[ai * 8 + pos];
            if (shp >= (char)0xE700 && shp <= (char)0xE8FF)
            {
                if (mode > 0 && _shapePua372) return shp;
                if (shp == (char)0xE7A0) return 'ﻪ';
                if (mode > 0 && UiJoinOn)
                {
                    if (UiComposeOn) { char ap = ApproxForm368(current, pos, mode, out extra); if (ap != '\0') return ap; }
                }
                return current;
            }
            return shp;
        }
        private static char ApproxForm368(char c, int pos, int mode, out string extra)
        {
            extra = null;
            if (c == '\u06AA') { if (pos == 2) return '\uFEDB'; if (pos == 4) return '\uFEDC'; return '\0'; }
            if (pos == 0) return '\0';
            bool full = mode >= 2;
            if (!full && !UiJoinInputBase) return '\0';
            string ex; char baseC;
            switch (c)
            {
                case '\u06CE': ex = "\u065A"; baseC = '\u06CC'; break;
                case '\u06B5': ex = "\u065A"; baseC = '\u0644'; break;
                case '\u0681': ex = "\u0654"; baseC = '\u062D'; break;
                case '\u0685': ex = "\u06DB"; baseC = '\u062D'; break;
                case '\u069A': ex = "\u06EC\u065C"; baseC = '\u0633'; break;
                case '\u067C': ex = "\u06EA"; baseC = '\u062A'; break;
                case '\u06BC': ex = "\u06EA"; baseC = '\u0646'; break;
                case '\u06AB': ex = "\u06EB"; baseC = '\u06A9'; break;
                case '\u0696': if (pos != 6) return '\0'; ex = "\u06EC\u065C"; baseC = '\u0631'; break;
                case '\u0689': if (pos != 6) return '\0'; ex = "\u06EA"; baseC = '\u062F'; break;
                case '\u0693': if (pos != 6) return '\0'; ex = "\u06EA"; baseC = '\u0631'; break;
                case '\u06A0': if (!UiJoin370On) return '\0'; ex = "\u06DB"; baseC = '\u0639'; break;
                case '\u06AC': if (!UiJoin370On) return '\0'; ex = "\u06EC"; baseC = '\u06A9'; break;
                case '\u0762': if (!UiJoin370On) return '\0'; ex = "\u06EC"; baseC = '\u06A9'; break;
                case '\u0763': if (!UiJoin370On) return '\0'; ex = "\u06DB"; baseC = '\u06A9'; break;
                case '\u06BD': if (!UiJoin370On) return '\0'; ex = null; baseC = '\u067E'; break;
                case '\u06CF': if (!UiJoin370On || pos != 6) return '\0'; ex = "\u06EC"; baseC = '\u0648'; break;
                default: return '\0';
            }
            char f = FormOf368(baseC, pos);
            if (f == '\0') return '\0';
            if (full) extra = ex;
            return f;
        }
        private static char FormOf368(char baseLetter, int pos)
        {
            int ai = ShapeIdx(baseLetter); if (ai < 0) return '\0';
            char f = unicode_map[ai * 8 + pos];
            if (f >= (char)0xE700 && f <= (char)0xE8FF) return '\0';
            return f;
        }
        private static char LamAlefLigatureExt(string text, int i, out int alefIdx)
        {
            alefIdx = -1;
            if (i >= text.Length || text[i] != 'ل') return '\0';
            int j = i + 1;
            while (j < text.Length && IsArabicMark(text[j])) j++;
            if (j >= text.Length) return '\0';
            char a = text[j];
            if (a != 'ا' && a != 'أ' && a != 'إ' && a != 'آ') return '\0';
            alefIdx = j;
            int pj = i - 1;
            while (pj >= 0 && IsArabicMark(text[pj])) pj--;
            bool final = (pj >= 0 && LeftConn(text[pj]));
            if (a == 'آ') return final ? 'ﻶ' : 'ﻵ';
            if (a == 'أ') return final ? 'ﻸ' : 'ﻷ';
            if (a == 'إ') return final ? 'ﻺ' : 'ﻹ';
            return final ? 'ﻼ' : 'ﻻ';
        }
        public static string ShapeLogicalArabicEx(string text, int mode)
        {
            if (string.IsNullOrEmpty(text)) return text;
            int N = text.Length;
            StringBuilder sb = new StringBuilder(N + 8);
            int i = 0;
            while (i < N)
            {
                int alefIdx;
                char lig = LamAlefLigatureExt(text, i, out alefIdx);
                if (lig != '\0')
                {
                    sb.Append(lig);
                    for (int m = i + 1; m < alefIdx; m++) sb.Append(text[m]);
                    i = alefIdx + 1; continue;
                }
                char c = text[i];
                if (brackets.IndexOf(c) >= 0) sb.Append(c);
                else { string extra; sb.Append(ShapeSingleEx(text, i, mode, out extra)); if (extra != null) sb.Append(extra); }
                int j = i + 1;
                while (j < N && IsArabicMark(text[j])) { sb.Append(text[j]); j++; }
                i = j;
            }
            return sb.ToString();
        }
        public static string ShapeTagAware(string text, bool rich) { return ShapeTagAwareEx(text, rich, 0); }
        public static string ShapeTagAwareEx(string text, bool rich, int mode)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (!rich || text.IndexOf('<') < 0) return ShapeLogicalArabicEx(text, mode);
            StringBuilder outSb = new StringBuilder(text.Length);
            int i = 0, N = text.Length, segStart = 0;
            while (i < N)
            {
                if (text[i] == '<')
                {
                    int e;
                    if (IsUnityTagAt(text, i, out e))
                    {
                        if (i > segStart) { string seg = text.Substring(segStart, i - segStart); outSb.Append(HasArabic(seg) ? ShapeLogicalArabicEx(seg, mode) : seg); }
                        outSb.Append(text, i, e - i + 1);
                        i = e + 1; segStart = i; continue;
                    }
                }
                i++;
            }
            if (segStart < N) { string seg2 = text.Substring(segStart); outSb.Append(HasArabic(seg2) ? ShapeLogicalArabicEx(seg2, mode) : seg2); }
            return outSb.ToString();
        }
        private static bool[] MarkTags(string s)
        {
            bool[] tag = new bool[s.Length];
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != '<') continue;
                int e; if (!IsUnityTagAt(s, i, out e)) continue;
                for (int k = i; k <= e; k++) tag[k] = true;
                i = e;
            }
            return tag;
        }
        public static bool HasUnityTags370(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++) { if (s[i] != '<') continue; int e; if (IsUnityTagAt(s, i, out e)) return true; }
            return false;
        }

        // ---- Decoder for text that arrives already shaped and visually reversed ----
        private static char[] _unhackBase371;
        private static byte[] _unhackPos371;
        private static void BuildUnhack371()
        {
            char[] b = new char[0x10000]; byte[] p = new byte[0x10000];
            for (int i = 0; i < arabic_chars.Length; i++) for (int pos = 0; pos <= 6; pos += 2) { int k = i * 8 + pos; if (k >= unicode_map.Length) break; char f = unicode_map[k]; if (f >= (char)0xFB50 && f <= (char)0xFEFC && b[f] == '\0') { b[f] = arabic_chars[i]; p[f] = (byte)pos; } }
            _unhackPos371 = p; _unhackBase371 = b;
        }
        private static bool IsPf371(char c) { return (c >= (char)0xFB50 && c <= (char)0xFDFF && c != (char)0xFD3E && c != (char)0xFD3F) || (c >= (char)0xFE70 && c <= (char)0xFEFC); }
        private static bool IsArabicScript371(char c) { return (c >= (char)0x0600 && c <= (char)0x06FF) || (c >= (char)0x0750 && c <= (char)0x077F) || (c >= (char)0x08A0 && c <= (char)0x08FF) || IsPf371(c); }
        private static int PosOf371(char c) { if (c >= (char)0xFEF5 && c <= (char)0xFEFC) return ((c & 1) == 1) ? 0 : 6; if (_unhackBase371 == null) BuildUnhack371(); return _unhackBase371[c] != '\0' ? _unhackPos371[c] : -1; }
        public static bool DetectVisual371(string body, out bool reversed, out int votesRev, out int votesLog)
        {
            reversed = false; votesRev = 0; votesLog = 0;
            if (string.IsNullOrEmpty(body)) return false;
            int pf = 0, baseL = 0;
            for (int i = 0; i < body.Length; i++) { char c = body[i]; if (IsPf371(c)) pf++; else if (IsArabicLetter(c) && !IsArabicMark(c) && !IsHiddenFormat(c)) baseL++; }
            if (pf < 2 || pf <= baseL) return false;
            int N = body.Length, i0 = 0;
            while (i0 < N)
            {
                if (!IsPf371(body[i0])) { i0++; continue; }
                int j = i0; int first = -1, last = -1;
                while (j < N && (IsPf371(body[j]) || IsArabicMark(body[j]))) { if (IsPf371(body[j])) { if (first < 0) first = j; last = j; } j++; }
                if (first >= 0 && last > first) { int p1 = PosOf371(body[first]), p2 = PosOf371(body[last]); if (p1 == 6 || p1 == 4) votesRev++; else if (p1 == 2) votesLog++; if (p2 == 2 || p2 == 4) votesRev++; else if (p2 == 6) votesLog++; }
                i0 = j;
            }
            reversed = votesRev >= votesLog;
            return true;
        }
        public static string DecodeVisual371(string body, bool reversed)
        {
            if (_unhackBase371 == null) BuildUnhack371();
            char[] a = body.ToCharArray(); int N = a.Length;
            if (reversed)
            {
                int segStart = 0;
                for (int q = 0; q <= N; q++)
                {
                    if (q < N && a[q] != '\n' && a[q] != '\r') continue;
                    int len = q - segStart;
                    if (len > 1)
                    {
                        Array.Reverse(a, segStart, len);
                        int i = segStart;
                        while (i < q)
                        {
                            if (IsArabicScript371(a[i])) { i++; continue; }
                            int j = i; while (j < q && !IsArabicScript371(a[j])) j++;
                            int s = i, e = j - 1;
                            while (s <= e && a[s] == ' ') s++;
                            while (e >= s && a[e] == ' ') e--;
                            if (e > s) Array.Reverse(a, s, e - s + 1);
                            i = j;
                        }
                    }
                    segStart = q + 1;
                }
                for (int k = 0; k + 1 < N; k++) if (char.IsLowSurrogate(a[k]) && char.IsHighSurrogate(a[k + 1])) { char t = a[k]; a[k] = a[k + 1]; a[k + 1] = t; k++; }
            }
            StringBuilder sb = new StringBuilder(N + 8);
            for (int i = 0; i < N; i++)
            {
                char c = a[i];
                if (c >= (char)0xFEF5 && c <= (char)0xFEFC) { sb.Append('\u0644'); sb.Append(c <= (char)0xFEF6 ? '\u0622' : (c <= (char)0xFEF8 ? '\u0623' : (c <= (char)0xFEFA ? '\u0625' : '\u0627'))); continue; }
                if (IsPf371(c) && _unhackBase371[c] != '\0') { sb.Append(_unhackBase371[c]); continue; }
                sb.Append(c);
            }
            return sb.ToString();
        }
        private static int _unhackLogUi371 = 0;
        public static string UnhackUi371(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 8000) return text;
            bool rev; int vr, vl;
            if (!DetectVisual371(text, out rev, out vr, out vl) || !rev) return text;
            string dec = DecodeVisual371(text, true);
            if (_unhackLogUi371 < UiLogCap398(20)) { _unhackLogUi371++; Log("UIUNHACK", "reversed votes=" + vr + "/" + vl + " '" + Excerpt(text) + "' -> '" + Excerpt(dec) + "'"); }
            return dec;
        }
        private const int TK_TEXT = 0, TK_OPEN = 1, TK_CLOSE = 2, TK_NL = 3, TK_SELF = 4;
        private class Tok372 { public int Kind; public string S; }
        private static int _unhackLogUi372 = 0;
        public static string UnhackUi372(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 8000 || !HasPresentationForms(text)) return text;
            List<Tok372> toks = new List<Tok372>();
            StringBuilder plain = new StringBuilder(text.Length);
            int i = 0, N = text.Length, segStart = 0;
            while (i < N)
            {
                char c = text[i]; int e;
                if (c == '<' && IsUnityTagAt(text, i, out e))
                {
                    if (i > segStart) { toks.Add(new Tok372 { Kind = TK_TEXT, S = text.Substring(segStart, i - segStart) }); plain.Append(text, segStart, i - segStart); }
                    string tg = text.Substring(i, e - i + 1);
                    int kind = (tg.Length > 1 && tg[1] == '/') ? TK_CLOSE : ((tg.Length > 5 && tg.Substring(1, 4).ToLowerInvariant() == "quad") ? TK_SELF : TK_OPEN);
                    toks.Add(new Tok372 { Kind = kind, S = tg });
                    i = e + 1; segStart = i; continue;
                }
                if (c == '\n' || c == '\r')
                {
                    if (i > segStart) { toks.Add(new Tok372 { Kind = TK_TEXT, S = text.Substring(segStart, i - segStart) }); plain.Append(text, segStart, i - segStart); }
                    toks.Add(new Tok372 { Kind = TK_NL, S = c.ToString() }); i++; segStart = i; continue;
                }
                i++;
            }
            if (segStart < N) { toks.Add(new Tok372 { Kind = TK_TEXT, S = text.Substring(segStart) }); plain.Append(text, segStart, N - segStart); }
            bool rev; int vr, vl;
            if (!DetectVisual371(plain.ToString(), out rev, out vr, out vl) || !rev) return text;
            StringBuilder sb = new StringBuilder(N + 16);
            int ls = 0;
            for (int k = 0; k <= toks.Count; k++)
            {
                if (k < toks.Count && toks[k].Kind != TK_NL) continue;
                EmitLine372(toks, ls, k, sb);
                if (k < toks.Count) sb.Append(toks[k].S);
                ls = k + 1;
            }
            string dec = sb.ToString();
            if (_unhackLogUi372 < UiLogCap398(20)) { _unhackLogUi372++; Log("UIUNHACK", "tag-aware reversed votes=" + vr + "/" + vl + " tokens=" + toks.Count + " '" + Excerpt(text) + "' -> '" + Excerpt(dec) + "'"); }
            return dec;
        }
        private static void EmitLine372(List<Tok372> toks, int a, int b, StringBuilder sb)
        {
            int lat = 0, arb = 0;
            for (int k = a; k < b; k++)
            {
                if (toks[k].Kind != TK_TEXT) continue;
                string s = toks[k].S;
                for (int q = 0; q < s.Length; q++) { char c = s[q]; if (IsArabicScript371(c)) { if (IsPf371(c) || (IsArabicLetter(c) && !IsArabicMark(c) && !IsHiddenFormat(c))) arb++; } else if (char.IsLetter(c)) lat++; }
            }
            if (lat > arb)
            {
                for (int k = a; k < b; k++) { if (toks[k].Kind == TK_TEXT) sb.Append(DecodeVisual371(InPlaceRuns372(toks[k].S), false)); else sb.Append(toks[k].S); }
                return;
            }
            EmitSpan372(toks, a, b, sb);
        }
        private static void EmitSpan372(List<Tok372> toks, int a, int b, StringBuilder sb)
        {
            List<int> cs = new List<int>(), ce = new List<int>();
            int k = a;
            while (k < b)
            {
                if (toks[k].Kind == TK_OPEN)
                {
                    int depth = 1, j = k + 1;
                    while (j < b && depth > 0) { if (toks[j].Kind == TK_OPEN) depth++; else if (toks[j].Kind == TK_CLOSE) depth--; if (depth > 0) j++; }
                    if (j < b) { cs.Add(k); ce.Add(j + 1); k = j + 1; } else { cs.Add(k); ce.Add(k + 1); k++; }
                }
                else { cs.Add(k); ce.Add(k + 1); k++; }
            }
            for (int c = cs.Count - 1; c >= 0; c--)
            {
                int s = cs[c], e = ce[c];
                Tok372 t = toks[s];
                if (t.Kind == TK_TEXT) sb.Append(DecodeVisual371(t.S, true));
                else if (t.Kind == TK_OPEN && e - s >= 2 && toks[e - 1].Kind == TK_CLOSE) { sb.Append(t.S); EmitSpan372(toks, s + 1, e - 1, sb); sb.Append(toks[e - 1].S); }
                else sb.Append(t.S);
            }
        }
        private static string InPlaceRuns372(string s)
        {
            char[] a = s.ToCharArray(); int N = a.Length; bool any = false;
            int i = 0;
            while (i < N)
            {
                if (!IsArabicScript371(a[i])) { i++; continue; }
                int j = i, lastA = i;
                while (j < N && (IsArabicScript371(a[j]) || a[j] == ' ')) { if (IsArabicScript371(a[j])) lastA = j; j++; }
                if (lastA > i) { Array.Reverse(a, i, lastA - i + 1); any = true; }
                i = j;
            }
            return any ? new string(a) : s;
        }
        public static string ShapeTagAware373(string text, bool rich, int mode)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (!rich || text.IndexOf('<') < 0) return ShapeLogicalArabicEx(text, mode);
            StringBuilder ps = new StringBuilder(text.Length); List<int> tagAt = null; List<string> tags = null;
            int i = 0, N = text.Length, segStart = 0;
            while (i < N)
            {
                if (text[i] == '<')
                {
                    int e;
                    if (IsUnityTagAt(text, i, out e))
                    {
                        if (tags == null) { tagAt = new List<int>(); tags = new List<string>(); }
                        ps.Append(text, segStart, i - segStart); tagAt.Add(ps.Length); tags.Add(text.Substring(i, e - i + 1));
                        i = e + 1; segStart = i; continue;
                    }
                }
                i++;
            }
            if (tags == null) return ShapeLogicalArabicEx(text, mode);
            ps.Append(text, segStart, N - segStart);
            string plain = ps.ToString();
            if (!HasArabic(plain)) return text;
            int[] map = new int[plain.Length + 1];
            string shaped = ShapeLogicalMap373(plain, mode, map);
            StringBuilder sb = new StringBuilder(shaped.Length + (N - plain.Length));
            int tk = 0, pos = 0;
            for (int p = 0; p <= plain.Length && tk < tags.Count; p++)
            {
                while (tk < tags.Count && tagAt[tk] == p) { int op = map[p]; if (op > pos) { sb.Append(shaped, pos, op - pos); pos = op; } sb.Append(tags[tk]); tk++; }
            }
            if (pos < shaped.Length) sb.Append(shaped, pos, shaped.Length - pos);
            return sb.ToString();
        }
        private static string ShapeLogicalMap373(string text, int mode, int[] map)
        {
            int N = text.Length; StringBuilder sb = new StringBuilder(N + 8); int i = 0;
            while (i < N)
            {
                map[i] = sb.Length;
                int alefIdx; char lig = LamAlefLigatureExt(text, i, out alefIdx);
                if (lig != '\0')
                {
                    sb.Append(lig);
                    for (int m = i + 1; m < alefIdx; m++) { map[m] = sb.Length; sb.Append(text[m]); }
                    map[alefIdx] = sb.Length; i = alefIdx + 1; continue;
                }
                char c = text[i];
                if (brackets.IndexOf(c) >= 0) sb.Append(c);
                else { string extra; sb.Append(ShapeSingleEx(text, i, mode, out extra)); if (extra != null) sb.Append(extra); }
                int j = i + 1;
                while (j < N && IsArabicMark(text[j])) { map[j] = sb.Length; sb.Append(text[j]); j++; }
                i = j;
            }
            map[N] = sb.Length;
            return sb.ToString();
        }
        private class Tel373 { public char C; public int St; public string Self; }
        private static int _unhackLogUi373 = 0;
        private static string TagName373(string tg)
        {
            int i = 1; if (i < tg.Length && tg[i] == '/') i++;
            int s = i; while (i < tg.Length && ((tg[i] >= 'a' && tg[i] <= 'z') || (tg[i] >= 'A' && tg[i] <= 'Z'))) i++;
            return tg.Substring(s, i - s).ToLowerInvariant();
        }
        private static int StackId373(List<string[]> stacks, List<string> cur)
        {
            for (int k = 0; k < stacks.Count; k++)
            {
                string[] s = stacks[k]; if (s.Length != cur.Count) continue;
                bool eq = true; for (int q = 0; q < s.Length; q++) if (!string.Equals(s[q], cur[q], StringComparison.Ordinal)) { eq = false; break; }
                if (eq) return k;
            }
            stacks.Add(cur.ToArray()); return stacks.Count - 1;
        }
        private static void EmitTransition373(StringBuilder sb, string[] from, string[] to)
        {
            int p = 0; while (p < from.Length && p < to.Length && string.Equals(from[p], to[p], StringComparison.Ordinal)) p++;
            for (int k = from.Length - 1; k >= p; k--) sb.Append("</").Append(TagName373(from[k])).Append('>');
            for (int k = p; k < to.Length; k++) sb.Append(to[k]);
        }
        public static string UnhackUi373(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 8000 || !HasPresentationForms(text)) return text;
            if (_unhackBase371 == null) BuildUnhack371();
            List<string[]> stacks = new List<string[]>(); stacks.Add(new string[0]);
            List<string> cur = new List<string>(); int curId = 0;
            List<Tel373> el = new List<Tel373>(text.Length);
            StringBuilder plain = new StringBuilder(text.Length);
            int i = 0, N = text.Length;
            while (i < N)
            {
                char c = text[i]; int e;
                if (c == '<' && IsUnityTagAt(text, i, out e))
                {
                    string tg = text.Substring(i, e - i + 1);
                    if (tg.Length > 1 && tg[1] == '/')
                    {
                        string nm = TagName373(tg); int k = cur.Count - 1;
                        while (k >= 0 && TagName373(cur[k]) != nm) k--;
                        if (k >= 0) { cur.RemoveAt(k); curId = StackId373(stacks, cur); }
                    }
                    else if (TagName373(tg) == "quad") { el.Add(new Tel373 { C = (char)0xFFFC, St = curId, Self = tg }); plain.Append((char)0xFFFC); }
                    else { cur.Add(tg); curId = StackId373(stacks, cur); }
                    i = e + 1; continue;
                }
                el.Add(new Tel373 { C = c, St = curId }); plain.Append(c); i++;
            }
            bool rev; int vr, vl;
            if (!DetectVisual371(plain.ToString(), out rev, out vr, out vl) || !rev) return text;
            int M = el.Count; int[] ord = new int[M]; for (int k = 0; k < M; k++) ord[k] = k;
            int ls = 0;
            for (int k = 0; k <= M; k++)
            {
                if (k < M && el[k].C != '\n' && el[k].C != '\r') continue;
                DecodeLine373(el, ord, ls, k);
                ls = k + 1;
            }
            StringBuilder sb = new StringBuilder(N + 16);
            string[] prev = stacks[0];
            for (int k = 0; k < M; k++)
            {
                Tel373 t = el[ord[k]]; string[] st = stacks[t.St];
                if (!object.ReferenceEquals(st, prev)) { EmitTransition373(sb, prev, st); prev = st; }
                if (t.Self != null) { sb.Append(t.Self); continue; }
                char c = t.C;
                if (c >= (char)0xFEF5 && c <= (char)0xFEFC) { sb.Append((char)0x0644); sb.Append(c <= (char)0xFEF6 ? (char)0x0622 : (c <= (char)0xFEF8 ? (char)0x0623 : (c <= (char)0xFEFA ? (char)0x0625 : (char)0x0627))); continue; }
                if (IsPf371(c) && _unhackBase371[c] != '\0') { sb.Append(_unhackBase371[c]); continue; }
                sb.Append(c);
            }
            EmitTransition373(sb, prev, stacks[0]);
            string dec = sb.ToString();
            if (_unhackLogUi373 < UiLogCap398(20)) { _unhackLogUi373++; Log("UIUNHACK", "v3 tag-carry reversed votes=" + vr + "/" + vl + " chars=" + M + " stacks=" + stacks.Count + " '" + Excerpt(text) + "' -> '" + Excerpt(dec) + "'"); }
            return dec;
        }
        private static void DecodeLine373(List<Tel373> el, int[] ord, int a, int b)
        {
            int len = b - a; if (len < 2) return;
            int lat = 0, arb = 0, pf377 = 0;
            for (int k = a; k < b; k++) { char c = el[ord[k]].C; if (IsArabicScript371(c)) { if (IsPf371(c)) pf377++; if (IsPf371(c) || (IsArabicLetter(c) && !IsArabicMark(c) && !IsHiddenFormat(c))) arb++; } else if (char.IsLetter(c)) lat++; }
            if (UiUnhackSymbolsOn && pf377 == 0) return;
            bool[] odd393 = UiPairInReversed393On ? new bool[len] : null;
            if (lat > arb)
            {
                int i = a;
                while (i < b)
                {
                    if (!IsArabicScript371(el[ord[i]].C)) { i++; continue; }
                    int j = i, lastA = i;
                    while (j < b && (IsArabicScript371(el[ord[j]].C) || el[ord[j]].C == ' ')) { if (IsArabicScript371(el[ord[j]].C)) lastA = j; j++; }
                    if (lastA > i) { Array.Reverse(ord, i, lastA - i + 1); UiToggle393(odd393, i - a, lastA - a); }
                    i = j;
                }
                return;
            }
            Array.Reverse(ord, a, len); UiToggle393(odd393, 0, len - 1);
            int q = a;
            while (q < b)
            {
                if (IsArabicScript371(el[ord[q]].C)) { q++; continue; }
                int j = q; while (j < b && !IsArabicScript371(el[ord[j]].C)) j++;
                int s = q, e = j - 1;
                if (UiUnhackSymbolsOn)
                {
                    while (s <= e && !IsLtrStrong377(el[ord[s]].C)) { el[ord[s]].C = MirrorGlyph377(el[ord[s]].C); s++; }
                    while (e >= s && !IsLtrStrong377(el[ord[e]].C)) { el[ord[e]].C = MirrorGlyph377(el[ord[e]].C); e--; }
                }
                else
                {
                    while (s <= e && el[ord[s]].C == ' ') s++;
                    while (e >= s && el[ord[e]].C == ' ') e--;
                }
                if (e > s) { Array.Reverse(ord, s, e - s + 1); UiToggle393(odd393, s - a, e - a); }
                q = j;
            }
            for (int k = a; k + 1 < b; k++) if ((odd393 == null || (odd393[k - a] && odd393[k + 1 - a])) && char.IsLowSurrogate(el[ord[k]].C) && char.IsHighSurrogate(el[ord[k + 1]].C)) { int tmp = ord[k]; ord[k] = ord[k + 1]; ord[k + 1] = tmp; k++; }
        }

        // ---- Ordering: bidi classes, levels, reordering, mirrored characters ----
        private const byte U_L = 0;
        private const byte U_R = 1;
        private const byte U_AL = 2;
        private const byte U_EN = 3;
        private const byte U_ES = 4;
        private const byte U_ET = 5;
        private const byte U_AN = 6;
        private const byte U_CS = 7;
        private const byte U_NSM = 8;
        private const byte U_WS = 9;
        private const byte U_ON = 10;
        private const byte U_BN = 11;
        public static string HideFormatUi369(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            char[] a = null;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\u200B' || !(IsHiddenFormat(c) || c == '\u200E' || c == '\u200F')) continue;
                if (a == null) a = s.ToCharArray();
                a[i] = '\u200B';
            }
            return a == null ? s : new string(a);
        }
        private static bool IsHiddenFormat(char c)
        {
            int u = (int)c;
            return (u >= 0x200B && u <= 0x200D) || (u >= 0x202A && u <= 0x202E) || (u >= 0x2060 && u <= 0x2064) || (u >= 0x2066 && u <= 0x206F)
                || u == 0x061C || u == 0x180E || u == 0xFEFF || u == 0x00AD;
        }
        private static bool IsEuroDigit(char c)
        {
            return (c >= (char)0xFF10 && c <= (char)0xFF19) || c == (char)0x00B2 || c == (char)0x00B3 || c == (char)0x00B9
                || c == (char)0x2070 || (c >= (char)0x2074 && c <= (char)0x2079) || (c >= (char)0x2080 && c <= (char)0x2089);
        }
        private static bool IsLetterSprite(char c) { return (c >= (char)0xF100 && c <= (char)0xF1FF) || (c >= (char)0xD400 && c <= (char)0xD7FF); }
        private static bool IsAsianBracket(char c)
        {
            if (c >= (char)0x3008 && c <= (char)0x3011) return true;
            if (c >= (char)0x3014 && c <= (char)0x301B) return true;
            if (c == (char)0xFF08 || c == (char)0xFF09 || c == (char)0xFF3B || c == (char)0xFF3D || c == (char)0xFF5B || c == (char)0xFF5D
                || c == (char)0xFF5F || c == (char)0xFF60 || c == (char)0xFF62 || c == (char)0xFF63) return true;
            if (c >= (char)0x27E6 && c <= (char)0x27EF) return true;
            return c == (char)0x2329 || c == (char)0x232A;
        }
        private static bool IsBidiBracket(char c) { return c == '(' || c == ')' || c == '[' || c == ']' || c == '{' || c == '}'; }
        private const string MirFrom377 = "\u0F3A\u0F3B\u0F3C\u0F3D\u169B\u169C\u2039\u203A\u2045\u2046\u207D\u207E\u208D\u208E\u2208\u2209\u220A\u220B\u220C\u220D\u2215\u221F\u2220\u2221\u2222\u2224\u223C\u223D\u2243\u2245\u224C\u2252\u2253\u2254\u2255\u2264\u2265\u2266\u2267\u2268\u2269\u226A\u226B\u226E\u226F\u2270\u2271\u2272\u2273\u2274\u2275\u2276\u2277\u2278\u2279\u227A\u227B\u227C\u227D\u227E\u227F\u2280\u2281\u2282\u2283\u2284\u2285\u2286\u2287\u2288\u2289\u228A\u228B\u228F\u2290\u2291\u2292\u2298\u22A2\u22A3\u22A6\u22A8\u22A9\u22AB\u22B0\u22B1\u22B2\u22B3\u22B4\u22B5\u22B6\u22B7\u22B8\u22C9\u22CA\u22CB\u22CC\u22CD\u22D0\u22D1\u22D6\u22D7\u22D8\u22D9\u22DA\u22DB\u22DC\u22DD\u22DE\u22DF\u22E0\u22E1\u22E2\u22E3\u22E4\u22E5\u22E6\u22E7\u22E8\u22E9\u22EA\u22EB\u22EC\u22ED\u22F0\u22F1\u22F2\u22F3\u22F4\u22F6\u22F7\u22FA\u22FB\u22FC\u22FD\u22FE\u2308\u2309\u230A\u230B\u2768\u2769\u276A\u276B\u276C\u276D\u276E\u276F\u2770\u2771\u2772\u2773\u2774\u2775\u27C3\u27C4\u27C5\u27C6\u27C8\u27C9\u27CB\u27CD\u27D5\u27D6\u27DC\u27DD\u27DE\u27E2\u27E3\u27E4\u27E5\u2983\u2984\u2985\u2986\u2987\u2988\u2989\u298A\u298B\u298C\u298D\u298E\u298F\u2990\u2991\u2992\u2993\u2994\u2995\u2996\u2997\u2998\u299B\u29A0\u29A3\u29A4\u29A5\u29A8\u29A9\u29AA\u29AB\u29AC\u29AD\u29AE\u29AF\u29B8\u29C0\u29C1\u29C4\u29C5\u29CF\u29D0\u29D1\u29D2\u29D4\u29D5\u29D8\u29D9\u29DA\u29DB\u29E8\u29E9\u29F5\u29F8\u29F9\u29FC\u29FD\u2A2B\u2A2C\u2A2D\u2A2E\u2A34\u2A35\u2A3C\u2A3D\u2A64\u2A65\u2A79\u2A7A\u2A7B\u2A7C\u2A7D\u2A7E\u2A7F\u2A80\u2A81\u2A82\u2A83\u2A84\u2A85\u2A86\u2A87\u2A88\u2A89\u2A8A\u2A8B\u2A8C\u2A8D\u2A8E\u2A8F\u2A90\u2A91\u2A92\u2A93\u2A94\u2A95\u2A96\u2A97\u2A98\u2A99\u2A9A\u2A9B\u2A9C\u2A9D\u2A9E\u2A9F\u2AA0\u2AA1\u2AA2\u2AA6\u2AA7\u2AA8\u2AA9\u2AAA\u2AAB\u2AAC\u2AAD\u2AAF\u2AB0\u2AB1\u2AB2\u2AB3\u2AB4\u2AB5\u2AB6\u2AB7\u2AB8\u2AB9\u2ABA\u2ABB\u2ABC\u2ABD\u2ABE\u2ABF\u2AC0\u2AC1\u2AC2\u2AC3\u2AC4\u2AC5\u2AC6\u2AC7\u2AC8\u2AC9\u2ACA\u2ACB\u2ACC\u2ACD\u2ACE\u2ACF\u2AD0\u2AD1\u2AD2\u2AD3\u2AD4\u2AD5\u2AD6\u2ADE\u2AE3\u2AE4\u2AE5\u2AEC\u2AED\u2AEE\u2AF7\u2AF8\u2AF9\u2AFA\u2BFE\u2E02\u2E03\u2E04\u2E05\u2E09\u2E0A\u2E0C\u2E0D\u2E1C\u2E1D\u2E20\u2E21\u2E22\u2E23\u2E24\u2E25\u2E26\u2E27\u2E28\u2E29\u2E55\u2E56\u2E57\u2E58\u2E59\u2E5A\u2E5B\u2E5C\uFE59\uFE5A\uFE5B\uFE5C\uFE5D\uFE5E\uFE64\uFE65\uFF1C\uFF1E";
        private const string MirTo377 = "\u0F3B\u0F3A\u0F3D\u0F3C\u169C\u169B\u203A\u2039\u2046\u2045\u207E\u207D\u208E\u208D\u220B\u220C\u220D\u2208\u2209\u220A\u29F5\u2BFE\u29A3\u299B\u29A0\u2AEE\u223D\u223C\u22CD\u224C\u2245\u2253\u2252\u2255\u2254\u2265\u2264\u2267\u2266\u2269\u2268\u226B\u226A\u226F\u226E\u2271\u2270\u2273\u2272\u2275\u2274\u2277\u2276\u2279\u2278\u227B\u227A\u227D\u227C\u227F\u227E\u2281\u2280\u2283\u2282\u2285\u2284\u2287\u2286\u2289\u2288\u228B\u228A\u2290\u228F\u2292\u2291\u29B8\u22A3\u22A2\u2ADE\u2AE4\u2AE3\u2AE5\u22B1\u22B0\u22B3\u22B2\u22B5\u22B4\u22B7\u22B6\u27DC\u22CA\u22C9\u22CC\u22CB\u2243\u22D1\u22D0\u22D7\u22D6\u22D9\u22D8\u22DB\u22DA\u22DD\u22DC\u22DF\u22DE\u22E1\u22E0\u22E3\u22E2\u22E5\u22E4\u22E7\u22E6\u22E9\u22E8\u22EB\u22EA\u22ED\u22EC\u22F1\u22F0\u22FA\u22FB\u22FC\u22FD\u22FE\u22F2\u22F3\u22F4\u22F6\u22F7\u2309\u2308\u230B\u230A\u2769\u2768\u276B\u276A\u276D\u276C\u276F\u276E\u2771\u2770\u2773\u2772\u2775\u2774\u27C4\u27C3\u27C6\u27C5\u27C9\u27C8\u27CD\u27CB\u27D6\u27D5\u22B8\u27DE\u27DD\u27E3\u27E2\u27E5\u27E4\u2984\u2983\u2986\u2985\u2988\u2987\u298A\u2989\u298C\u298B\u2990\u298F\u298E\u298D\u2992\u2991\u2994\u2993\u2996\u2995\u2998\u2997\u2221\u2222\u2220\u29A5\u29A4\u29A9\u29A8\u29AB\u29AA\u29AD\u29AC\u29AF\u29AE\u2298\u29C1\u29C0\u29C5\u29C4\u29D0\u29CF\u29D2\u29D1\u29D5\u29D4\u29D9\u29D8\u29DB\u29DA\u29E9\u29E8\u2215\u29F9\u29F8\u29FD\u29FC\u2A2C\u2A2B\u2A2E\u2A2D\u2A35\u2A34\u2A3D\u2A3C\u2A65\u2A64\u2A7A\u2A79\u2A7C\u2A7B\u2A7E\u2A7D\u2A80\u2A7F\u2A82\u2A81\u2A84\u2A83\u2A86\u2A85\u2A88\u2A87\u2A8A\u2A89\u2A8C\u2A8B\u2A8E\u2A8D\u2A90\u2A8F\u2A92\u2A91\u2A94\u2A93\u2A96\u2A95\u2A98\u2A97\u2A9A\u2A99\u2A9C\u2A9B\u2A9E\u2A9D\u2AA0\u2A9F\u2AA2\u2AA1\u2AA7\u2AA6\u2AA9\u2AA8\u2AAB\u2AAA\u2AAD\u2AAC\u2AB0\u2AAF\u2AB2\u2AB1\u2AB4\u2AB3\u2AB6\u2AB5\u2AB8\u2AB7\u2ABA\u2AB9\u2ABC\u2ABB\u2ABE\u2ABD\u2AC0\u2ABF\u2AC2\u2AC1\u2AC4\u2AC3\u2AC6\u2AC5\u2AC8\u2AC7\u2ACA\u2AC9\u2ACC\u2ACB\u2ACE\u2ACD\u2AD0\u2ACF\u2AD2\u2AD1\u2AD4\u2AD3\u2AD6\u2AD5\u22A6\u22A9\u22A8\u22AB\u2AED\u2AEC\u2224\u2AF8\u2AF7\u2AFA\u2AF9\u221F\u2E03\u2E02\u2E05\u2E04\u2E0A\u2E09\u2E0D\u2E0C\u2E1D\u2E1C\u2E21\u2E20\u2E23\u2E22\u2E25\u2E24\u2E27\u2E26\u2E29\u2E28\u2E56\u2E55\u2E58\u2E57\u2E5A\u2E59\u2E5C\u2E5B\uFE5A\uFE59\uFE5C\uFE5B\uFE5E\uFE5D\uFE65\uFE64\uFF1E\uFF1C";
        private static int MirIndex377(char c)
        {
            if (c < (char)0x0F3A || (c > (char)0x2E5C && c < (char)0xFE59) || c > (char)0xFF1E) return -1;
            int lo = 0, hi = MirFrom377.Length - 1;
            while (lo <= hi) { int mid = (lo + hi) >> 1; char m = MirFrom377[mid]; if (m == c) return mid; if (m < c) lo = mid + 1; else hi = mid - 1; }
            return -1;
        }
        public static char MirrorGlyph377(char c)
        {
            char m = MirrorBracketChar(c); if (m != c) return m;
            if (!UiMirrorFullOn) return c;
            int k = MirIndex377(c); return k >= 0 ? MirTo377[k] : c;
        }
        private static bool IsLtrStrong377(char c) { return char.IsLetter(c) || char.IsDigit(c) || IsLtrSymbol377(c); }
        public static bool UiLtrSymbolsOn = true;
        private const string LtrSym377 = "\u0482\u0482\u055A\u055F\u0589\u0589\u0964\u0965\u0970\u0970\u09F4\u09FA\u09FD\u09FD\u0A76\u0A76\u0AF0\u0AF0\u0B70\u0B70\u0B72\u0B77\u0BF0\u0BF2\u0C77\u0C77\u0C7F\u0C7F\u0C84\u0C84\u0D4F\u0D4F\u0D58\u0D5E\u0D70\u0D79\u0DF4\u0DF4\u0E4F\u0E4F\u0E5A\u0E5B\u0F01\u0F17\u0F1A\u0F1F\u0F2A\u0F34\u0F36\u0F36\u0F38\u0F38\u0F85\u0F85\u0FBE\u0FC5\u0FC7\u0FCC\u0FCE\u0FDA\u104A\u104F\u109E\u109F\u10FB\u10FB\u1360\u137C\u166D\u166E\u16EB\u16F0\u1735\u1736\u17D4\u17D6\u17D8\u17DA\u19DA\u19DA\u1A1E\u1A1F\u1AA0\u1AA6\u1AA8\u1AAD\u1B5A\u1B6A\u1B74\u1B7E\u1BFC\u1BFF\u1C3B\u1C3F\u1C7E\u1C7F\u1CC0\u1CC7\u1CD3\u1CD3\u200E\u200E\u214F\u214F\u2160\u2182\u2185\u2188\u2336\u237A\u2395\u2395\u249C\u24E9\u26AC\u26AC\u2800\u28FF\u2D70\u2D70\u3007\u3007\u3021\u3029\u3038\u303A\u3190\u319F\u3200\u321C\u3220\u324F\u3260\u327B\u327F\u32B0\u32C0\u32CB\u32D0\u3376\u337B\u33DD\u33E0\u33FE\uA4FE\uA4FF\uA6E6\uA6EF\uA6F2\uA6F7\uA789\uA78A\uA830\uA837\uA8CE\uA8CF\uA8F8\uA8FA\uA8FC\uA8FC\uA92E\uA92F\uA95F\uA95F\uA9C1\uA9CD\uA9DE\uA9DF\uAA5C\uAA5F\uAA77\uAA79\uAADE\uAADF\uAAF0\uAAF1\uAB5B\uAB5B\uABEB\uABEB";
        private static bool IsLtrSymbol377(char c)
        {
            if (c < (char)0x0482 || c > (char)0xABEB) return false;
            int lo = 0, hi = (LtrSym377.Length >> 1) - 1;
            while (lo <= hi) { int mid = (lo + hi) >> 1; if (c < LtrSym377[2 * mid]) hi = mid - 1; else if (c > LtrSym377[2 * mid + 1]) lo = mid + 1; else return true; }
            return false;
        }
        public static char MirrorBracketChar(char c)
        {
            if (c == '(') return ')'; if (c == ')') return '(';
            if (c == '[') return ']'; if (c == ']') return '[';
            if (c == '{') return '}'; if (c == '}') return '{';
            if (c == '<') return '>'; if (c == '>') return '<';
            if (c == '«') return '»'; if (c == '»') return '«';
            if (c == '『') return '』'; if (c == '』') return '『';
            if (c == '「') return '」'; if (c == '」') return '「';
            if (c == '【') return '】'; if (c == '】') return '【';
            if (c == '《') return '》'; if (c == '》') return '《';
            if (c == '〈') return '〉'; if (c == '〉') return '〈';
            if (c >= (char)0x3014 && c <= (char)0x301B) return (char)(c ^ 1);
            if (c == (char)0xFF08) return (char)0xFF09; if (c == (char)0xFF09) return (char)0xFF08;
            if (c == (char)0xFF3B) return (char)0xFF3D; if (c == (char)0xFF3D) return (char)0xFF3B;
            if (c == (char)0xFF5B) return (char)0xFF5D; if (c == (char)0xFF5D) return (char)0xFF5B;
            if (c == (char)0xFF5F) return (char)0xFF60; if (c == (char)0xFF60) return (char)0xFF5F;
            if (c == (char)0xFF62) return (char)0xFF63; if (c == (char)0xFF63) return (char)0xFF62;
            if (c >= (char)0x27E6 && c <= (char)0x27EF) return (char)(c ^ 1);
            if (c == (char)0x2329) return (char)0x232A; if (c == (char)0x232A) return (char)0x2329;
            return c;
        }
        private static byte UClass(char c)
        {
            if (c >= 'a' && c <= 'z') return U_L;
            if (c >= 'A' && c <= 'Z') return U_L;
            if (c >= '0' && c <= '9') return U_EN;
            if (c == ' ') return U_WS;
            if (c == (char)0x066B || c == (char)0x066C) return U_AN;
            if (UiArabPunct393On && c == (char)0x060C) return U_CS;
            if (UiArabPunct393On && c == (char)0x066A) return U_ET;
            if (c == (char)0x06DE || c == (char)0x06E9 || (c >= (char)0x0606 && c <= (char)0x0608) || c == (char)0x060E || c == (char)0x060F) return U_ON;
            if (c == (char)0x0609 || c == (char)0x060A) return U_ET;
            if ((c >= (char)0x0600 && c <= (char)0x0605) || c == (char)0x06DD) return U_AN;
            if (IsArabicMark(c)) return U_NSM;
            if (IsArabicLetter(c)) return U_AL;
            if (c >= '٠' && c <= '٩') return U_AN;
            if (c >= '۰' && c <= '۹') return U_EN;
            if (c == '+' || c == '-' || c == (char)0x2011) return U_ES;
            if (c == '%' || c == '#' || c == '$' || c == '°' || c == '٪'
                || c == '€' || c == '£' || (c >= (char)0x00A2 && c <= (char)0x00A5)) return U_ET;
            if (c == ',' || c == '.' || c == '/' || c == ':' || c == '،' || c == (char)160) return U_CS;
            if (c == (char)0x200A || c == (char)0x200B || c == (char)0x200C || c == (char)0x200D) return U_BN;
            if (c == (char)0x200E) return U_L;
            if (c == (char)0x200F) return U_R;
            if (c == (char)0x061C) return U_AL;
            if (IsHiddenFormat(c)) return U_BN;
            if (char.IsWhiteSpace(c)) return U_WS;
            if (c >= (char)0x0590 && c <= (char)0x05FF) return U_R;
            if (c >= (char)0x1D00 && c <= (char)0x1DBF) return U_L;
            if (c >= (char)0xA980 && c <= (char)0xA9DF) return U_L;
            if (c == '(' || c == ')' || c == '[' || c == ']' || c == '{' || c == '}'
                || c == '<' || c == '>' || c == '«' || c == '»'
                || c == '"' || c == '\'' || IsAsianBracket(c)) return U_ON;
            if (c == '=' || c == (char)0x00D7 || c == (char)0x00F7
                || c == (char)0x2264 || c == (char)0x2265 || c == (char)0x2260 || c == (char)0x2248) return U_ON;
            if (c == '!' || c == '?' || c == ';' || c == '@' || c == '&' || c == '*' || c == '\\' || c == '|' || c == '~'
                || c == '^' || c == '_' || c == '`' || c == (char)0x00A1 || c == (char)0x00BF || c == (char)0x00A7 || c == (char)0x00B6
                || c == (char)0x2022 || c == (char)0x2026) return U_ON;
            if (c >= (char)0x2000 && c <= (char)0x206F) return U_ON;
            if (c == (char)0xFE0F) return U_BN;
            if (c >= (char)0xF100 && c <= (char)0xF10A) return U_EN;
            if (IsLetterSprite(c)) return U_L;
            if ((c >= (char)0x0600 && c <= (char)0x06FF) || (c >= (char)0x0750 && c <= (char)0x077F)
                || (c >= (char)0x08A0 && c <= (char)0x08FF) || (c >= (char)0xFB50 && c <= (char)0xFDFF)
                || (c >= (char)0xFE70 && c <= (char)0xFEFF)) return U_R;
            if (c >= (char)0x0700 && c <= (char)0x07FF) return U_R;
            if (c >= (char)0x249C && c <= (char)0x24E9) return U_L;
            if (c >= (char)0x2488 && c <= (char)0x249B) return U_EN;
            System.Globalization.UnicodeCategory uc = char.GetUnicodeCategory(c);
            if (uc == System.Globalization.UnicodeCategory.NonSpacingMark || uc == System.Globalization.UnicodeCategory.EnclosingMark) return U_NSM;
            if (uc == System.Globalization.UnicodeCategory.SpacingCombiningMark) return U_L;
            if (UiLtrSymbolsOn && IsLtrSymbol377(c)) return U_L;
            if (char.IsLetter(c)) return U_L;
            if (char.IsDigit(c)) return IsEuroDigit(c) ? U_EN : U_L;
            return U_ON;
        }
        private static byte ClassNonBmp(int cp)
        {
            if (cp >= 0x1F100 && cp <= 0x1F10A) return U_EN;
            if (cp >= 0x1F110 && cp <= 0x1F189) return U_L;
            if (cp >= 0x1F1E6 && cp <= 0x1F1FF) return U_L;
            if (cp >= 0x1F200 && cp <= 0x1F2FF) return U_L;
            if (cp >= 0x1D400 && cp <= 0x1D7CD) return U_L;
            if (cp >= 0x1D7CE && cp <= 0x1D7FF) return U_EN;
            if (cp >= 0x10800 && cp <= 0x10FFF) return U_R;
            if (cp >= 0x1E800 && cp <= 0x1EFFF) return U_R;
            if (cp >= 0x1F000 && cp <= 0x1F0FF) return U_ON;
            if (cp >= 0x1F300 && cp <= 0x1FAFF) return U_ON;
            if (cp >= 0x10000 && cp <= 0x1D3FF) return U_L;
            if (cp >= 0x1D800 && cp <= 0x1E7FF) return U_L;
            if (cp >= 0x20000) return U_L;
            return U_ON;
        }
        private static void UbaCompute(string s, bool[] tag, bool paraLtr, byte[] cls, byte[] lvl, byte[] cls0)
        {
            int n = s.Length;
            for (int i = 0; i < n; i++)
            {
                byte c;
                if (tag != null && tag[i]) c = U_BN;
                else if (char.IsHighSurrogate(s[i]) && i + 1 < n && char.IsLowSurrogate(s[i + 1]) && !(tag != null && tag[i + 1]))
                {
                    c = ClassNonBmp(char.ConvertToUtf32(s[i], s[i + 1]));
                    cls[i] = c; cls0[i] = c; i++;
                }
                else c = UClass(s[i]);
                cls[i] = c; cls0[i] = c;
            }
            byte sos = paraLtr ? U_L : U_R;
            byte pv1 = sos;
            for (int i = 0; i < n; i++) { if (s[i] == '\n') { pv1 = sos; continue; } byte c = cls[i]; if (c == U_BN) continue; if (c == U_NSM) cls[i] = pv1; else pv1 = cls[i]; }
            byte st2 = sos;
            for (int i = 0; i < n; i++) { if (s[i] == '\n') { st2 = sos; continue; } byte c = cls[i]; if (c == U_L || c == U_R || c == U_AL) st2 = c; else if (c == U_EN && st2 == U_AL) cls[i] = U_AN; }
            for (int i = 0; i < n; i++) if (cls[i] == U_AL) cls[i] = U_R;
            for (int i = 1; i + 1 < n; i++)
            {
                byte c = cls[i];
                if (c != U_ES && c != U_CS) continue;
                int pi = i - 1; while (pi >= 0 && cls[pi] == U_BN) pi--;
                int qi = i + 1; while (qi < n && cls[qi] == U_BN) qi++;
                if (pi < 0 || qi >= n) continue;
                byte p = cls[pi], q = cls[qi];
                if (c == U_ES && p == U_EN && q == U_EN) cls[i] = U_EN;
                else if (c == U_CS && p == U_EN && q == U_EN) cls[i] = U_EN;
                else if (c == U_CS && p == U_AN && q == U_AN) cls[i] = U_AN;
            }
            for (int i = 0; i < n; i++)
            {
                if (cls[i] != U_ET) continue;
                int a = i; while (a + 1 < n && (cls[a + 1] == U_ET || cls[a + 1] == U_BN)) a++;
                while (a > i && cls[a] == U_BN) a--;
                int pi = i - 1; while (pi >= 0 && cls[pi] == U_BN) pi--;
                int qi = a + 1; while (qi < n && cls[qi] == U_BN) qi++;
                bool en = (pi >= 0 && cls[pi] == U_EN) || (qi < n && cls[qi] == U_EN);
                if (en) for (int t = i; t <= a; t++) if (cls[t] == U_ET) cls[t] = U_EN;
                i = a;
            }
            for (int i = 0; i < n; i++) { byte c = cls[i]; if (c == U_ES || c == U_ET || c == U_CS) cls[i] = U_ON; }
            byte st7 = sos;
            for (int i = 0; i < n; i++) { if (s[i] == '\n') { st7 = sos; continue; } byte c = cls[i]; if (c == U_L || c == U_R) st7 = c; else if (c == U_EN && st7 == U_L) cls[i] = U_L; }
            {
                byte pvB = 0; bool hasB = false;
                for (int i = 0; i < n; i++) { if (s[i] == '\n') { hasB = false; continue; } byte c = cls[i]; if (c == U_BN) { if (hasB) cls[i] = pvB; } else { pvB = c; hasB = true; } }
                byte nxB = 0; bool hasN = false;
                for (int i = n - 1; i >= 0; i--) { if (s[i] == '\n') { hasN = false; continue; } byte c = cls[i]; if (c == U_BN) { if (hasN) cls[i] = nxB; } else { nxB = c; hasN = true; } }
            }
            int[] stk = new int[64]; int d0 = 0;
            int[] pOp = new int[n + 1]; int[] pCl = new int[n + 1]; int np = 0;
            for (int i = 0; i < n; i++)
            {
                char ch = s[i];
                if (ch == '\n') { d0 = 0; continue; }
                char mate = MirrorBracketChar(ch);
                bool isBr = (IsBidiBracket(ch) || IsAsianBracket(ch)) && mate != ch && cls[i] == U_ON;
                if (!isBr) continue;
                if (d0 > 0 && MirrorBracketChar(s[stk[d0 - 1]]) == ch)
                {
                    int op = stk[--d0];
                    pOp[np] = op; pCl[np] = i; np++;
                }
                else if (d0 < 64) stk[d0++] = i;
            }
            for (int a = 1; a < np; a++)
            {
                int ko = pOp[a], kc = pCl[a]; int b = a - 1;
                while (b >= 0 && pOp[b] > ko) { pOp[b + 1] = pOp[b]; pCl[b + 1] = pCl[b]; b--; }
                pOp[b + 1] = ko; pCl[b + 1] = kc;
            }
            for (int a = 0; a < np; a++)
            {
                int op = pOp[a], cl = pCl[a];
                if (cl == op + 1) continue;
                byte emb = paraLtr ? U_L : U_R;
                byte inside = 0; bool any = false;
                for (int t = op + 1; t < cl; t++)
                {
                    byte tc = cls[t];
                    byte sT = (tc == U_R || tc == U_AN || tc == U_EN) ? U_R : (tc == U_L ? U_L : (byte)255);
                    if (sT == 255) continue;
                    any = true;
                    if (sT == emb) { inside = emb; break; }
                    inside = sT;
                }
                if (!any) continue;
                byte res = emb;
                if (inside != emb)
                {
                    byte ctx = sos;
                    for (int t = op - 1; t >= 0; t--)
                    {
                        if (s[t] == '\n') break;
                        byte b = cls[t];
                        if (b == U_L || b == U_R) { ctx = b; break; }
                        if (b == U_EN || b == U_AN) { ctx = U_R; break; }
                    }
                    res = (ctx == inside) ? inside : emb;
                }
                cls[op] = res; cls[cl] = res;
            }
            int iN = 0;
            while (iN < n)
            {
                if (s[iN] == '\n') { iN++; continue; }
                byte c = cls[iN];
                if (c != U_ON && c != U_WS && c != U_BN) { iN++; continue; }
                int j = iN; while (j + 1 < n && (cls[j + 1] == U_ON || cls[j + 1] == U_WS || cls[j + 1] == U_BN) && s[j + 1] != '\n') j++;
                byte before = sos; for (int t = iN - 1; t >= 0; t--) { if (s[t] == '\n') break; byte b = cls[t]; if (b != U_ON && b != U_WS && b != U_BN) { before = b; break; } }
                byte after = sos; for (int t = j + 1; t < n; t++) { if (s[t] == '\n') break; byte b = cls[t]; if (b != U_ON && b != U_WS && b != U_BN) { after = b; break; } }
                byte bd = (before == U_EN || before == U_AN) ? U_R : before;
                byte ad = (after == U_EN || after == U_AN) ? U_R : after;
                byte fill = (bd == ad) ? bd : (paraLtr ? U_L : U_R);
                for (int t = iN; t <= j; t++) cls[t] = fill;
                iN = j + 1;
            }
            byte paraLv = paraLtr ? (byte)0 : (byte)1;
            for (int i = 0; i < n; i++) lvl[i] = (s[i] == '\n' || s[i] == '\r') ? paraLv : (paraLtr ? (byte)(cls[i] == U_R ? 1 : (cls[i] == U_L ? 0 : 2)) : (byte)(cls[i] == U_R ? 1 : 2));
        }
        private static byte LineLevels(byte[] lvl, byte[] cls0, string s, int a, int b, bool paraLtr, byte[] lv)
        {
            byte para = paraLtr ? (byte)0 : (byte)1; byte maxL = 0;
            for (int i = a; i < b; i++) { byte v = lvl[i]; lv[i - a] = v; }
            for (int i = b - 1; i >= a; i--)
            {
                byte c = cls0[i];
                if (c == U_WS || c == U_BN || s[i] == '\n' || s[i] == '\r') lv[i - a] = para; else break;
            }
            for (int i = 0; i < b - a; i++) if (lv[i] > maxL) maxL = lv[i];
            return maxL;
        }
        private static void ReorderIndices(byte[] lv, int m, int[] idx)
        {
            byte maxL = 0; for (int i = 0; i < m; i++) { idx[i] = i; if (lv[i] > maxL) maxL = lv[i]; }
            for (byte L = maxL; L >= 1; L--)
            {
                int i2 = 0;
                while (i2 < m)
                {
                    if (lv[idx[i2]] < L) { i2++; continue; }
                    int j2 = i2;
                    while (j2 + 1 < m && lv[idx[j2 + 1]] >= L) j2++;
                    for (int x = i2, y = j2; x < y; x++, y--) { int tmp = idx[x]; idx[x] = idx[y]; idx[y] = tmp; }
                    i2 = j2 + 1;
                }
            }
        }
        private static string ApplyL4(string s, byte[] lvl, bool[] tag)
        {
            char[] a = null;
            for (int i = 0; i < s.Length; i++)
            {
                if ((lvl[i] & 1) == 0) continue;
                if (tag != null && tag[i]) continue;
                char m = MirrorBracketChar(s[i]);
                if (m == s[i]) continue;
                if (a == null) a = s.ToCharArray();
                a[i] = m;
            }
            return a == null ? s : new string(a);
        }

        // ---- Text box geometry: caret, hit testing, movement, selection runs, undo history, words ----
        private static byte[] _clsBuf = new byte[512], _lvBuf = new byte[512];
        private static float[] _penBuf = new float[512], _widBuf = new float[512], _dltBuf = new float[512];
        private static int[] _idxBuf = new int[512];
        private static void EnsureBufs(int n)
        {
            if (_clsBuf.Length < n) { _clsBuf = new byte[n + 256]; }
            if (_lvBuf.Length < n) { _lvBuf = new byte[n + 256]; _penBuf = new float[n + 256]; _widBuf = new float[n + 256]; _dltBuf = new float[n + 256]; _idxBuf = new int[n + 256]; }
        }
        private static string LevelString(byte[] lvl, int n)
        {
            StringBuilder sb = new StringBuilder(n < 80 ? n : 80);
            for (int i = 0; i < n && i < 80; i++) sb.Append((char)('0' + (lvl[i] % 10)));
            if (n > 80) sb.Append('…');
            return sb.ToString();
        }
        private static string VisualString(string disp, byte[] lvl, byte[] cls0, bool paraLtr) { return VisualString(disp, lvl, cls0, paraLtr, null); }
        private static string VisualString(string disp, byte[] lvl, byte[] cls0, bool paraLtr, bool[] tag)
        {
            int n = disp.Length; StringBuilder sb = new StringBuilder(n);
            byte[] lv = new byte[n]; int[] idx = new int[n];
            int a = 0;
            while (a < n)
            {
                int b = a; while (b < n && disp[b] != '\n') b++;
                if (b < n) b++;
                int m = b - a;
                LineLevels(lvl, cls0, disp, a, b, paraLtr, lv);
                ReorderIndices(lv, m, idx);
                for (int k = 0; k + 1 < m; k++) { char c1 = disp[a + idx[k]], c2 = disp[a + idx[k + 1]]; if (char.IsLowSurrogate(c1) && char.IsHighSurrogate(c2) && idx[k] == idx[k + 1] + 1) { int tmp = idx[k]; idx[k] = idx[k + 1]; idx[k + 1] = tmp; k++; } }
                for (int k = 0; k < m; k++) { int q = a + idx[k]; if (tag != null && tag[q]) continue; sb.Append(disp[q]); }
                a = b;
            }
            return sb.ToString();
        }
        private static string Excerpt(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\r", " ").Replace("\n", "¶");
            return s.Length > 70 ? s.Substring(0, 70) + "…" : s;
        }
        public const char InputPlaceholder361 = '\u200B';
        public static string ShapeOneToOne(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            int N = text.Length;
            char[] a = new char[N];
            int i = 0;
            while (i < N)
            {
                int alefIdx;
                char lig = LamAlefLigatureExt(text, i, out alefIdx);
                if (lig != '\0')
                {
                    a[i] = lig;
                    for (int m = i + 1; m < alefIdx; m++) a[m] = text[m];
                    a[alefIdx] = InputPlaceholder361;
                    i = alefIdx + 1; continue;
                }
                char c = text[i];
                if (brackets.IndexOf(c) >= 0) a[i] = c; else { string extra; a[i] = ShapeSingleEx(text, i, 1, out extra); }
                i++;
            }
            return new string(a);
        }
        private static bool IsSpaceChar369(char c) { return c == ' ' || c == '\u00A0' || c == '\t' || c == '\u3000'; }
        public static int WrapSpacesCore(string disp, int a, int m, float[] pen, float[] wid, out int zeroWidth)
        {
            zeroWidth = 0;
            int e = m - 1; if (e < 0) return 0;
            if (disp[a + e] == '\n' || disp[a + e] == '\r') return 0;
            int k = e, firstSp = -1;
            while (k >= 0)
            {
                char c = disp[a + k];
                if (IsSpaceChar369(c)) firstSp = k;
                else if (!(UiWrapZeroWidthOn && wid[k] <= 0f && c != '\n' && c != '\r')) break;
                k--;
            }
            if (firstSp <= 0) return 0;
            float edge = pen[firstSp];
            int n = 0;
            for (int q = firstSp; q <= e; q++) { if (!IsSpaceChar369(disp[a + q])) zeroWidth++; wid[q] = 0f; pen[q] = edge; n++; }
            return n;
        }
        public static float CompactMarksCore(string disp, int a, int m, float[] pen, float[] wid, out int marks)
        {
            marks = 0; float removed = 0f;
            for (int k = 0; k < m; k++)
            {
                pen[k] -= removed;
                if (IsArabicMark(disp[a + k])) { marks++; if (wid[k] > 0f) { removed += wid[k]; wid[k] = 0f; } }
            }
            return removed;
        }
        public static int LineEdgeEntryCore(float[] px, float[] pw, byte[] lv, int a2, int b2, int lineEnd2, bool rightEdge, out int nb)
        {
            nb = -1;
            int m = b2 - a2; if (m <= 0) return -1;
            VisualOrder361(lv, a2, m);
            if (rightEdge)
            {
                for (int q = m - 1; q >= 0; q--) { int k = a2 + _idxBuf[q]; if (pw[k] <= 0f) continue; int np = ((lv[k] & 1) == 1) ? k : k + 1; if (np > lineEnd2) np = lineEnd2; if (np < a2) np = a2; nb = q + 1; return np; }
            }
            else
            {
                for (int q = 0; q < m; q++) { int k = a2 + _idxBuf[q]; if (pw[k] <= 0f) continue; int np = ((lv[k] & 1) == 1) ? k + 1 : k; if (np > lineEnd2) np = lineEnd2; if (np < a2) np = a2; nb = q; return np; }
            }
            return a2;
        }
        public static int BackspaceTargetCore(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, int nb)
        {
            int m = b - a; if (m <= 0 || nb < 0 || nb > m) return p;
            VisualOrder361(lv, a, m);
            int pl = -1, pr = -1;
            if (nb > 0) { int kl = a + _idxBuf[nb - 1]; if (pw[kl] > 0f) pl = ((lv[kl] & 1) == 1) ? kl : kl + 1; }
            if (nb < m) { int kr = a + _idxBuf[nb]; if (pw[kr] > 0f) pr = ((lv[kr] & 1) == 1) ? kr + 1 : kr; }
            if (pl < 0 || pr < 0 || pl == pr) return p;
            int best = pl > pr ? pl : pr;
            if (best > lineEnd) best = lineEnd; if (best < a) best = a;
            return best > p ? best : p;
        }
        private static void ReflectLine361(float[] pen, float[] wid, byte[] lv, int m, byte maxL)
        {
            for (byte lev = maxL; lev >= 1; lev--)
            {
                int i = 0;
                while (i < m)
                {
                    if (lv[i] < lev) { i++; continue; }
                    int j = i; while (j + 1 < m && lv[j + 1] >= lev) j++;
                    float left = float.MaxValue, right = float.MinValue;
                    for (int k = i; k <= j; k++) { float pk = pen[k]; if (pk < left) left = pk; float rk = pk + wid[k]; if (rk > right) right = rk; }
                    for (int k = i; k <= j; k++) pen[k] = left + right - (pen[k] + wid[k]);
                    i = j + 1;
                }
            }
        }
        private static void SplitLigatures362(string disp, float[] px, float[] pw, int n)
        {
            for (int k = 1; k < n; k++)
            {
                if (disp[k] != InputPlaceholder361 || pw[k] != 0f) continue;
                int j = k - 1; while (j >= 0 && pw[j] == 0f) j--;
                if (j < 0 || lamAlefLigs.IndexOf(disp[j]) < 0) continue;
                float half = pw[j] * 0.5f;
                float x0 = px[j];
                px[j] = x0 + half; pw[j] = half;
                px[k] = x0; pw[k] = half;
            }
        }
        public static bool CaretXCore(float[] px, float[] pw, byte[] lv, int a, int b, int p, out float x)
        {
            x = 0f;
            if (b <= a || p < a || p > b) return false;
            int j = p - 1;
            while (j >= a && pw[j] == 0f) j--;
            if (j >= a)
            {
                bool rj = (lv[j] & 1) == 1;
                x = rj ? px[j] : px[j] + pw[j];
                return true;
            }
            int k = p; while (k < b && pw[k] == 0f) k++;
            if (k >= b) return false;
            bool rk = (lv[k] & 1) == 1;
            x = rk ? px[k] + pw[k] : px[k];
            return true;
        }
        private static void VisualOrder361(byte[] lv, int a, int m)
        {
            EnsureBufs(m);
            for (int k = 0; k < m; k++) _lvBuf[k] = lv[a + k];
            ReorderIndices(_lvBuf, m, _idxBuf);
        }
        private static int VisPos361(int m, int local) { for (int j = 0; j < m; j++) if (_idxBuf[j] == local) return j; return -1; }
        public static bool BoundaryXCore(float[] px, float[] pw, byte[] lv, int a, int b, int nb, out float x)
        {
            x = 0f;
            int m = b - a; if (m <= 0 || nb < 0 || nb > m) return false;
            VisualOrder361(lv, a, m);
            for (int q = nb; q < m; q++) { int k = a + _idxBuf[q]; if (pw[k] > 0f) { x = px[k]; return true; } }
            for (int q = nb - 1; q >= 0; q--) { int k = a + _idxBuf[q]; if (pw[k] > 0f) { x = px[k] + pw[k]; return true; } }
            return false;
        }
        public static int DefaultBoundaryCore(float[] pw, byte[] lv, int a, int b, int p)
        {
            int m = b - a; if (m <= 0 || p < a || p > b) return -1;
            VisualOrder361(lv, a, m);
            int j = p - 1; while (j >= a && pw[j] == 0f) j--;
            if (j >= a) { int vj = VisPos361(m, j - a); if (vj < 0) return -1; return ((lv[j] & 1) == 1) ? vj : vj + 1; }
            int k = p; while (k < b && pw[k] == 0f) k++;
            if (k >= b) return -1;
            int vk = VisPos361(m, k - a); if (vk < 0) return -1;
            return ((lv[k] & 1) == 1) ? vk + 1 : vk;
        }
        public static int MoveStepCore(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, bool left, int cur, out int nbOut)
        {
            nbOut = -1;
            int m = b - a; if (m <= 0) return -1;
            if (cur < 0 || cur > m) cur = DefaultBoundaryCore(pw, lv, a, b, p);
            if (cur < 0) return -1;
            VisualOrder361(lv, a, m);
            int dir = left ? -1 : 1;
            int nb = cur;
            while (true)
            {
                nb += dir;
                if (nb < 0 || nb > m) return -1;
                int crossed = left ? _idxBuf[nb] : _idxBuf[nb - 1];
                int kc = a + crossed;
                if (pw[kc] == 0f) continue;
                bool r = (lv[kc] & 1) == 1;
                int np = left ? (r ? kc + 1 : kc) : (r ? kc : kc + 1);
                while (np > a && np < b && np < lineEnd && pw[np] == 0f) np++;
                if (np > lineEnd) np = lineEnd;
                if (np < a) np = a;
                nbOut = nb;
                return np;
            }
        }
        public static int MoveEdgeCore(bool paraRtl, bool left, int L, int lineCount, int a, int lineEnd)
        {
            bool toNext = paraRtl ? left : !left;
            if (toNext) return (L + 1 < lineCount) ? lineEnd + 1 : -1;
            return (L > 0) ? a - 1 : -1;
        }
        public static int MoveDecideCore(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, bool left, int cur, bool paraRtl, int L, int lineCount, out int np, out int nb)
        {
            np = MoveStepCore(px, pw, lv, a, b, lineEnd, p, left, cur, out nb);
            if (np >= 0) return 0;
            int edgeB = (cur >= 0) ? cur : DefaultBoundaryCore(pw, lv, a, b, p);
            int q = MoveEdgeCore(paraRtl, left, L, lineCount, a, lineEnd);
            if (q < 0) { np = p; nb = edgeB; return 1; }
            np = q; nb = -1; return 2;
        }
        public static int IndexFromXCore(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, float x)
        {
            int best = -1; float bestD = float.MaxValue;
            float minL = float.MaxValue, maxR = float.MinValue; int kMin = -1, kMax = -1;
            for (int k = a; k < b; k++)
            {
                float w = pw[k]; if (w <= 0f) continue;
                float lo = px[k], hi = lo + w;
                if (lo < minL) { minL = lo; kMin = k; }
                if (hi > maxR) { maxR = hi; kMax = k; }
                float d = x < lo ? lo - x : (x > hi ? x - hi : 0f);
                if (d < bestD) { bestD = d; best = k; }
            }
            if (best < 0) return a;
            int r;
            if (x < minL) r = ((lv[kMin] & 1) == 1) ? kMin + 1 : kMin;
            else if (x > maxR) r = ((lv[kMax] & 1) == 1) ? kMax : kMax + 1;
            else
            {
                float mid = px[best] + pw[best] * 0.5f;
                bool rtl = (lv[best] & 1) == 1;
                r = rtl ? (x < mid ? best + 1 : best) : (x < mid ? best : best + 1);
            }
            while (r > a && r < b && r < lineEnd && pw[r] == 0f) r++;
            if (r > lineEnd) r = lineEnd;
            if (r < a) r = a;
            return r;
        }
        public static int BoundaryForPosCore(float[] px, float[] pw, byte[] lv, int a, int b, int p, float x)
        {
            int m = b - a; if (m <= 0) return -1;
            int best = -1; float bestD = float.MaxValue;
            for (int nb = 0; nb <= m; nb++)
            {
                VisualOrder361(lv, a, m);
                bool match = false;
                if (nb > 0) { int kl = a + _idxBuf[nb - 1]; if (pw[kl] > 0f) { int pl = ((lv[kl] & 1) == 1) ? kl : kl + 1; if (pl == p) match = true; } }
                if (!match && nb < m) { int kr = a + _idxBuf[nb]; if (pw[kr] > 0f) { int pr = ((lv[kr] & 1) == 1) ? kr + 1 : kr; if (pr == p) match = true; } }
                if (!match) continue;
                float bx; if (!BoundaryXCore(px, pw, lv, a, b, nb, out bx)) continue;
                float d = bx > x ? bx - x : x - bx;
                if (d < bestD) { bestD = d; best = nb; }
            }
            return best;
        }
        public static int HighlightRunsCore(float[] px, float[] pw, int lo, int hi, float[] outLo, float[] outHi)
        {
            int cnt = 0;
            for (int k = lo; k < hi; k++)
            {
                float w = pw[k]; if (w <= 0f) continue;
                float l = px[k], r = l + w;
                int q = cnt - 1;
                while (q >= 0 && outLo[q] > l) { outLo[q + 1] = outLo[q]; outHi[q + 1] = outHi[q]; q--; }
                outLo[q + 1] = l; outHi[q + 1] = r; cnt++;
            }
            int merged = 0;
            for (int i = 0; i < cnt; i++)
            {
                if (merged > 0 && outLo[i] <= outHi[merged - 1] + 0.5f) { if (outHi[i] > outHi[merged - 1]) outHi[merged - 1] = outHi[i]; }
                else { outLo[merged] = outLo[i]; outHi[merged] = outHi[i]; merged++; }
            }
            return merged;
        }
        private class HistState362 { public string Text; public int A; public int F; public HistState362(string t, int a, int f) { Text = t; A = a; F = f; } }
        private class Hist362 { public List<HistState362> Undo = new List<HistState362>(); public List<HistState362> Redo = new List<HistState362>(); public string Last; public int LastA; public int LastF; public bool Applying; public bool Seeded; }
        private static void HistRecord362(Hist362 h, string text, int anchor, int focus)
        {
            if (text == null) text = "";
            if (!h.Seeded) { h.Seeded = true; h.Last = text; h.LastA = anchor; h.LastF = focus; return; }
            if (!string.Equals(h.Last, text))
            {
                if (!h.Applying)
                {
                    if (h.Undo.Count == 0 || !string.Equals(h.Undo[h.Undo.Count - 1].Text, h.Last)) { h.Undo.Add(new HistState362(h.Last, h.LastA, h.LastF)); if (h.Undo.Count > 100) h.Undo.RemoveAt(0); }
                    h.Redo.Clear();
                }
                h.Last = text;
            }
            h.LastA = anchor; h.LastF = focus;
        }
        private static HistState362 HistStep362(Hist362 h, bool undo, string curText, int curA, int curF)
        {
            List<HistState362> from = undo ? h.Undo : h.Redo;
            List<HistState362> to = undo ? h.Redo : h.Undo;
            if (from.Count == 0) return null;
            HistState362 s = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            to.Add(new HistState362(curText == null ? "" : curText, curA, curF));
            if (to.Count > 100) to.RemoveAt(0);
            return s;
        }
        private static void UiToggle393(bool[] odd, int a, int b) { if (odd == null) return; for (int t = a; t <= b && t < odd.Length; t++) if (t >= 0) odd[t] = !odd[t]; }
        public static void UiParagraphBounds393(string t, int p, out int s, out int e)
        {
            int len = t == null ? 0 : t.Length; s = 0; e = 0; if (len == 0) return;
            if (p < 0) p = 0; if (p > len) p = len;
            s = p; while (s > 0 && t[s - 1] != '\n') s--;
            e = p; while (e < len && t[e] != '\n') e++;
            if (e < len) e++;
        }
        public static bool WordBoundsCore(string text, int p, out int s, out int e)
        {
            s = 0; e = 0;
            if (string.IsNullOrEmpty(text)) return false;
            int len = text.Length;
            if (p >= len) p = len - 1;
            if (p < 0) p = 0;
            if (p > 0 && char.IsLowSurrogate(text[p]) && char.IsHighSurrogate(text[p - 1])) p--;
            char c = text[p];
            if (c == ' ') { s = p; while (s > 0 && text[s - 1] == ' ') s--; e = p + 1; while (e < len && text[e] == ' ') e++; return true; }
            if (IsWordBreak363(c)) { s = p; e = p + 1; return true; }
            s = p; while (s > 0 && !IsWordBreak363(text[s - 1])) s--;
            e = p + 1; while (e < len && !IsWordBreak363(text[e])) e++;
            return e > s;
        }
        private static bool IsWordBreak363(char c)
        {
            if (char.IsWhiteSpace(c)) return true;
            if (char.IsSurrogate(c) || IsArabicMark(c) || IsHiddenFormat(c)) return false;
            System.Globalization.UnicodeCategory uc = char.GetUnicodeCategory(c);
            return uc == System.Globalization.UnicodeCategory.OtherPunctuation || uc == System.Globalization.UnicodeCategory.OpenPunctuation || uc == System.Globalization.UnicodeCategory.ClosePunctuation
                || uc == System.Globalization.UnicodeCategory.InitialQuotePunctuation || uc == System.Globalization.UnicodeCategory.FinalQuotePunctuation || uc == System.Globalization.UnicodeCategory.DashPunctuation
                || uc == System.Globalization.UnicodeCategory.MathSymbol || uc == System.Globalization.UnicodeCategory.CurrencySymbol || uc == System.Globalization.UnicodeCategory.OtherSymbol;
        }
        public static int VerticalTargetCore(float[] px, float[] pw, byte[] lv, int a2, int b2, int le2, float x, out int nb)
        {
            nb = -1;
            if (b2 <= a2) return a2;
            int np = IndexFromXCore(px, pw, lv, a2, b2, le2, x);
            nb = BoundaryForPosCore(px, pw, lv, a2, b2, np, x);
            return np;
        }

        // ---- Checks on plain strings (used by the tests) ----
        public static string LabShape(string text, bool rich) { return ShapeTagAware(text, rich); }
        public static string LabDisplay(string text, bool rich, bool l4)
        {
            string shaped = ShapeTagAware(text, rich);
            bool[] tag = (rich && shaped.IndexOf('<') >= 0) ? MarkTags(shaped) : null;
            bool paraLtr = !FirstStrongIsArabic(text, rich);
            int n = shaped.Length;
            byte[] cls = new byte[n], lvl = new byte[n], cls0 = new byte[n];
            UbaCompute(shaped, tag, paraLtr, cls, lvl, cls0);
            return l4 ? ApplyL4(shaped, lvl, tag) : shaped;
        }
        public static string LabVisual(string text, bool rich, bool l4)
        {
            string shaped = ShapeTagAware(text, rich);
            bool[] tag = (rich && shaped.IndexOf('<') >= 0) ? MarkTags(shaped) : null;
            bool paraLtr = !FirstStrongIsArabic(text, rich);
            int n = shaped.Length;
            byte[] cls = new byte[n], lvl = new byte[n], cls0 = new byte[n];
            UbaCompute(shaped, tag, paraLtr, cls, lvl, cls0);
            string disp = l4 ? ApplyL4(shaped, lvl, tag) : shaped;
            return VisualString(disp, lvl, cls0, paraLtr);
        }
        public static string LabVisualStrip(string text, bool rich, bool l4)
        {
            string shaped = ShapeTagAware(text, rich);
            bool[] tag = (rich && shaped.IndexOf('<') >= 0) ? MarkTags(shaped) : null;
            bool paraLtr = !FirstStrongIsArabic(text, rich);
            int n = shaped.Length;
            byte[] cls = new byte[n], lvl = new byte[n], cls0 = new byte[n];
            UbaCompute(shaped, tag, paraLtr, cls, lvl, cls0);
            string disp = l4 ? ApplyL4(shaped, lvl, tag) : shaped;
            return VisualString(disp, lvl, cls0, paraLtr, tag);
        }
        public static string LabLevels(string text, bool rich)
        {
            string shaped = ShapeTagAware(text, rich);
            bool[] tag = (rich && shaped.IndexOf('<') >= 0) ? MarkTags(shaped) : null;
            bool paraLtr = !FirstStrongIsArabic(text, rich);
            int n = shaped.Length;
            byte[] cls = new byte[n], lvl = new byte[n], cls0 = new byte[n];
            UbaCompute(shaped, tag, paraLtr, cls, lvl, cls0);
            return LevelString(lvl, n);
        }
        public static bool LabParaRtl(string text, bool rich) { return FirstStrongIsArabic(text, rich); }

        // ---- Letters, user-perceived characters, words, delete units, Home/End on wrapped lines ----
        private const string ArabicLetter394 = "ؠؿفيٮٯٱۓەەۥۦۮۯۺۼۿۿݐݿࢠࣉﭐﮱﯓﴽﵐﶏﶒﷇﷰﷻﹰﹴﹶﻼ";
        public static bool IsArabicLetter394(char c)
        {
            if (!UiPuaLetter394On && c >= (char)0xE700 && c <= (char)0xE8FF) return false;
            int lo = 0, hi = ArabicLetter394.Length / 2 - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1; char a = ArabicLetter394[2 * mid], b = ArabicLetter394[2 * mid + 1];
                if (c < a) hi = mid - 1; else if (c > b) lo = mid + 1; else return true;
            }
            return false;
        }
        public static bool IsArabicBlockUi394(char c) { int u = (int)c; return (u >= 0x0600 && u <= 0x06FF) || (u >= 0x0750 && u <= 0x077F) || (u >= 0x08A0 && u <= 0x08FF) || (u >= 0xFB50 && u <= 0xFDFF) || (u >= 0xFE70 && u <= 0xFEFF) || (u >= 0xE700 && u <= 0xE8FF); }
        public static bool IsOtherLetterUi394(char c) { return char.IsLetter(c) && !(UiLetterOnlySide394On && IsArabicBlockUi394(c)); }
        public static int LabLetterRanges394() { return ArabicLetter394.Length / 2; }
        private static string _clText394 = null;
        private static bool[] _clStart394 = null;
        public static bool[] UiClusterStarts394(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            if (object.ReferenceEquals(s, _clText394) && _clStart394 != null && _clStart394.Length == s.Length + 1) return _clStart394;
            int n = s.Length; bool[] st = new bool[n + 1]; st[0] = true; st[n] = true;
            bool[] icu = null;
            if (UiArrowCluster394On && !_icuDead394)
            {
                StringBuilder sb = new StringBuilder(n); int[] off = new int[n + 1]; int m = 0;
                for (int i = 0; i < n; i++)
                {
                    off[i] = m; char c = s[i];
                    if (char.IsHighSurrogate(c) && i + 1 < n && char.IsLowSurrogate(s[i + 1])) { sb.Append((char)0xE000); off[i + 1] = -1; i++; m++; }
                    else { sb.Append(c); m++; }
                }
                off[n] = m;
                icu = IcuBreaksUi394(sb.ToString(), 0);
                if (icu != null) for (int i = 1; i < n; i++) st[i] = off[i] >= 0 && off[i] < icu.Length && icu[off[i]];
            }
            if (icu == null)
            {
                for (int i = 1; i < n; i++)
                {
                    char c = s[i];
                    if (char.IsLowSurrogate(c) && char.IsHighSurrogate(s[i - 1])) { st[i] = false; continue; }
                    System.Globalization.UnicodeCategory uc = char.GetUnicodeCategory(c);
                    bool tail = uc == System.Globalization.UnicodeCategory.NonSpacingMark || uc == System.Globalization.UnicodeCategory.SpacingCombiningMark || uc == System.Globalization.UnicodeCategory.EnclosingMark || c == (char)0x200C || c == (char)0x200D;
                    st[i] = !tail;
                }
            }
            for (int i = 1; i < n; i++)
            {
                char c = s[i];
                if (char.IsLowSurrogate(c) && char.IsHighSurrogate(s[i - 1])) { st[i] = false; continue; }
                if (char.IsHighSurrogate(c) && i + 1 < n && char.IsLowSurrogate(s[i + 1]))
                {
                    int cp = char.ConvertToUtf32(c, s[i + 1]);
                    if ((cp >= 0x1F000 && cp <= 0x1FAFF) || (cp >= 0xE0020 && cp <= 0xE007F)) st[i] = true;
                }
            }
            _clText394 = s; _clStart394 = st; return st;
        }
        public static int LabClusterCount394(string s) { bool[] st = UiClusterStarts394(s); if (st == null) return 0; int n = 0; for (int i = 0; i < s.Length; i++) if (st[i]) n++; return n; }
        public static bool IsDictScriptUi394(char c)
        {
            int u = (int)c;
            return (u >= 0x0E00 && u <= 0x0EFF) || (u >= 0x1000 && u <= 0x109F) || (u >= 0x1780 && u <= 0x17FF)
                || (u >= 0x2E80 && u <= 0x2FDF) || (u >= 0x3040 && u <= 0x30FF) || (u >= 0x31F0 && u <= 0x31FF) || (u >= 0x3400 && u <= 0x4DBF)
                || (u >= 0x4E00 && u <= 0x9FFF) || (u >= 0xF900 && u <= 0xFAFF) || (u >= 0xFF66 && u <= 0xFF9F) || (u >= 0xD840 && u <= 0xD87F);
        }
        private static string _wbText394 = null;
        private static bool[] _wbBounds394 = null;
        public static bool WordBounds394(string text, int p, out int s, out int e)
        {
            s = 0; e = 0;
            if (string.IsNullOrEmpty(text)) return false;
            int len = text.Length; if (p >= len) p = len - 1; if (p < 0) p = 0;
            if (UiWordChrome394On && !_icuDead394 && IsDictScriptUi394(text[p]))
            {
                bool[] b = null;
                if (object.ReferenceEquals(text, _wbText394) && _wbBounds394 != null && _wbBounds394.Length == len + 1) b = _wbBounds394;
                else { b = IcuBreaksUi394(text, 1); _wbText394 = text; _wbBounds394 = b; }
                if (b != null)
                {
                    int a = p; while (a > 0 && !b[a]) a--;
                    int z = p + 1; while (z < len && !b[z]) z++;
                    if (z > a) { s = a; e = z; return true; }
                }
            }
            return WordBoundsCore(text, p, out s, out e);
        }
        public static bool UiWordSpace395On = true;
        private static bool UiTrailWs395(char c)
        { int v = (int)c; return v == 0x20 || v == 0x09 || v == 0x0B || v == 0x0C || v == 0x0D || v == 0xA0 || v == 0x1680 || (v >= 0x2000 && v <= 0x200A) || v == 0x2028 || v == 0x205F || v == 0x3000; }
        private static bool WordSpace395(string text, int len, ref int s, ref int e)
        {
            if (UiWordSpace395On && e > s && s < len && !char.IsWhiteSpace(text[s])) while (e < len && UiTrailWs395(text[e])) e++;
            return true;
        }
        public static bool LabDblBounds395(string text, int p, out int s, out int e)
        {
            if (!WordBounds394(text, p, out s, out e)) return false;
            return WordSpace395(text, text.Length, ref s, ref e);
        }
        public static bool UiClickPastEnd396On = true;
        public static bool UiZwnjDelete396On = true;
        public static int IndexFromXCore396(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, float x, bool paraRtl)
        {
            if (!UiClickPastEnd396On) return IndexFromXCore(px, pw, lv, a, b, lineEnd, x);
            float minL = float.MaxValue, maxR = float.MinValue; bool any = false;
            for (int k = a; k < b; k++) { if (pw[k] <= 0f) continue; any = true; if (px[k] < minL) minL = px[k]; if (px[k] + pw[k] > maxR) maxR = px[k] + pw[k]; }
            if (!any) return a;
            int le = lineEnd; if (le > b) le = b; if (le < a) le = a;
            if (x > maxR) return paraRtl ? a : le;
            if (x < minL) return paraRtl ? le : a;
            return IndexFromXCore(px, pw, lv, a, b, lineEnd, x);
        }
        public static int LabIndexFromX396(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, float x, bool paraRtl) { return IndexFromXCore396(px, pw, lv, a, b, lineEnd, x, paraRtl); }
        public static bool UiJoinerUnitCore396(string tx, int sp, bool back, out int a, out int b)
        {
            a = sp; b = sp;
            if (tx == null) return false;
            int len = tx.Length;
            if (back)
            {
                if (sp <= 0 || sp > len) return false;
                a = sp - 1; b = sp;
                if (tx[a] == (char)0x200C || tx[a] == (char)0x200D) { if (a > 0 && UiJoinerPartner396(tx[a - 1])) a--; }
                else if (a > 0 && (tx[a - 1] == (char)0x200C || tx[a - 1] == (char)0x200D) && UiJoinerPartner396(tx[a])) a--;
            }
            else
            {
                if (sp < 0 || sp >= len) return false;
                a = sp; b = sp + 1;
                if (tx[sp] == (char)0x200C || tx[sp] == (char)0x200D) { if (b < len && UiJoinerPartner396(tx[b])) b++; }
                else if (b < len && (tx[b] == (char)0x200C || tx[b] == (char)0x200D) && UiJoinerPartner396(tx[sp])) b++;
            }
            return b - a == 2;
        }
        public static bool UiJoinerPartner396(char c) { return !char.IsSurrogate(c) && !char.IsWhiteSpace(c); }
        public static bool UiWordStart398(string raw, int i)
        {
            if (raw == null || i < 0 || i >= raw.Length) return false;
            char c = raw[i];
            if (c == '\n') return true;
            if (char.IsWhiteSpace(c)) return false;
            if (i == 0) return true;
            if (char.IsLowSurrogate(c) && char.IsHighSurrogate(raw[i - 1])) return false;
            int s, e; if (!WordBounds394(raw, i, out s, out e)) return false;
            return s == i;
        }
        public static int UiMoveWordLeft398(string raw, int p) { if (raw == null) return 0; if (p > raw.Length) p = raw.Length; for (int i = p - 1; i > 0; i--) if (UiWordStart398(raw, i)) return i; return 0; }
        public static int UiMoveWordRight398(string raw, int p) { if (raw == null) return 0; if (p < 0) p = 0; for (int i = p + 1; i < raw.Length; i++) if (UiWordStart398(raw, i)) return i; return raw.Length; }
        public static bool UiUnitDragRange398(string raw, int kind, int gs, int ge, int p, out int a, out int fo)
        {
            a = gs; fo = ge; if (raw == null) return false;
            int len = raw.Length; if (gs > ge) { int sw = gs; gs = ge; ge = sw; a = gs; fo = ge; }
            if (p < 0) p = 0; if (p > len) p = len;
            if (p < gs)
            {
                a = ge;
                if (kind >= 3) { int s3, e3; UiParagraphBounds393(raw, p, out s3, out e3); fo = s3; } else fo = UiMoveWordLeft398(raw, p);
            }
            else if (kind >= 3 ? (p >= ge) : (p > ge))
            {
                a = gs;
                if (kind >= 3) { int s3, e3; UiParagraphBounds393(raw, p, out s3, out e3); fo = e3; } else fo = UiMoveWordRight398(raw, p);
            }
            else { a = gs; fo = ge; }
            return true;
        }
        public static string LabUiUnitDrag398(string raw, int kind, int gs, int ge, int p) { int a, fo; UiUnitDragRange398(raw, kind, gs, ge, p, out a, out fo); return a + "|" + fo; }
        public static bool UiW3Gate398On = true;
        public static bool UiW3HomeOppWrap398On = true;
        private static bool UiRtlStrong398(char c) { int u = (int)c; return (u >= 0x0590 && u <= 0x08FF) || (u >= 0xFB1D && u <= 0xFDFF) || (u >= 0xFE70 && u <= 0xFEFC); }
        public static bool UiSpaceAtParaLevel398(string text, int si, bool paraRtl)
        {
            if (text == null || si < 0 || si >= text.Length) return true;
            int prev = -1, next = -1;
            for (int i = si - 1; i >= 0; i--) { char c = text[i]; if (c == '\n' || c == '\r') break; if (UiRtlStrong398(c)) { prev = 1; break; } if (char.IsLetter(c)) { prev = 0; break; } }
            if (prev < 0) prev = paraRtl ? 1 : 0;
            for (int i = si + 1; i < text.Length; i++) { char c = text[i]; if (c == '\n' || c == '\r') break; if (UiRtlStrong398(c)) { next = 1; break; } if (char.IsLetter(c)) { next = 0; break; } if (char.IsDigit(c)) { next = prev; break; } }
            if (next < 0) next = paraRtl ? 1 : 0;
            int res = prev == next ? prev : (paraRtl ? 1 : 0);
            return res == (paraRtl ? 1 : 0);
        }
        public static int[] UiLineVisual398(byte[] lv, int lf, int n)
        {
            int[] q = new int[n < 0 ? 0 : n]; if (lv == null || n <= 0) return q;
            int hi = 0, lowOdd = int.MaxValue;
            for (int i = 0; i < n; i++) { q[i] = lf + i; int v = lv[lf + i]; if (v > hi) hi = v; if ((v & 1) == 1 && v < lowOdd) lowOdd = v; }
            if (lowOdd == int.MaxValue) return q;
            for (int lev = hi; lev >= lowOdd; lev--)
            {
                int i = 0;
                while (i < n)
                {
                    if (lv[q[i]] < lev) { i++; continue; }
                    int j = i; while (j + 1 < n && lv[q[j + 1]] >= lev) j++;
                    for (int a = i, z = j; a < z; a++, z--) { int sw = q[a]; q[a] = q[z]; q[z] = sw; }
                    i = j + 1;
                }
            }
            return q;
        }
        public static int UiLineHomeCore398(byte[] lv, int lf, int ce, int hangLv, bool paraRtl)
        {
            if (lv == null || lf < 0 || ce < lf || ce >= lv.Length) return lf;
            int b = paraRtl ? 1 : 0, n = ce - lf + 1;
            int[] q = UiLineVisual398(lv, lf, n);
            int c0 = paraRtl ? q[n - 1] : q[0]; int lb = lv[c0];
            if ((lb & 1) == b) return c0;
            int cf = c0; bool all = true;
            for (int k = 1; k < n; k++) { int c = paraRtl ? q[n - 1 - k] : q[k]; if (lv[c] < lb) { all = false; break; } cf = c; }
            if (all && hangLv >= lb) return ce + 1;
            if ((lv[cf] & 1) != b) return cf;
            int s = cf; while (s > lf && lv[s - 1] == lv[cf]) s--;
            return s;
        }
        public static int UiW3Adjust398(int[] starts, int lc, int L, bool toStart, string text, int ds, bool paraRtl, int tgt, byte[] lv, int lvN)
        {
            if (starts == null || text == null || L < 0 || L >= lc || L >= starts.Length) return tgt;
            bool more = L + 1 < lc && L + 1 < starts.Length;
            int nb = more ? starts[L + 1] : -1; int si = more ? nb - 1 + ds : -1;
            bool inText = more && si >= 0 && si < text.Length;
            bool hang = inText && text[si] == ' ';
            int hs0 = nb - 1; if (hang) { int lf0 = starts[L]; while (hs0 - 1 > lf0 && hs0 - 1 + ds >= 0 && text[hs0 - 1 + ds] == ' ') hs0--; }
            if (toStart)
            {
                if (!UiW3HomeOppWrap398On || lv == null) return tgt;
                int lfD = starts[L];
                int endD = hang ? hs0 : (more ? ((inText && (text[si] == '\n' || text[si] == '\r')) ? nb - 1 : nb) : lvN);
                if (endD > lvN) endD = lvN; if (endD > lv.Length) endD = lv.Length;
                if (lfD < 0 || endD - 1 < lfD) return tgt;
                if (hang && (hs0 >= lvN || hs0 >= lv.Length)) return tgt;
                int h = UiLineHomeCore398(lv, lfD, endD - 1, hang ? (int)lv[hs0] : -1, paraRtl);
                return (h > lfD && h <= endD) ? h : tgt;
            }
            if (!hang) return tgt;
            int hsE = nb - 1; bool atPara;
            if (lv != null && hsE >= 0 && hsE < lvN && hsE < lv.Length) atPara = lv[hsE] == (paraRtl ? 1 : 0);
            else atPara = UiSpaceAtParaLevel398(text, si, paraRtl);
            if (atPara) return tgt;
            return UiW3Gate398On && tgt == nb ? hs0 : tgt;
        }
        public static int LabUiW3HomeLine398(string text, int wrap, int L, bool paraRtl)
        {
            string shaped = ShapeOneToOne(text); int n = shaped.Length; if (text == null || n != text.Length) return -99;
            byte[] cls = new byte[n], lvl = new byte[n], cls0 = new byte[n];
            UbaCompute(shaped, null, !paraRtl, cls, lvl, cls0);
            return UiW3Adjust398(new int[] { 0, wrap }, 2, L, true, text, 0, paraRtl, L <= 0 ? 0 : wrap, lvl, n);
        }
        public static int LabUiW3Home398(string text, int wrap, bool paraRtl) { return LabUiW3HomeLine398(text, wrap, 0, paraRtl); }
        public static int LabUiW3HomeVis398(string text, bool paraRtl, int visEnd)
        {
            string shaped = ShapeOneToOne(text); int n = shaped.Length; if (text == null || n != text.Length) return -99;
            byte[] cls = new byte[n], lvl = new byte[n], cls0 = new byte[n];
            UbaCompute(shaped, null, !paraRtl, cls, lvl, cls0);
            return UiW3Adjust398(new int[] { 0 }, 1, 0, true, text, 0, paraRtl, 0, lvl, visEnd < n ? visEnd : n);
        }
        public static int LabUiW3End398(string text, int wrap, bool paraRtl)
        {
            string shaped = ShapeOneToOne(text); int n = shaped.Length; if (text == null || n != text.Length) return -99;
            byte[] cls = new byte[n], lvl = new byte[n], cls0 = new byte[n];
            UbaCompute(shaped, null, !paraRtl, cls, lvl, cls0);
            return UiW3Adjust398(new int[] { 0, wrap }, 2, 0, false, text, 0, paraRtl, wrap, lvl, n);
        }
        public static bool UiDelCluster401On = true;
        public static bool UiDelBreak401(char c)
        {
            if (c == '\n' || c == '\r' || char.IsControl(c)) return true;
            int u = (int)c;
            return u == 0x200B || u == 0x200E || u == 0x200F || u == 0x061C || u == 0x180E || u == 0xFEFF || u == 0x00AD || u == 0x2028 || u == 0x2029
                || (u >= 0x202A && u <= 0x202E) || (u >= 0x2060 && u <= 0x206F) || (u >= 0xFFF0 && u <= 0xFFFB);
        }
        private static bool UiIsJoiner401(char c) { return c == (char)0x200C || c == (char)0x200D; }
        public static bool UiDelPrepend401(char c) { int u = (int)c; return (u >= 0x0600 && u <= 0x0605) || u == 0x06DD || u == 0x070F || u == 0x0890 || u == 0x0891 || u == 0x08E2; }
        public static bool UiDelMark401(string tx, int i)
        {
            if (tx == null || i <= 0 || i >= tx.Length) return false;
            char c = tx[i];
            if (IsArabicMark(c) || (c >= (char)0x0897 && c <= (char)0x089F) || (c >= (char)0x08CA && c <= (char)0x08D2)) return true;
            if (c < (char)0x0300) return false;
            if (UiIsJoiner401(c) || char.IsSurrogate(c) || (c >= (char)0xFE00 && c <= (char)0xFE0F) || c == (char)0x20E3) return false;
            if (UiDelBreak401(c) || IsHiddenFormat(c) || IsArabicLetter(c)) return false;
            if (UiDelPrepend401(tx[i - 1])) return false;
            bool[] st = UiClusterStarts394(tx);
            return st != null && i < st.Length && !st[i];
        }
        public static bool UiDelClusterCore401(string tx, int p, out int a, out int b)
        {
            a = p; b = p;
            if (tx == null || p < 0 || p >= tx.Length) return false;
            char first = tx[p];
            if (char.IsSurrogate(first)) return false;
            if (UiDelBreak401(first)) return false;
            if (UiIsJoiner401(first)) return false;
            if ((first >= (char)0xFE00 && first <= (char)0xFE0F) || first == (char)0x20E3) return false;
            if (UiDelMark401(tx, p) && !UiDelBreak401(tx[p - 1])) return false;
            int e = p + 1;
            if (UiZwnjDelete396On) { int a2, b2; if (UiJoinerUnitCore396(tx, p, false, out a2, out b2)) e = b2; }
            if (e > tx.Length) return false;
            char last = tx[e - 1];
            if (char.IsSurrogate(last) || UiDelBreak401(last)) return false;
            bool joinOk = UiZwnjDelete396On && UiJoinerPartner396(first);
            int len = tx.Length, i = e;
            while (i < len)
            {
                if (UiDelMark401(tx, i)) { i++; continue; }
                if (joinOk && UiIsJoiner401(tx[i])) { i++; continue; }
                break;
            }
            if (i <= e) return false;
            a = p; b = i; return true;
        }
        public static string LabUiDeleteUnit401(string tx, int p)
        {
            if (string.IsNullOrEmpty(tx) || p < 0 || p > tx.Length) return "-";
            int a, b;
            if (UiDelCluster401On && UiDelClusterCore401(tx, p, out a, out b)) return a + "," + b + ",cluster";
            if (UiZwnjDelete396On && UiJoinerUnitCore396(tx, p, false, out a, out b)) return a + "," + b + ",joiner";
            if (p >= tx.Length) return p + "," + p + ",none";
            return p + "," + (p + 1) + ",orig";
        }
        public static string LabShapeInput(string text) { return ShapeOneToOne(text); }
        public static float[] LabPenTable(string text, float w)
        {
            string shaped = ShapeOneToOne(text);
            int n = shaped.Length;
            bool paraLtr = !FirstStrongIsArabic(text, false);
            byte[] cls = new byte[n], lvl = new byte[n], cls0 = new byte[n];
            UbaCompute(shaped, null, paraLtr, cls, lvl, cls0);
            float[] pen = new float[n], wid = new float[n]; byte[] lv = new byte[n];
            float x = 0f;
            for (int k = 0; k < n; k++) { char c = shaped[k]; wid[k] = (IsArabicMark(c) || c == InputPlaceholder361 || c == '\n' || c == '\r') ? 0f : w; pen[k] = x; x += wid[k]; }
            byte maxL = LineLevels(lvl, cls0, shaped, 0, n, paraLtr, lv);
            bool mirror = maxL > 0;
            if (mirror && maxL == 1 && paraLtr) { bool anyR = false; for (int k = 0; k < n; k++) if (lv[k] > 0) { anyR = true; break; } if (!anyR) mirror = false; }
            if (mirror && n >= 2) ReflectLine361(pen, wid, lv, n, maxL);
            SplitLigatures362(shaped, pen, wid, n);
            float[] r = new float[3 * n];
            for (int k = 0; k < n; k++) { r[k] = pen[k]; r[n + k] = wid[k]; r[2 * n + k] = lv[k]; }
            return r;
        }

        // ---- Checks for text boxes (used by the tests) ----
        public static float LabCaretX(float[] px, float[] pw, byte[] lv, int a, int b, int p) { float x; return CaretXCore(px, pw, lv, a, b, p, out x) ? x : float.NaN; }
        public static float LabBoundaryX(float[] px, float[] pw, byte[] lv, int a, int b, int nb) { float x; return BoundaryXCore(px, pw, lv, a, b, nb, out x) ? x : float.NaN; }
        public static int LabIndexFromX(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, float x) { return IndexFromXCore(px, pw, lv, a, b, lineEnd, x); }
        public static int[] LabMoveStep(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, bool left, int cur) { int nb; int np = MoveStepCore(px, pw, lv, a, b, lineEnd, p, left, cur, out nb); return new int[] { np, nb }; }
        public static float[] LabHighlightRuns(float[] px, float[] pw, int lo, int hi)
        {
            int cap = hi - lo + 1; float[] rl = new float[cap], rh = new float[cap];
            int c = HighlightRunsCore(px, pw, lo, hi, rl, rh);
            float[] r = new float[2 * c]; for (int i = 0; i < c; i++) { r[2 * i] = rl[i]; r[2 * i + 1] = rh[i]; }
            return r;
        }
        public static int LabMoveEdge(bool paraRtl, bool left, int L, int lineCount, int a, int lineEnd) { return MoveEdgeCore(paraRtl, left, L, lineCount, a, lineEnd); }
        private static Hist362 _labHist362 = new Hist362();
        public static void LabHistReset() { _labHist362 = new Hist362(); }
        public static void LabHistRecord(string text, int a, int f) { HistRecord362(_labHist362, text, a, f); }
        public static string LabHistStep(bool undo, string cur, int a, int f)
        {
            HistState362 s = HistStep362(_labHist362, undo, cur, a, f);
            if (s == null) return "";
            _labHist362.Applying = true; HistRecord362(_labHist362, s.Text, s.A, s.F); _labHist362.Applying = false;
            return s.Text + "|" + s.A + "|" + s.F;
        }
        public static string LabHistCounts() { return _labHist362.Undo.Count + "/" + _labHist362.Redo.Count; }
        public static int[] LabMoveDecide(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, bool left, int cur, bool paraRtl, int L, int lineCount) { int np, nb; int v = MoveDecideCore(px, pw, lv, a, b, lineEnd, p, left, cur, paraRtl, L, lineCount, out np, out nb); return new int[] { v, np, nb }; }
        public static string LabWordBounds(string text, int p) { int s, e; return WordBoundsCore(text, p, out s, out e) ? (s + "|" + e) : ""; }
        public static string LabVerticalTarget(float[] px, float[] pw, byte[] lv, int a2, int b2, int le2, float x) { int nb; int np = VerticalTargetCore(px, pw, lv, a2, b2, le2, x, out nb); return np + "|" + nb; }
        public static string LabShapeMode(string text, int mode) { return ShapeLogicalArabicEx(text, mode); }
        public static bool LabMajority(string text, bool rich) { return ArabicMajorityUi(text, rich); }
        public static bool LabParaRtl368(string text, bool rich) { return ParaRtlDecide368(text, rich); }
        public static string LabHideFormat(string s) { return HideFormatUi369(s); }
        public static string LabInputDisplay(string text) { string s = ShapeOneToOne(text); return UiHideFormatOn ? HideFormatUi369(s) : s; }
        public static float[] LabPenTableWrap(string text, float w, bool softWrap, bool markFix)
        {
            string shaped = ShapeOneToOne(text);
            int n = shaped.Length;
            bool paraLtr = !FirstStrongIsArabic(text, false);
            byte[] cls = new byte[n], lvl = new byte[n], cls0 = new byte[n];
            bool[] tg = (shaped.IndexOf('<') >= 0) ? MarkTags(shaped) : null;
            UbaCompute(shaped, tg, paraLtr, cls, lvl, cls0);
            float[] pen = new float[n], wid = new float[n]; byte[] lv = new byte[n];
            float x = 0f;
            for (int k = 0; k < n; k++) { char c = shaped[k]; wid[k] = (c == InputPlaceholder361 || c == '\n' || c == '\r' || (tg != null && tg[k])) ? 0f : (IsArabicMark(c) ? (markFix ? 4f : 0f) : w); pen[k] = x; x += wid[k]; }
            int zw; if (softWrap) WrapSpacesCore(shaped, 0, n, pen, wid, out zw);
            int mc; if (markFix) CompactMarksCore(shaped, 0, n, pen, wid, out mc);
            byte maxL = LineLevels(lvl, cls0, shaped, 0, n, paraLtr, lv);
            bool mirror = maxL > 0;
            if (mirror && maxL == 1 && paraLtr) { bool anyR = false; for (int k = 0; k < n; k++) if (lv[k] > 0) { anyR = true; break; } if (!anyR) mirror = false; }
            if (mirror && n >= 2) ReflectLine361(pen, wid, lv, n, maxL);
            SplitLigatures362(shaped, pen, wid, n);
            float[] r = new float[3 * n];
            for (int k = 0; k < n; k++) { r[k] = pen[k]; r[n + k] = wid[k]; r[2 * n + k] = lv[k]; }
            return r;
        }
        public static string LabEdgeEntry(float[] px, float[] pw, byte[] lv, int a2, int b2, int le2, bool rightEdge) { int nb; int np = LineEdgeEntryCore(px, pw, lv, a2, b2, le2, rightEdge, out nb); return np + "|" + nb; }
        public static int LabDefaultBoundary(float[] pw, byte[] lv, int a, int b, int p) { return DefaultBoundaryCore(pw, lv, a, b, p); }
        public static int LabBackspaceTarget(float[] px, float[] pw, byte[] lv, int a, int b, int lineEnd, int p, int nb) { return BackspaceTargetCore(px, pw, lv, a, b, lineEnd, p, nb); }
        public static bool LabHasTags(string s) { return HasUnityTags370(s); }
        public static bool LabInputPara(string full) { return ParaRtlDecide368(full, UiTagMajorityOn && HasUnityTags370(full)); }
        public static string LabUnhackUi(string text) { return UnhackUi371(text); }
        public static string LabUnhackUi2(string text) { return UnhackUi372(text); }
        public static string LabUnhackUi3(string text) { return UnhackUi373(text); }
        public static string LabShapeTags373(string text, bool rich, int mode) { return ShapeTagAware373(text, rich, mode); }
        public static string LabShapeTagsOld(string text, bool rich, int mode) { return ShapeTagAwareEx(text, rich, mode); }
        public static bool LabPreShapedUntouched(string text) { return PreShapedMajority378(text) && !UiUnhackOn; }
        public static bool LabPreShapedMajority(string text) { return PreShapedMajority378(text); }
        public static string LabVisualMirror377(string text, bool rich, bool majority)
        {
            string shaped = ShapeTagAware(text, rich);
            bool[] tag = (rich && shaped.IndexOf('<') >= 0) ? MarkTags(shaped) : null;
            bool paraLtr = majority ? !ParaRtlDecide368(text, rich) : !FirstStrongIsArabic(text, rich);
            int n = shaped.Length;
            byte[] cls = new byte[n], lvl = new byte[n], cls0 = new byte[n];
            UbaCompute(shaped, tag, paraLtr, cls, lvl, cls0);
            char[] d = ApplyL4(shaped, lvl, tag).ToCharArray();
            if (UiMirrorFullOn) for (int i = 0; i < n; i++) if ((lvl[i] & 1) == 1 && (tag == null || !tag[i]) && MirIndex377(d[i]) >= 0) d[i] = MirTo377[MirIndex377(d[i])];
            return VisualString(new string(d), lvl, cls0, paraLtr, tag);
        }
        public static char LabMirrorGlyph(char c) { return MirrorGlyph377(c); }
    }
}
