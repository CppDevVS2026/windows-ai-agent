using System;
using System.Drawing;
using System.Windows.Forms;

namespace GtaVModTools
{
    /// <summary>
    /// Provides basic C# syntax highlighting for RichTextBox controls.
    /// Uses native Windows Forms — no external text editor dependencies.
    /// </summary>
    public class SyntaxHighlighter
    {
        private static readonly string[] Keywords = new string[]
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch",
            "char", "checked", "class", "const", "continue", "decimal", "default",
            "delegate", "do", "double", "else", "enum", "event", "explicit",
            "extern", "false", "finally", "fixed", "float", "for", "foreach",
            "goto", "if", "implicit", "in", "int", "interface", "internal",
            "is", "lock", "long", "namespace", "new", "null", "object",
            "operator", "out", "override", "params", "private", "protected",
            "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
            "sizeof", "stackalloc", "static", "string", "struct", "switch",
            "this", "throw", "true", "try", "typeof", "uint", "ulong",
            "unchecked", "unsafe", "ushort", "using", "var", "virtual", "void",
            "volatile", "while", "yield", "async", "await", "get", "set",
            "partial", "value", "where"
        };

        private static readonly Color KeywordColor = Color.FromArgb(86, 156, 214);    // blue
        private static readonly Color StringColor = Color.FromArgb(214, 157, 133);     // orange
        private static readonly Color CommentColor = Color.FromArgb(87, 166, 74);      // green
        private static readonly Color TypeColor = Color.FromArgb(78, 201, 176);        // teal
        private static readonly Color NumberColor = Color.FromArgb(181, 206, 168);      // light green
        private static readonly Color DefaultColor = Color.FromArgb(220, 220, 220);    // light gray
        private static readonly Color BackgroundColor = Color.FromArgb(30, 30, 30);    // dark

        public static void ApplyDarkTheme(RichTextBox rtb)
        {
            rtb.BackColor = BackgroundColor;
            rtb.ForeColor = DefaultColor;
            rtb.Font = new Font("Consolas", 10f);
        }

        public static void Highlight(RichTextBox rtb)
        {
            int selStart = rtb.SelectionStart;
            int selLen = rtb.SelectionLength;
            rtb.SuspendLayout();

            // Reset all to default
            rtb.SelectAll();
            rtb.SelectionColor = DefaultColor;

            string text = rtb.Text;
            int i = 0;

            while (i < text.Length)
            {
                // String literal
                if (text[i] == '"')
                {
                    int start = i;
                    i++;
                    while (i < text.Length && text[i] != '"')
                    {
                        if (text[i] == '\\' && i + 1 < text.Length) i++;
                        i++;
                    }
                    if (i < text.Length) i++; // closing quote
                    Colorize(rtb, start, i - start, StringColor);
                    continue;
                }

                // Char literal
                if (text[i] == '\'')
                {
                    int start = i;
                    i++;
                    while (i < text.Length && text[i] != '\'')
                    {
                        if (text[i] == '\\' && i + 1 < text.Length) i++;
                        i++;
                    }
                    if (i < text.Length) i++;
                    Colorize(rtb, start, i - start, StringColor);
                    continue;
                }

                // Line comment
                if (i + 1 < text.Length && text[i] == '/' && text[i + 1] == '/')
                {
                    int start = i;
                    while (i < text.Length && text[i] != '\n') i++;
                    Colorize(rtb, start, i - start, CommentColor);
                    continue;
                }

                // Block comment
                if (i + 1 < text.Length && text[i] == '/' && text[i + 1] == '*')
                {
                    int start = i;
                    i += 2;
                    while (i + 1 < text.Length && !(text[i] == '*' && text[i + 1] == '/')) i++;
                    if (i + 1 < text.Length) i += 2;
                    Colorize(rtb, start, i - start, CommentColor);
                    continue;
                }

                // Number
                if (char.IsDigit(text[i]) && (i == 0 || !char.IsLetterOrDigit(text[i - 1])))
                {
                    int start = i;
                    while (i < text.Length && (char.IsDigit(text[i]) || text[i] == '.' ||
                           text[i] == 'f' || text[i] == 'd' || text[i] == 'x' ||
                           text[i] == 'X' || text[i] == 'L' || text[i] == 'u' ||
                           (text[i] >= 'a' && text[i] <= 'f') ||
                           (text[i] >= 'A' && text[i] <= 'F')))
                        i++;
                    Colorize(rtb, start, i - start, NumberColor);
                    continue;
                }

                // Identifier / keyword
                if (char.IsLetter(text[i]) || text[i] == '_')
                {
                    int start = i;
                    while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_'))
                        i++;
                    string word = text.Substring(start, i - start);

                    if (Array.IndexOf(Keywords, word) >= 0)
                        Colorize(rtb, start, i - start, KeywordColor);
                    else if (char.IsUpper(word[0]) && word.Length > 1)
                        Colorize(rtb, start, i - start, TypeColor);
                    continue;
                }

                // Preprocessor directives
                if (text[i] == '#' && (i == 0 || text[i - 1] == '\n'))
                {
                    int start = i;
                    while (i < text.Length && text[i] != '\n') i++;
                    Colorize(rtb, start, i - start, Color.Gray);
                    continue;
                }

                i++;
            }

            rtb.SelectionStart = selStart;
            rtb.SelectionLength = selLen;
            rtb.ResumeLayout();
        }

        private static void Colorize(RichTextBox rtb, int start, int length, Color color)
        {
            rtb.Select(start, length);
            rtb.SelectionColor = color;
        }
    }
}
