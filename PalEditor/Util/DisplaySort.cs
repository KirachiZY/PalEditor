using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PalEditor.Util
{
    /// <summary>
    /// 列表展示排序与模糊检索：
    /// 中文（CJK）开头优先于拉丁字母开头；检索忽略空白与常见括号。
    /// </summary>
    public static class DisplaySort
    {
        /// <summary>0=中文等 CJK，1=其它非拉丁，2=拉丁字母，3=空。</summary>
        public static int HeadCategory(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 3;
            char c = FirstSignificantChar(text);
            if (IsCjk(c)) return 0;
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) return 2;
            return 1;
        }

        public static bool IsCjk(char c)
            => (c >= 0x4E00 && c <= 0x9FFF)
               || (c >= 0x3400 && c <= 0x4DBF)
               || (c >= 0xF900 && c <= 0xFAFF)
               || (c >= 0x3000 && c <= 0x303F); // CJK 标点（含全角空格邻近区）

        private static char FirstSignificantChar(string text)
        {
            foreach (char c in text)
            {
                if (char.IsWhiteSpace(c)) continue;
                if (IsBracket(c)) continue;
                return c;
            }
            return text[0];
        }

        private static bool IsBracket(char c)
            => c is '[' or ']' or '【' or '】' or '(' or ')' or '（' or '）' or '「' or '」' or '『' or '』';

        public static IOrderedEnumerable<T> ByDisplayName<T>(IEnumerable<T> source, Func<T, string> keySelector)
        {
            return source.OrderBy(x => HeadCategory(keySelector(x)))
                .ThenBy(x => keySelector(x) ?? string.Empty, StringComparer.CurrentCultureIgnoreCase);
        }

        /// <summary>模糊匹配：原串包含，或去掉空白/括号后包含。</summary>
        public static bool Matches(string haystack, string needle)
        {
            if (string.IsNullOrWhiteSpace(needle)) return true;
            if (string.IsNullOrEmpty(haystack)) return false;
            if (haystack.Contains(needle, StringComparison.OrdinalIgnoreCase)) return true;
            string h = Normalize(haystack);
            string n = Normalize(needle);
            return !string.IsNullOrEmpty(n) && h.Contains(n, StringComparison.OrdinalIgnoreCase);
        }

        public static bool MatchesAny(string needle, params string[] haystacks)
        {
            if (string.IsNullOrWhiteSpace(needle)) return true;
            if (haystacks == null) return false;
            foreach (var h in haystacks)
            {
                if (Matches(h, needle)) return true;
            }
            return false;
        }

        public static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                if (char.IsWhiteSpace(c)) continue;
                if (IsBracket(c)) continue;
                sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
