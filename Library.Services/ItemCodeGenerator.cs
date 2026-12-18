using System.Text.RegularExpressions;

namespace Library.Services
{
    public static class ItemCodeGenerator
    {
        private const string CodeNumberPattern = @"^ITD-{0}-(\d{{5}})$";
        private const string CodeFormat = "ITD-{0}-{1:D5}";

        public static string GenerateNextCode(string? lastItemCode, string prefix)
        {
            int lastNumber = 0;

            if (!string.IsNullOrEmpty(lastItemCode))
            {
                var pattern = string.Format(CodeNumberPattern, Regex.Escape(prefix));
                var match = Regex.Match(lastItemCode, pattern);
                if (match.Success)
                {
                    lastNumber = int.Parse(match.Groups[1].Value);
                }
            }

            return string.Format(CodeFormat, prefix, lastNumber + 1);
        }
    }
}