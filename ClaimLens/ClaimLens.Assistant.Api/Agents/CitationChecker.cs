using System.Text.RegularExpressions;

namespace ClaimLens.Assistant.Api.Agents
{
    public partial class CitationChecker
    {
        [GeneratedRegex(@"\bAR-\d{6}-\d{3}\b", RegexOptions.IgnoreCase)]
        private static partial Regex AccidentNumber();

        // Returns the AR numbers that are in the reply but in none of the evidence texts.
        public static IReadOnlyList<string> FindUnsupported(string reply, IEnumerable<string> evidence)
        {
            var cited = Extract(reply);
            if (cited.Count == 0)
                return [];

            var supported = evidence.SelectMany(Extract).ToHashSet();
            return cited.Where(n => !supported.Contains(n)).ToList();
        }

        private static List<string> Extract(string text) =>
            AccidentNumber().Matches(text).Select(m => m.Value.ToUpperInvariant()).Distinct().ToList();
    }
}
