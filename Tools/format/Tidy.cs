// Puts one statement on a line and wraps long lines. Only white space changes: the compiled game stays byte for byte the same.
// Usage: Tidy <file.cs> [more files]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

static class Tidy
{
    const int Width = 140, Short = 118;

    static int Main(string[] files)
    {
        foreach (var f in files)
        {
            string src = File.ReadAllText(f), res = new Printer(src).Run();
            if (Plain(src) != Plain(res)) { Console.WriteLine("MISMATCH " + f); return 1; }
            if (src != res) File.WriteAllText(f, res, new UTF8Encoding(false));
        }
        return 0;
    }

    static string Plain(string s) => new string(s.Where(c => !char.IsWhiteSpace(c)).ToArray());

    class Printer
    {
        readonly SyntaxNode root;
        readonly Dictionary<int, int> breaks = new Dictionary<int, int>();   // token start -> indent of the new line
        readonly HashSet<int> gap = new HashSet<int>();                      // tokens that want an empty line above

        public Printer(string src)
        {
            var opt = new CSharpParseOptions(LanguageVersion.CSharp9, DocumentationMode.None);
            root = CSharpSyntaxTree.ParseText(src, opt).GetRoot();
        }

        static int Flat(SyntaxNode n)
        {
            int len = 0; bool space = false;
            foreach (char c in n.ToString()) { if (char.IsWhiteSpace(c)) { space = true; continue; } if (space) len++; space = false; len++; }
            return len;
        }
        static bool HasComment(SyntaxNode n) => n.DescendantTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) && n.Span.Contains(t.Span));

        void Break(SyntaxToken t, int depth) { if (!t.IsMissing && t.Span.Length > 0) breaks[t.SpanStart] = depth; }

        void Members(IEnumerable<SyntaxNode> list, int d)
        {
            SyntaxNode last = null;
            foreach (var m in list)
            {
                Break(m.GetFirstToken(), d); Visit(m, d);
                bool big = Big(m), before = last != null && Big(last);
                if (last != null && (big || before)) gap.Add(m.GetFirstToken().SpanStart);
                last = m;
            }
        }
        static bool Big(SyntaxNode m) => m is BaseTypeDeclarationSyntax && !(m is EnumDeclarationSyntax && Flat(m) < Short)
            || m is BaseMethodDeclarationSyntax b && b.Body != null && !Tiny(b.Body);

        static bool Tiny(BlockSyntax b) => b.Statements.Count == 0
            || b.Statements.Count == 1 && !Control(b.Statements[0]) && Flat(b.Parent) < Short && !HasComment(b);
        static bool Control(StatementSyntax s) => s is IfStatementSyntax || s is ForStatementSyntax || s is ForEachStatementSyntax || s is ForEachVariableStatementSyntax
            || s is WhileStatementSyntax || s is DoStatementSyntax || s is SwitchStatementSyntax || s is TryStatementSyntax || s is UsingStatementSyntax || s is LockStatementSyntax;

        void Visit(SyntaxNode n, int d)
        {
            switch (n)
            {
                case CompilationUnitSyntax u:
                    foreach (var x in u.Usings) Break(x.GetFirstToken(), d);
                    foreach (var x in u.AttributeLists) Break(x.GetFirstToken(), d);
                    Members(u.Members, d); return;
                case NamespaceDeclarationSyntax ns:
                    Break(ns.OpenBraceToken, d); foreach (var x in ns.Usings) Break(x.GetFirstToken(), d + 1);
                    Members(ns.Members, d + 1); Break(ns.CloseBraceToken, d); return;
                case TypeDeclarationSyntax t:
                    if (t.Members.Count <= 3 && Flat(t) < Short && !HasComment(t) && t.Members.All(m => m is FieldDeclarationSyntax)) return;
                    Break(t.OpenBraceToken, d); Members(t.Members, d + 1); Break(t.CloseBraceToken, d); return;
                case EnumDeclarationSyntax _: return;
                case AccessorListSyntax a:
                    if (Flat(a.Parent) < Short && !a.DescendantNodes().OfType<StatementSyntax>().Any(s => Control(s)) || a.Accessors.All(x => x.Body == null && x.ExpressionBody == null)) return;
                    Break(a.OpenBraceToken, d); foreach (var x in a.Accessors) { Break(x.GetFirstToken(), d + 1); Visit(x, d + 1); } Break(a.CloseBraceToken, d); return;
                case BlockSyntax b:
                    if (!(b.Parent is StatementSyntax && !(b.Parent is LocalFunctionStatementSyntax)) && Tiny(b)) return;
                    Break(b.OpenBraceToken, d); foreach (var s in b.Statements) { Break(s.GetFirstToken(), d + 1); Visit(s, d + 1); } Break(b.CloseBraceToken, d); return;
                case SwitchStatementSyntax sw:
                    Visit(sw.Expression, d); Break(sw.OpenBraceToken, d);
                    foreach (var s in sw.Sections)
                    {
                        Break(s.GetFirstToken(), d + 1); bool one = Flat(s) < Short && !s.Statements.Any(Control) && !HasComment(s);
                        foreach (var l in s.Labels.Skip(1)) if (!one) Break(l.GetFirstToken(), d + 1);
                        if (!one) foreach (var q in s.Statements) { Break(q.GetFirstToken(), d + 2); Visit(q, d + 2); }
                    }
                    Break(sw.CloseBraceToken, d); return;
                case IfStatementSyntax i:
                    Visit(i.Condition, d);
                    bool flat = i.Else == null && Simple(i.Statement) && Flat(i) < Short;
                    Embedded(i.Statement, d, flat);
                    if (i.Else != null)
                    {
                        Break(i.Else.ElseKeyword, d);
                        if (i.Else.Statement is IfStatementSyntax) Visit(i.Else.Statement, d); else Embedded(i.Else.Statement, d, Simple(i.Else.Statement) && Flat(i.Else) < Short);
                    }
                    return;
                case ForStatementSyntax f: Embedded(f.Statement, d, Simple(f.Statement) && Flat(f) < Short); return;
                case CommonForEachStatementSyntax fe: Visit(fe.Expression, d); Embedded(fe.Statement, d, Simple(fe.Statement) && Flat(fe) < Short); return;
                case WhileStatementSyntax w: Visit(w.Condition, d); Embedded(w.Statement, d, Simple(w.Statement) && Flat(w) < Short); return;
                case UsingStatementSyntax us: Embedded(us.Statement, d, false); return;
                case DoStatementSyntax dw: Embedded(dw.Statement, d, Simple(dw.Statement) && Flat(dw) < Short); return;
                case TryStatementSyntax tr:
                    if (Flat(tr) < Short && tr.Block.Statements.Count < 2) return;
                    Visit(tr.Block, d); foreach (var c in tr.Catches) { Break(c.CatchKeyword, d); Visit(c.Block, d); }
                    if (tr.Finally != null) { Break(tr.Finally.FinallyKeyword, d); Visit(tr.Finally.Block, d); } return;
                case InitializerExpressionSyntax ie when Flat(ie) > Short && ie.Expressions.Count > 1 && !(ie.Expressions[0] is LiteralExpressionSyntax || ie.Expressions[0] is PrefixUnaryExpressionSyntax):
                    if (ie.IsKind(SyntaxKind.ObjectInitializerExpression)) break;
                    Break(ie.OpenBraceToken, d); foreach (var x in ie.Expressions) { Break(x.GetFirstToken(), d + 1); Visit(x, d + 1); } Break(ie.CloseBraceToken, d); return;
                case SwitchExpressionSyntax se when Flat(se) > Short:
                    Break(se.OpenBraceToken, d); foreach (var x in se.Arms) { Break(x.GetFirstToken(), d + 1); Visit(x, d + 1); } Break(se.CloseBraceToken, d); return;
            }
            foreach (var c in n.ChildNodes()) Visit(c, d);
        }

        static bool Simple(StatementSyntax s) => !(s is BlockSyntax) && !Control(s);
        void Embedded(StatementSyntax s, int d, bool flat)
        {
            if (s is BlockSyntax) { Visit(s, d); return; }
            if (!flat) Break(s.GetFirstToken(), d + 1); Visit(s, d + 1);
        }

        struct Piece { public string text; public bool space; public SyntaxToken tok; }

        public string Run()
        {
            Visit(root, 0);
            var o = new StringBuilder(); var line = new List<Piece>(); int indent = 0; string tail = null; bool first = true, sep = false;
            void Flush()
            {
                if (line.Count == 0) { if (tail != null) o.Append(new string(' ', indent * 4)).Append(tail).Append('\n'); tail = null; return; }
                Wrap(o, line, indent, tail); line.Clear(); tail = null;
            }
            foreach (var t in root.DescendantTokens())
            {
                bool newline = breaks.TryGetValue(t.SpanStart, out int want); var notes = new List<string>(); int eol = 0; bool empty = false, raw = false;
                foreach (var v in t.LeadingTrivia)
                {
                    if (v.IsKind(SyntaxKind.EndOfLineTrivia)) { eol++; if (eol > 1 || (eol == 1 && notes.Count == 0 && !first)) empty = true; }
                    else if (v.IsKind(SyntaxKind.SingleLineCommentTrivia) || v.IsKind(SyntaxKind.MultiLineCommentTrivia)) { notes.Add(v.ToString().TrimEnd()); eol = 0; }
                    else if (v.IsDirective) { notes.Add("\u0001" + v.ToFullString().TrimEnd()); eol = 1; raw = true; }
                }
                if (notes.Count > 0 && !newline && !t.IsKind(SyntaxKind.EndOfFileToken)) { newline = true; want = indent + (line.Count > 0 ? 1 : 0); }
                if (tail != null && !newline) { newline = true; want = indent; }
                if (newline || t.IsKind(SyntaxKind.EndOfFileToken))
                {
                    Flush(); indent = want; bool close = t.IsKind(SyntaxKind.CloseBraceToken);
                    if (!first && !close && !sep && (gap.Contains(t.SpanStart) || empty && !raw) && !t.IsKind(SyntaxKind.EndOfFileToken)) o.Append('\n');
                    foreach (var s in notes) { if (s[0] == '\u0001') o.Append(s.Substring(1)); else o.Append(new string(' ', (close ? indent + 1 : indent) * 4)).Append(s); o.Append('\n'); }
                }
                sep = t.IsKind(SyntaxKind.OpenBraceToken) && newline;
                if (t.Span.Length > 0)
                {
                    var p = t.GetPreviousToken(); bool space = line.Count > 0 && (p.TrailingTrivia.Any(v => v.IsKind(SyntaxKind.WhitespaceTrivia) || v.IsKind(SyntaxKind.EndOfLineTrivia)) || t.LeadingTrivia.Count > 0);
                    line.Add(new Piece { text = t.ToString(), space = space, tok = t }); first = false;
                }
                foreach (var v in t.TrailingTrivia) if (v.IsKind(SyntaxKind.SingleLineCommentTrivia) || v.IsKind(SyntaxKind.MultiLineCommentTrivia)) tail = (tail == null ? "" : tail + " ") + v.ToString().TrimEnd();
            }
            Flush(); return o.ToString().TrimEnd('\n') + "\n";
        }

        static bool Inside(SyntaxToken t)
        {
            var s = t.Parent?.FirstAncestorOrSelf<InterpolatedStringExpressionSyntax>();
            return s != null && s.SpanStart < t.SpanStart;
        }

        /// Breaks a long line at the outermost comma or operator that still fits.
        static void Wrap(StringBuilder o, List<Piece> line, int indent, string tail)
        {
            int from = 0, level = indent; bool more = false;
            while (true)
            {
                int col = level * 4, i = from, depth = 0, best = -1, bestRank = int.MaxValue; var sb = new StringBuilder();
                for (; i < line.Count; i++)
                {
                    var p = line[i]; string s = (p.space && i > from ? " " : "") + p.text;
                    if (i > from && col > level * 4 + 46 && !Inside(p.tok))
                    {
                        var prev = line[i - 1].tok; int rank = -1;
                        if (prev.IsKind(SyntaxKind.CommaToken) || prev.IsKind(SyntaxKind.SemicolonToken)) rank = depth * 4 + 1;
                        else if (p.tok.IsKind(SyntaxKind.BarBarToken)) rank = depth * 4 + 1;
                        else if (p.tok.IsKind(SyntaxKind.AmpersandAmpersandToken)) rank = depth * 4 + 2;
                        else if (p.tok.Parent is ConditionalExpressionSyntax && (p.tok.IsKind(SyntaxKind.QuestionToken) || p.tok.IsKind(SyntaxKind.ColonToken))) rank = depth * 4 + 2;
                        else if (prev.IsKind(SyntaxKind.EqualsGreaterThanToken) || prev.IsKind(SyntaxKind.EqualsToken)) rank = depth * 4 + 2;
                        else if (p.tok.Parent is BinaryExpressionSyntax && (p.tok.IsKind(SyntaxKind.PlusToken) || p.tok.IsKind(SyntaxKind.MinusToken))) rank = depth * 4 + 3;
                        if (rank >= 0 && col + p.text.Length <= Width && rank <= bestRank) { best = i; bestRank = rank; }
                    }
                    int cut = s.LastIndexOf('\n'); col = cut >= 0 ? s.Length - cut : col + s.Length;
                    if (p.tok.IsKind(SyntaxKind.OpenParenToken) || p.tok.IsKind(SyntaxKind.OpenBracketToken) || p.tok.IsKind(SyntaxKind.OpenBraceToken)) depth++;
                    if (p.tok.IsKind(SyntaxKind.CloseParenToken) || p.tok.IsKind(SyntaxKind.CloseBracketToken) || p.tok.IsKind(SyntaxKind.CloseBraceToken)) depth--;
                    if (col > Width && best > 0) break;
                }
                int to = i < line.Count && best > 0 ? best : line.Count;
                sb.Append(new string(' ', level * 4)); for (int k = from; k < to; k++) sb.Append(line[k].space && k > from ? " " : "").Append(line[k].text);
                if (to == line.Count) { if (tail != null) sb.Append("   ").Append(tail); o.Append(sb).Append('\n'); return; }
                o.Append(sb).Append('\n'); from = to; if (!more) { more = true; level++; }
            }
        }
    }
}
