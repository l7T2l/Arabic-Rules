// Copyright 2026 Reem (7T2)
// Licensed under the Apache License, Version 2.0. See the LICENSE file in the repository root.
//
// ArabicRules - tests/VectorTool.cs
// Runs the recorded test vectors against the rules and says how many pass.
//
//   VectorTool verify <file-or-folder> ...     run *.vec files, exit code 0 = all equal
//   VectorTool facade <corpus.txt>             check the documented entry points against the rules they wrap
//   VectorTool make <corpus.txt> <out.vec> [--provider none|windows-icu]
//                                              record a new vector file from the CURRENT code (only after a deliberate rule change)
//   options:  --asm <file> --type <full type name>   run against another build of the rules that has the same public members
//
// A vector file is plain text, one call per line, fields separated by TAB:
//   C  Method  args...  =>  result                      one call
//   T  name  Method  args...  =>  result                a call whose float[] result is kept as a table ($name.x $name.w $name.l $name.n)
//   L  loop  Method  args...  =>  r0;r1;r2...           the same call for every value of the loop; {} stands for the value
// Values: s:text (\uXXXX escapes)  i:int  b:0|1  f:float  c:char  F:floats  I:ints  B:bytes  Z:flags  ~ = null
// Several results of one call (return value, then out parameters) are joined with |.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace ArabicRules.Tests
{
    public static partial class VectorTool
    {
        static Type _type = typeof(ArabicRules.Core);
        static readonly Dictionary<string, MethodInfo> _methods = new Dictionary<string, MethodInfo>();
        static readonly Dictionary<string, float[]> _tables = new Dictionary<string, float[]>();
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // Implemented only in private builds that compare against a foreign type; compiled away otherwise.
        static partial void ForeignSetup(Type type, string provider, ref bool handled, ref bool available);

        public static int Main(string[] args)
        {
            try { return Run(args); }
            catch (Exception ex) { Console.WriteLine("ERROR " + ex); return 2; }
        }

        static int Run(string[] args)
        {
            List<string> pos = new List<string>(); string asm = null, typeName = null, provider = "none";
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--asm" && i + 1 < args.Length) asm = args[++i];
                else if (args[i] == "--type" && i + 1 < args.Length) typeName = args[++i];
                else if (args[i] == "--provider" && i + 1 < args.Length) provider = args[++i];
                else pos.Add(args[i]);
            }
            if (asm != null)
            {
                Assembly x = Assembly.LoadFrom(Path.GetFullPath(asm));
                _type = x.GetType(typeName, true);
            }
            if (pos.Count >= 2 && pos[0] == "verify") return Verify(pos.GetRange(1, pos.Count - 1));
            if (pos.Count == 2 && pos[0] == "facade") return Facade(pos[1]);
            if (pos.Count == 3 && pos[0] == "make") return Make(pos[1], pos[2], provider);
            Console.WriteLine("usage: VectorTool verify <file-or-folder>... | facade <corpus.txt> | make <corpus.txt> <out.vec> [--provider none|windows-icu]");
            return 2;
        }

        // ---------------------------------------------------------------- break provider

        static bool SetProvider(string kind)
        {
            bool handled = false, available = true;
            ForeignSetup(_type, kind, ref handled, ref available);
            if (handled) return available;
            FieldInfo bp = _type.GetField("BreakProvider", BindingFlags.Public | BindingFlags.Static);
            if (bp == null) return kind == "none";
            if (kind == "windows-icu")
            {
                if (!WindowsIcuBreaks.IsAvailable()) return false;
                bp.SetValue(null, new Func<string, int, bool[]>(WindowsIcuBreaks.Breaks));
            }
            else bp.SetValue(null, null);
            return true;
        }

        // ---------------------------------------------------------------- values

        static string Esc(string s)
        {
            StringBuilder sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= (char)0x20 && c <= (char)0x7E && c != '\\' && c != ';' && c != '|') sb.Append(c);
                else sb.Append("\\u").Append(((int)c).ToString("X4", Inv));
            }
            return sb.ToString();
        }

        static string Unesc(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 5 < s.Length && s[i + 1] == 'u') { sb.Append((char)int.Parse(s.Substring(i + 2, 4), NumberStyles.HexNumber, Inv)); i += 5; }
                else sb.Append(s[i]);
            }
            return sb.ToString();
        }

        static string F(float v) { return v.ToString("R", Inv); }

        static string Enc(object v)
        {
            if (v == null) return "~";
            if (v is string) return "s:" + Esc((string)v);
            if (v is bool) return (bool)v ? "b:1" : "b:0";
            if (v is int) return "i:" + ((int)v).ToString(Inv);
            if (v is byte) return "i:" + ((byte)v).ToString(Inv);
            if (v is float) return "f:" + F((float)v);
            if (v is char) return "c:" + Esc(((char)v).ToString());
            StringBuilder sb = new StringBuilder();
            if (v is float[]) { float[] a = (float[])v; sb.Append("F:"); for (int i = 0; i < a.Length; i++) { if (i > 0) sb.Append(','); sb.Append(F(a[i])); } return sb.ToString(); }
            if (v is int[]) { int[] a = (int[])v; sb.Append("I:"); for (int i = 0; i < a.Length; i++) { if (i > 0) sb.Append(','); sb.Append(a[i].ToString(Inv)); } return sb.ToString(); }
            if (v is byte[]) { byte[] a = (byte[])v; sb.Append("B:"); for (int i = 0; i < a.Length; i++) { if (i > 0) sb.Append(','); sb.Append(a[i].ToString(Inv)); } return sb.ToString(); }
            if (v is bool[]) { bool[] a = (bool[])v; sb.Append("Z:"); for (int i = 0; i < a.Length; i++) sb.Append(a[i] ? '1' : '0'); return sb.ToString(); }
            throw new InvalidOperationException("cannot write a value of type " + v.GetType().Name);
        }

        static float[] Floats(string body)
        {
            if (body.Length == 0) return new float[0];
            string[] p = body.Split(','); float[] a = new float[p.Length];
            for (int i = 0; i < p.Length; i++) a[i] = float.Parse(p[i], Inv);
            return a;
        }

        static int[] Ints(string body)
        {
            if (body.Length == 0) return new int[0];
            string[] p = body.Split(','); int[] a = new int[p.Length];
            for (int i = 0; i < p.Length; i++) a[i] = int.Parse(p[i], Inv);
            return a;
        }

        // Floats are written by the runtime that recorded the file; read them back and write them again with this
        // runtime so that two spellings of the same number compare equal.
        static string Canon(string result)
        {
            if (result.IndexOf("f:", StringComparison.Ordinal) < 0 && result.IndexOf("F:", StringComparison.Ordinal) < 0) return result;
            string[] its = result.Split(';');
            for (int i = 0; i < its.Length; i++)
            {
                string[] toks = its[i].Split('|');
                for (int k = 0; k < toks.Length; k++)
                {
                    if (toks[k].StartsWith("f:", StringComparison.Ordinal)) toks[k] = "f:" + F(float.Parse(toks[k].Substring(2), Inv));
                    else if (toks[k].StartsWith("F:", StringComparison.Ordinal)) toks[k] = Enc(Floats(toks[k].Substring(2)));
                }
                its[i] = string.Join("|", toks);
            }
            return string.Join(";", its);
        }

        static object Arg(string tok, Type pt, object loopVal)
        {
            if (tok == "{}")
            {
                if (loopVal is int)
                {
                    if (pt == typeof(char)) return (char)(int)loopVal;
                    if (pt == typeof(float)) return (float)(int)loopVal;
                }
                return loopVal;
            }
            if (tok == "~") return null;
            if (tok[0] == '$')
            {
                int dot = tok.LastIndexOf('.');
                float[] t = _tables[tok.Substring(1, dot - 1)]; int n = t.Length / 3; char part = tok[dot + 1];
                if (part == 'n') return n;
                if (part == 'x') { float[] a = new float[n]; Array.Copy(t, 0, a, 0, n); return a; }
                if (part == 'w') { float[] a = new float[n]; Array.Copy(t, n, a, 0, n); return a; }
                byte[] lv = new byte[n]; for (int i = 0; i < n; i++) lv[i] = (byte)t[2 * n + i];
                return lv;
            }
            string body = tok.Substring(2);
            switch (tok[0])
            {
                case 's': return Unesc(body);
                case 'i': return int.Parse(body, Inv);
                case 'b': return body == "1";
                case 'f': return float.Parse(body, Inv);
                case 'c': return Unesc(body)[0];
                case 'F': return Floats(body);
                case 'I': return Ints(body);
                case 'B': { int[] v = Ints(body); byte[] a = new byte[v.Length]; for (int i = 0; i < v.Length; i++) a[i] = (byte)v[i]; return a; }
                case 'Z': { bool[] a = new bool[body.Length]; for (int i = 0; i < a.Length; i++) a[i] = body[i] == '1'; return a; }
            }
            throw new FormatException("bad value '" + tok + "'");
        }

        // ---------------------------------------------------------------- calls

        static MethodInfo Find(string name, int inputs)
        {
            string key = name + "/" + inputs; MethodInfo hit;
            if (_methods.TryGetValue(key, out hit)) return hit;
            foreach (MethodInfo mi in _type.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (mi.Name != name) continue;
                int n = 0; foreach (ParameterInfo p in mi.GetParameters()) if (!p.IsOut) n++;
                if (n == inputs) { _methods[key] = mi; return mi; }
            }
            throw new MissingMethodException(_type.FullName + "." + name + " with " + inputs + " inputs");
        }

        static object Raw(MethodInfo mi, string[] f, int from, int to, object loopVal, out object[] argv)
        {
            ParameterInfo[] ps = mi.GetParameters();
            argv = new object[ps.Length]; int k = from;
            for (int i = 0; i < ps.Length; i++)
            {
                if (ps[i].IsOut) continue;
                Type pt = ps[i].ParameterType;
                argv[i] = Arg(f[k++], pt, loopVal);
            }
            return mi.Invoke(null, argv);
        }

        static string Call(string[] f, int method, int to, object loopVal)
        {
            MethodInfo mi = Find(f[method], to - method - 1);
            object[] argv; object r;
            try { r = Raw(mi, f, method + 1, to, loopVal, out argv); }
            catch (TargetInvocationException ex) { return "!" + (ex.InnerException != null ? ex.InnerException.GetType().Name : ex.GetType().Name); }
            StringBuilder sb = new StringBuilder();
            if (mi.ReturnType != typeof(void)) sb.Append(Enc(r));
            ParameterInfo[] ps = mi.GetParameters();
            for (int i = 0; i < ps.Length; i++) if (ps[i].IsOut) { if (sb.Length > 0) sb.Append('|'); sb.Append(Enc(argv[i])); }
            return sb.ToString();
        }

        static List<object> LoopValues(string spec)
        {
            List<object> v = new List<object>(); string body = spec.Substring(2);
            if (spec[0] == 'f') { foreach (float x in Floats(body)) v.Add(x); return v; }
            int dd = body.IndexOf("..", StringComparison.Ordinal);
            bool hex = spec[0] == 'c';
            int a = int.Parse(body.Substring(0, dd), hex ? NumberStyles.HexNumber : NumberStyles.Integer, Inv);
            int b = int.Parse(body.Substring(dd + 2), hex ? NumberStyles.HexNumber : NumberStyles.Integer, Inv);
            for (int i = a; i <= b; i++) v.Add(i);
            return v;
        }

        // f = the fields of a line before "=>" ; returns the result text
        static string Eval(string[] f, int n)
        {
            if (f[0] == "C") return Call(f, 1, n, null);
            if (f[0] == "T")
            {
                string r = Call(f, 2, n, null);
                if (r.StartsWith("F:", StringComparison.Ordinal)) _tables[f[1]] = Floats(r.Substring(2));
                return r;
            }
            if (f[0] == "L")
            {
                List<object> vals = LoopValues(f[1]);
                MethodInfo mi = Find(f[2], n - 3);
                bool noOut = true; foreach (ParameterInfo p in mi.GetParameters()) if (p.IsOut) noOut = false;
                StringBuilder sb = new StringBuilder();
                bool flags = noOut && mi.ReturnType == typeof(bool), chars = noOut && mi.ReturnType == typeof(char);
                if (flags) sb.Append("Z:"); else if (chars) sb.Append("s:");
                for (int i = 0; i < vals.Count; i++)
                {
                    string r = Call(f, 2, n, vals[i]);
                    if (flags && r.Length == 3 && r[0] == 'b') sb.Append(r[2]);
                    else if (chars && r.Length > 2 && r[0] == 'c') sb.Append(r, 2, r.Length - 2);
                    else { if (i > 0) sb.Append(';'); sb.Append(r); }
                }
                return sb.ToString();
            }
            throw new FormatException("unknown line kind '" + f[0] + "'");
        }

        // ---------------------------------------------------------------- verify

        static void Collect(string path, List<string> files)
        {
            if (Directory.Exists(path)) { string[] fs = Directory.GetFiles(path, "*.vec", SearchOption.AllDirectories); Array.Sort(fs, StringComparer.Ordinal); files.AddRange(fs); }
            else files.Add(path);
        }

        static int Verify(List<string> paths)
        {
            List<string> files = new List<string>();
            foreach (string p in paths) Collect(p, files);
            int totalOk = 0, totalBad = 0, skipped = 0;
            foreach (string file in files)
            {
                _tables.Clear();
                string[] lines = File.ReadAllLines(file, Encoding.UTF8);
                int ok = 0, bad = 0; bool skip = false; string prov = "none";
                foreach (string ln in lines) if (ln.StartsWith("#provider ", StringComparison.Ordinal)) prov = ln.Substring(10).Trim();
                if (!SetProvider(prov)) { Console.WriteLine("SKIPPED " + Path.GetFileName(file) + " (needs the break provider '" + prov + "', not available here)"); skipped++; skip = true; }
                for (int li = 0; li < lines.Length && !skip; li++)
                {
                    string ln = lines[li];
                    if (ln.Length == 0 || ln[0] == '#') continue;
                    string[] f = ln.Split('\t');
                    int arrow = Array.IndexOf(f, "=>");
                    if (arrow < 0 || arrow + 1 >= f.Length) { bad++; Console.WriteLine("  bad line " + (li + 1)); continue; }
                    string actual;
                    try { actual = Eval(f, arrow); }
                    catch (Exception ex) { actual = "!!" + ex.GetType().Name + " " + ex.Message; }
                    string expected = Canon(f[arrow + 1]);
                    if (expected == actual) ok++;
                    else
                    {
                        bad++;
                        if (bad <= 10)
                        {
                            Console.WriteLine("  DIFFERENT " + Path.GetFileName(file) + " line " + (li + 1) + ": " + string.Join(" ", f, 0, arrow));
                            Console.WriteLine("    expected " + Short(expected));
                            Console.WriteLine("    actual   " + Short(actual));
                        }
                    }
                }
                if (!skip) Console.WriteLine((bad == 0 ? "OK      " : "FAILED  ") + Path.GetFileName(file) + "  lines equal=" + ok + " different=" + bad + "  provider=" + prov);
                totalOk += ok; totalBad += bad;
            }
            SetProvider("none");
            Console.WriteLine("VERIFY-END files=" + files.Count + " skipped=" + skipped + " equal=" + totalOk + " different=" + totalBad + " runtime=" + Environment.Version);
            return totalBad == 0 ? 0 : 1;
        }

        static string Short(string s) { return s.Length <= 300 ? s : s.Substring(0, 300) + "..."; }

        // ---------------------------------------------------------------- corpus

        static List<string> ReadCorpus(string path)
        {
            List<string> c = new List<string>();
            foreach (string ln in File.ReadAllLines(path, Encoding.UTF8))
            {
                if (ln.Length == 0 || ln[0] == '#') continue;
                string s = Unesc(ln);
                c.Add(s == "\0" ? "" : s);
            }
            return c;
        }

        // ---------------------------------------------------------------- facade checks

        static string Strip(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            foreach (char c in s) if (c != '\n' && c != '\r' && c != ArabicText.Placeholder) sb.Append(c);
            return sb.ToString();
        }

        static int Facade(string corpusPath)
        {
            List<string> corpus = ReadCorpus(corpusPath);
            int checks = 0, bad = 0;
            string[] provs = WindowsIcuBreaks.IsAvailable() ? new string[] { "none", "windows-icu" } : new string[] { "none" };
            foreach (string prov in provs)
            {
                SetProvider(prov);
                foreach (string t in corpus)
                {
                    for (int rich = 0; rich < 2; rich++)
                    {
                        // ToVisual (ordered line by line through BidiParagraph) against the one-pass check function of the rules
                        string a = Strip(ArabicText.ToVisual(t, rich == 1)), b = Strip(Core.LabVisualMirror377(t, rich == 1, true));
                        checks++; if (a != b) { bad++; if (bad <= 10) Console.WriteLine("  DIFFERENT ToVisual rich=" + rich + " text=" + Esc(t) + "\n    facade " + Esc(a) + "\n    rules  " + Esc(b)); }
                    }
                    BidiParagraph bp = new BidiParagraph(t);
                    checks++; if (bp.Display.Length != t.Length || bp.Levels.Length != t.Length) { bad++; if (bad <= 10) Console.WriteLine("  DIFFERENT Display length text=" + Esc(t)); }
                    for (int p = 0; p <= t.Length; p++)
                    {
                        int s, e; TextUnits.ForwardDeleteRange(t, p, out s, out e);
                        string lab = Core.LabUiDeleteUnit401(t, p); string mine = null;
                        if (lab.EndsWith(",cluster", StringComparison.Ordinal) || lab.EndsWith(",joiner", StringComparison.Ordinal) || lab.EndsWith(",none", StringComparison.Ordinal)) mine = s + "," + e + lab.Substring(lab.LastIndexOf(','));
                        else if (lab.EndsWith(",orig", StringComparison.Ordinal))
                        {
                            bool pair = p + 1 < t.Length && char.IsHighSurrogate(t[p]) && char.IsLowSurrogate(t[p + 1]);
                            mine = s + "," + (pair ? e - 1 : e) + ",orig";
                        }
                        checks++; if (t.Length > 0 && mine != lab) { bad++; if (bad <= 10) Console.WriteLine("  DIFFERENT ForwardDeleteRange p=" + p + " text=" + Esc(t) + " facade=" + mine + " rules=" + lab); }
                        if (p > 0)
                        {
                            TextUnits.BackwardDeleteRange(t, p, out s, out e);
                            checks++; if (!(e == p && s < p && s >= 0 && p - s <= 2)) { bad++; if (bad <= 10) Console.WriteLine("  DIFFERENT BackwardDeleteRange p=" + p + " text=" + Esc(t)); }
                        }
                    }
                    bool[] st = TextUnits.CaretStops(t);
                    if (st != null)
                    {
                        int q = 0, count = 0;
                        while (q < t.Length) { int nx = TextUnits.NextCaretStop(t, q); checks++; if (nx <= q || nx > t.Length || !st[nx]) { bad++; break; } if (TextUnits.PreviousCaretStop(t, nx) != q) { bad++; if (bad <= 10) Console.WriteLine("  DIFFERENT caret stops text=" + Esc(t) + " at " + q); break; } q = nx; count++; }
                        checks++; if (count != Core.LabClusterCount394(t)) { bad++; if (bad <= 10) Console.WriteLine("  DIFFERENT caret stop count text=" + Esc(t)); }
                    }
                }
            }
            SetProvider("none");
            Console.WriteLine("FACADE-END strings=" + corpus.Count + " providers=" + provs.Length + " checks=" + checks + " different=" + bad);
            return bad == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------- make

        static List<string> _plan;
        static void P(params string[] fields) { _plan.Add(string.Join("\t", fields)); }
        static string S(string t) { return "s:" + Esc(t); }
        static string I(int v) { return "i:" + v.ToString(Inv); }

        static object Direct(string method, params object[] args)
        {
            foreach (MethodInfo mi in _type.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                if (mi.Name != method) continue;
                ParameterInfo[] ps = mi.GetParameters(); int n = 0; foreach (ParameterInfo p in ps) if (!p.IsOut) n++;
                if (n != args.Length) continue;
                object[] argv = new object[ps.Length]; int k = 0;
                for (int i = 0; i < ps.Length; i++) if (!ps[i].IsOut) argv[i] = args[k++];
                object r = mi.Invoke(null, argv);
                if (mi.ReturnType == typeof(void) || ps.Length != args.Length) { object[] all = new object[ps.Length + 1]; all[0] = r; Array.Copy(argv, 0, all, 1, ps.Length); return all; }
                return r;
            }
            throw new MissingMethodException(method);
        }

        static string XList(float[] t, int a, int b)
        {
            int n = t.Length / 3; List<float> xs = new List<float>();
            float lo = float.MaxValue, hi = float.MinValue;
            for (int k = a; k < b; k++) { float w = t[n + k]; if (w <= 0f) continue; float x = t[k]; if (x < lo) lo = x; if (x + w > hi) hi = x + w; xs.Add(x + w * 0.25f); xs.Add(x + w * 0.5f); xs.Add(x + w * 0.75f); }
            if (xs.Count == 0) { xs.Add(0f); xs.Add(5f); }
            else { xs.Add(lo - 12f); xs.Add(lo - 0.5f); xs.Add(lo); xs.Add(hi); xs.Add(hi + 0.5f); xs.Add(hi + 12f); }
            xs.Sort();
            StringBuilder sb = new StringBuilder("f:");
            for (int i = 0; i < xs.Count; i++) { if (i > 0) sb.Append(','); sb.Append(F(xs[i])); }
            return sb.ToString();
        }

        static void PlanGeometry(string name, string S0, float[] t, int a, int b, bool full)
        {
            string X = "$" + name + ".x", W = "$" + name + ".w", L = "$" + name + ".l";
            string A = I(a), B = I(b), pr = "i:" + a + ".." + b, vr = "i:0.." + (b - a), xs = XList(t, a, b);
            P("L", pr, "LabCaretX", X, W, L, A, B, "{}");
            P("L", pr, "LabDefaultBoundary", W, L, A, B, "{}");
            P("L", vr, "LabBoundaryX", X, W, L, A, B, "{}");
            P("L", pr, "LabMoveStep", X, W, L, A, B, B, "{}", "b:1", "i:-1");
            P("L", pr, "LabMoveStep", X, W, L, A, B, B, "{}", "b:0", "i:-1");
            P("L", xs, "LabIndexFromX", X, W, L, A, B, B, "{}");
            P("L", xs, "LabIndexFromX396", X, W, L, A, B, B, "{}", "b:0");
            P("L", xs, "LabIndexFromX396", X, W, L, A, B, B, "{}", "b:1");
            P("C", "LabEdgeEntry", X, W, L, A, B, B, "b:0");
            P("C", "LabEdgeEntry", X, W, L, A, B, B, "b:1");
            if (!full) return;
            P("L", xs, "LabVerticalTarget", X, W, L, A, B, B, "{}");
            for (int left = 0; left < 2; left++)
                for (int rtl = 0; rtl < 2; rtl++)
                    P("L", pr, "LabMoveDecide", X, W, L, A, B, B, "{}", "b:" + left, "i:-1", "b:" + rtl, "i:0", "i:2");
            P("L", pr, "LabMoveDecide", X, W, L, A, B, B, "{}", "b:1", "i:-1", "b:1", "i:1", "i:2");
            P("L", pr, "LabMoveDecide", X, W, L, A, B, B, "{}", "b:0", "i:-1", "b:0", "i:0", "i:1");
            // walk the whole line with the visual boundary carried from step to step, in both directions
            foreach (int p0 in new int[] { a, (a + b) / 2, b })
            {
                P("L", vr, "LabMoveStep", X, W, L, A, B, B, I(p0), "b:1", "{}");
                P("L", vr, "LabMoveStep", X, W, L, A, B, B, I(p0), "b:0", "{}");
                P("L", vr, "LabBackspaceTarget", X, W, L, A, B, B, I(p0), "{}");
            }
            P("L", pr, "LabHighlightRuns", X, W, A, "{}");
            P("L", pr, "LabHighlightRuns", X, W, "{}", B);
        }

        static int Make(string corpusPath, string outPath, string provider)
        {
            if (!SetProvider(provider)) { Console.WriteLine("the break provider '" + provider + "' is not available here"); return 2; }
            List<string> corpus = ReadCorpus(corpusPath);
            _plan = new List<string>();
            _plan.Add("# ArabicRules test vectors. Recorded from the reference build; every line must give the same result on the code in src/.");
            _plan.Add("# Format: see the top of tests/VectorTool.cs. Do not edit by hand.");
            _plan.Add("#provider " + provider);
            // With a break provider only the calls that can use it are recorded; all the others are in the file recorded without one.
            bool unitsOnly = provider != "none";
            if (unitsOnly) { PlanUnits(corpus); return WritePlan(outPath, corpus.Count, provider); }
            _plan.Add("# ---- single characters");
            string[] ranges = { "0020..007E", "00A0..00FF", "0590..05FF", "0600..06FF", "0750..077F", "08A0..08FF", "2000..206F", "2190..21FF", "2200..22FF", "2300..23FF", "2700..27FF", "2980..29FF", "2E00..2E5F", "3000..303F", "E700..E8FF", "FB50..FDFF", "FE50..FEFF", "FF00..FF65" };
            string[] charFns = { "IsArabicLetter", "IsArabicLetter394", "IsArabicMark", "IsPresentationForm", "IsArabicBlockUi394", "IsDictScriptUi394", "MirrorBracketChar", "MirrorGlyph377", "LabMirrorGlyph", "UiDelPrepend401", "UiJoinerPartner396" };
            foreach (string fn in charFns) foreach (string r in ranges) P("L", "c:" + r, fn, "{}");
            string[] stableRanges = { "0020..007E", "0600..06FF", "2000..206F", "FB50..FDFF", "FE70..FEFF" };
            foreach (string fn in new string[] { "IsOtherLetterUi394", "UiDelBreak401" }) foreach (string r in stableRanges) P("L", "c:" + r, fn, "{}");
            _plan.Add("# ---- line edge rule");
            for (int rtl = 0; rtl < 2; rtl++) for (int left = 0; left < 2; left++)
                foreach (int[] lc in new int[][] { new int[] { 0, 1 }, new int[] { 0, 3 }, new int[] { 1, 3 }, new int[] { 2, 3 } })
                    P("C", "LabMoveEdge", "b:" + rtl, "b:" + left, I(lc[0]), I(lc[1]), "i:10", "i:20");
            _plan.Add("# ---- undo history (the lines of this block depend on each other, in order)");
            P("C", "LabHistReset");
            string[] hist = { "", "a", "ab", "ab", "abc", "abc d", "abc" };
            for (int i = 0; i < hist.Length; i++) { P("C", "LabHistRecord", S(hist[i]), I(hist[i].Length), I(hist[i].Length)); P("C", "LabHistCounts"); }
            P("C", "LabHistStep", "b:1", S("abc"), "i:3", "i:3"); P("C", "LabHistCounts");
            P("C", "LabHistStep", "b:1", S("abc d"), "i:5", "i:5"); P("C", "LabHistCounts");
            P("C", "LabHistStep", "b:0", S("abc"), "i:3", "i:3"); P("C", "LabHistCounts");
            P("C", "LabHistRecord", S("abc x"), "i:1", "i:5"); P("C", "LabHistCounts");
            P("C", "LabHistStep", "b:0", S("abc x"), "i:5", "i:5"); P("C", "LabHistCounts");
            for (int i = 0; i < 9; i++) { P("C", "LabHistStep", "b:1", S("z"), "i:0", "i:1"); }
            P("C", "LabHistCounts"); P("C", "LabHistReset");

            int tableNo = 0;
            for (int ci = 0; ci < corpus.Count; ci++)
            {
                string t = corpus[ci]; string S0 = S(t); int n = t.Length;
                _plan.Add("# ---- " + (ci + 1) + ": " + Esc(t));
                bool tags = t.IndexOf('<') >= 0;
                for (int rich = 0; rich < (tags ? 2 : 1); rich++)
                {
                    string R = "b:" + rich;
                    P("C", "LabShape", S0, R);
                    P("C", "LabDisplay", S0, R, "b:1");
                    P("C", "LabVisual", S0, R, "b:1");
                    P("C", "LabVisual", S0, R, "b:0");
                    P("C", "LabLevels", S0, R);
                    P("C", "LabParaRtl", S0, R);
                    P("C", "LabParaRtl368", S0, R);
                    P("C", "LabMajority", S0, R);
                    P("C", "LabVisualMirror377", S0, R, "b:1");
                    P("C", "LabVisualMirror377", S0, R, "b:0");
                    if (rich == 1)
                    {
                        P("C", "LabVisualStrip", S0, R, "b:1");
                        for (int mode = 0; mode < 3; mode++) { P("C", "LabShapeTags373", S0, R, I(mode)); P("C", "LabShapeTagsOld", S0, R, I(mode)); }
                    }
                }
                for (int mode = 0; mode < 3; mode++) P("C", "LabShapeMode", S0, I(mode));
                foreach (string fn in new string[] { "LabShapeInput", "LabInputDisplay", "LabHideFormat", "LabInputPara", "LabHasTags", "LabPreShapedMajority", "LabPreShapedUntouched", "LabUnhackUi", "LabUnhackUi2", "LabUnhackUi3", "LabClusterCount394", "UiClusterStarts394" }) P("C", fn, S0);
                if (n == 0) continue;
                // the same text as another tool would have pre-shaped and reversed it
                object vis = Direct("LabVisual", t, false, true);
                if (vis is string && (string)vis != t)
                {
                    string V = S((string)vis);
                    foreach (string fn in new string[] { "LabPreShapedMajority", "LabUnhackUi", "LabUnhackUi2", "LabUnhackUi3", "DetectVisual371" }) P("C", fn, V);
                    P("C", "DecodeVisual371", V, "b:1");
                }
                if (n > 64) continue;
                string pr = "i:0.." + n, cr = "i:0.." + (n - 1);
                P("L", pr, "LabWordBounds", S0, "{}");
                P("L", pr, "UiParagraphBounds393", S0, "{}");
                P("L", pr, "UiJoinerUnitCore396", S0, "{}", "b:0");
                P("L", pr, "UiJoinerUnitCore396", S0, "{}", "b:1");
                P("L", cr, "UiSpaceAtParaLevel398", S0, "{}", "b:0");
                P("L", cr, "UiSpaceAtParaLevel398", S0, "{}", "b:1");
                PlanUnitsOf(t, S0);
                if (t.IndexOf('\n') >= 0 || t.IndexOf('\r') >= 0) continue;
                if (n >= 2)
                {
                    string wr = "i:1.." + (n - 1);
                    for (int rtl = 0; rtl < 2; rtl++)
                    {
                        P("L", wr, "LabUiW3Home398", S0, "{}", "b:" + rtl);
                        P("L", wr, "LabUiW3HomeLine398", S0, "{}", "i:1", "b:" + rtl);
                        P("L", wr, "LabUiW3End398", S0, "{}", "b:" + rtl);
                        P("L", "i:1.." + n, "LabUiW3HomeVis398", S0, "b:" + rtl, "{}");
                    }
                }
                if (n > 40) continue;
                string name = "t" + (++tableNo);
                P("T", name, "LabPenTable", S0, "f:10");
                float[] tb = (float[])Direct("LabPenTable", t, 10f);
                PlanGeometry(name, S0, tb, 0, n, n <= 24);
                if (n >= 9) PlanGeometry(name, S0, tb, n / 3, n - n / 3, false);
                bool marks = false; foreach (char c in t) if (c >= (char)0x064B && c <= (char)0x0652) marks = true;
                List<bool[]> wraps = new List<bool[]>(); wraps.Add(new bool[] { true, true });
                if (marks) wraps.Add(new bool[] { false, true });
                if (t[n - 1] == ' ') wraps.Add(new bool[] { true, false });
                for (int wi = 0; wi < wraps.Count; wi++)
                {
                    string wname = name + "w" + wi;
                    P("T", wname, "LabPenTableWrap", S0, "f:10", wraps[wi][0] ? "b:1" : "b:0", wraps[wi][1] ? "b:1" : "b:0");
                    float[] tw = (float[])Direct("LabPenTableWrap", t, 10f, wraps[wi][0], wraps[wi][1]);
                    PlanGeometry(wname, S0, tw, 0, n, false);
                }
            }
            return WritePlan(outPath, corpus.Count, provider);
        }

        // the calls whose result can depend on the break provider
        static void PlanUnitsOf(string t, string S0)
        {
            int n = t.Length; string pr = "i:0.." + n;
            P("L", pr, "WordBounds394", S0, "{}");
            P("L", pr, "LabDblBounds395", S0, "{}");
            P("L", pr, "UiWordStart398", S0, "{}");
            P("L", pr, "UiMoveWordLeft398", S0, "{}");
            P("L", pr, "UiMoveWordRight398", S0, "{}");
            P("L", pr, "LabUiDeleteUnit401", S0, "{}");
            P("L", pr, "UiDelClusterCore401", S0, "{}");
            P("L", pr, "UiDelMark401", S0, "{}");
            foreach (int anchor in new int[] { 0, n / 2, n - 1 })
            {
                object[] wb = (object[])Direct("WordBounds394", t, anchor);
                if ((bool)wb[0]) P("L", pr, "LabUiUnitDrag398", S0, "i:2", I((int)wb[3]), I((int)wb[4]), "{}");
                object[] pb = (object[])Direct("UiParagraphBounds393", t, anchor);
                P("L", pr, "LabUiUnitDrag398", S0, "i:3", I((int)pb[3]), I((int)pb[4]), "{}");
            }
        }

        static void PlanUnits(List<string> corpus)
        {
            for (int ci = 0; ci < corpus.Count; ci++)
            {
                string t = corpus[ci]; string S0 = S(t);
                _plan.Add("# ---- " + (ci + 1) + ": " + Esc(t));
                P("C", "LabClusterCount394", S0);
                P("C", "UiClusterStarts394", S0);
                if (t.Length == 0 || t.Length > 64) continue;
                PlanUnitsOf(t, S0);
            }
        }

        static int WritePlan(string outPath, int strings, string provider)
        {
            _tables.Clear();
            using (StreamWriter w = new StreamWriter(outPath, false, new UTF8Encoding(false)))
            {
                w.NewLine = "\n"; int calls = 0;
                foreach (string ln in _plan)
                {
                    if (ln.Length == 0 || ln[0] == '#') { w.WriteLine(ln); continue; }
                    string[] f = ln.Split('\t');
                    w.WriteLine(ln + "\t=>\t" + Eval(f, f.Length)); calls++;
                }
                Console.WriteLine("MAKE-END strings=" + strings + " lines=" + calls + " provider=" + provider + " type=" + _type.FullName + " -> " + Path.GetFileName(outPath));
            }
            SetProvider("none");
            return 0;
        }
    }
}
