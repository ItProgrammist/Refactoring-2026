using Library.Models;

namespace Library.Services
{
    public static class ItemCodeGenerator
    {
        public static string GenerateNextCode(string? lastItemCode, string prefix)
        {
            if (ItemCode.TryParse(lastItemCode, prefix, out var parsedCode) && parsedCode != null)
            {
                return parsedCode.Next().Value;
            }

            return ItemCode.Create(prefix, 1).Value;
        }
    }
}