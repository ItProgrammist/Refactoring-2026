using System.Text.RegularExpressions;

namespace Library.Models
{
    public sealed class ItemCode : IEquatable<ItemCode>
    {
        private const string CodePattern = @"^ITD-([A-Z]{2,4})-(\d{5})$";

        public string Prefix { get; }
        public int SequenceNumber { get; }
        public string Value => $"ITD-{Prefix}-{SequenceNumber:D5}";

        private ItemCode(string prefix, int sequenceNumber)
        {
            Prefix = prefix;
            SequenceNumber = sequenceNumber;
        }

        public static ItemCode Create(string prefix, int sequenceNumber)
        {
            if (string.IsNullOrWhiteSpace(prefix))
                throw new ArgumentException("Prefix cannot be empty.", nameof(prefix));
            if (sequenceNumber < 1)
                throw new ArgumentOutOfRangeException(nameof(sequenceNumber), "Sequence number must be >= 1.");

            return new ItemCode(prefix.ToUpperInvariant(), sequenceNumber);
        }

        public static bool TryParse(string? rawCode, string expectedPrefix, out ItemCode? code)
        {
            code = null;
            if (string.IsNullOrWhiteSpace(rawCode))
                return false;

            var match = Regex.Match(rawCode, CodePattern);
            if (!match.Success)
                return false;

            var parsedPrefix = match.Groups[1].Value;
            if (!string.Equals(parsedPrefix, expectedPrefix, StringComparison.OrdinalIgnoreCase))
                return false;

            int number = int.Parse(match.Groups[2].Value);
            if (number < 1)
                return false;

            code = new ItemCode(parsedPrefix, number);
            return true;
        }

        public ItemCode Next() => new ItemCode(Prefix, SequenceNumber + 1);

        public override string ToString() => Value;
        public bool Equals(ItemCode? other) => other is not null && Value == other.Value;
        public override bool Equals(object? obj) => obj is ItemCode other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
    }
}
