using System.Collections.Generic;
using System.Linq;

namespace BanhMi
{
    /// <summary>Turns observations into sentences. Every line comes from something that really happened.</summary>
    public static class QualityFeedbackGenerator
    {
        /// <summary>Fills both feedback lists of the result, the most important lines first.</summary>
        public static void Write(QualityEvaluationResult result, IEnumerable<QualityFinding> findings, QualityFeedbackData texts)
        {
            // Mistakes are sorted by the points they cost, praise by the weight of its criterion.
            List<QualityFinding> sorted = findings.OrderByDescending(finding => GetImportance(result, finding)).ToList();
            result.mistakes = sorted.Where(finding => !finding.positive).ToList();
            result.positiveFeedback = BuildLines(sorted.Where(finding => finding.positive), texts);
            result.negativeFeedback = BuildLines(result.mistakes, texts);
        }

        private static float GetImportance(QualityEvaluationResult result, QualityFinding finding)
        {
            QualityCriterion criterion = result.GetCriterion(finding.criterion);
            if (criterion == null) return 0f;
            return finding.positive ? criterion.weight : criterion.weight * (100 - criterion.score);
        }

        /// <summary>The same remark about several ingredients becomes one line: "Thiếu pate, ngò rí".</summary>
        private static List<string> BuildLines(IEnumerable<QualityFinding> findings, QualityFeedbackData texts)
        {
            var lines = new List<string>();
            foreach (IGrouping<FeedbackCode, QualityFinding> group in findings.GroupBy(finding => finding.code))
            {
                string template = texts.GetText(group.Key);
                if (string.IsNullOrEmpty(template)) continue;
                if (template.Contains("{actual}"))
                {
                    foreach (QualityFinding finding in group) lines.Add(Fill(template, finding, finding.ingredientName));
                }
                else
                {
                    lines.Add(Fill(template, group.First(), string.Join(", ", group.Select(finding => finding.ingredientName))));
                }
            }
            return lines;
        }

        private static string Fill(string template, QualityFinding finding, string ingredients)
        {
            string line = template.Replace("{ingredient}", ingredients)
                .Replace("{actual}", finding.actual.ToString()).Replace("{expected}", finding.expected.ToString());
            return char.ToUpperInvariant(line[0]) + line.Substring(1);
        }
    }
}
