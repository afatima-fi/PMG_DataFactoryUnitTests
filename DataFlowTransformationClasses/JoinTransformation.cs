using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTransformationClasses
{
    internal class JoinTransformation
    {
        internal static List<Dictionary<string, object>> JoinFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {

            Console.WriteLine($"  Join Configuration:");
            Console.WriteLine($"    Left: {operation.JoinLeftStream}");
            Console.WriteLine($"    Right: {operation.JoinRightStream}");
            Console.WriteLine($"    Condition: {operation.JoinLeftColumn} == {operation.JoinRightColumn}");
            Console.WriteLine($"    Type: {operation.JoinType}");

            if (string.IsNullOrEmpty(operation.JoinLeftStream) ||
                string.IsNullOrEmpty(operation.JoinRightStream))
            {
                Console.WriteLine($"  ERROR: Missing stream names");
                return new List<Dictionary<string, object>>();
            }

            if (!dataStreams.ContainsKey(operation.JoinLeftStream))
            {
                Console.WriteLine($"  ERROR: Left stream '{operation.JoinLeftStream}' not found");
                Console.WriteLine($"  Available streams: {string.Join(", ", dataStreams.Keys)}");
                return new List<Dictionary<string, object>>();
            }

            if (!dataStreams.ContainsKey(operation.JoinRightStream))
            {
                Console.WriteLine($"  ERROR: Right stream '{operation.JoinRightStream}' not found");
                Console.WriteLine($"  Available streams: {string.Join(", ", dataStreams.Keys)}");
                return new List<Dictionary<string, object>>();
            }

            var leftData = dataStreams[operation.JoinLeftStream];
            var rightData = dataStreams[operation.JoinRightStream];

            Console.WriteLine($"    Left rows: {leftData.Count}");
            Console.WriteLine($"    Right rows: {rightData.Count}");

            var joinConditions = new List<(string, string)>
            {
                (operation.JoinLeftColumn!, operation.JoinRightColumn!)
            };

            return PerformJoin(leftData, rightData, joinConditions, operation.JoinType ?? "inner");
        }
        private static List<Dictionary<string, object>> PerformJoin(
            List<Dictionary<string, object>> leftData,
            List<Dictionary<string, object>> rightData,
            List<(string leftColumn, string rightColumn)> joinConditions,
            string joinType)
        {
            var result = new List<Dictionary<string, object>>();
            int matchCount = 0;

            foreach (var leftRow in leftData)
            {
                bool matched = false;

                foreach (var rightRow in rightData)
                {
                    // Check if all join conditions match
                    bool allConditionsMatch = true;

                    foreach (var (leftColumn, rightColumn) in joinConditions)
                    {
                        if (!leftRow.ContainsKey(leftColumn) || !rightRow.ContainsKey(rightColumn))
                        {
                            allConditionsMatch = false;
                            break;
                        }

                        var leftValue = leftRow[leftColumn]?.ToString();
                        var rightValue = rightRow[rightColumn]?.ToString();

                        if (!string.Equals(leftValue, rightValue, StringComparison.OrdinalIgnoreCase))
                        {
                            allConditionsMatch = false;
                            break;
                        }
                    }

                    if (allConditionsMatch)
                    {
                        matched = true;
                        matchCount++;

                        // Create merged row
                        var mergedRow = new Dictionary<string, object>(leftRow);

                        // Add columns from right side (avoiding duplicates)
                        foreach (var kvp in rightRow)
                        {
                            string columnName = kvp.Key;

                            // If column exists in left, prefix right-side version
                            if (mergedRow.ContainsKey(columnName))
                            {
                                // In ADF, duplicate columns get prefixed with source name
                                // For now, skip duplicates or use a simple prefix
                                continue;
                            }

                            mergedRow[columnName] = kvp.Value;
                        }

                        result.Add(mergedRow);

                        // For inner join, one match is enough
                        if (joinType == "inner")
                        {
                            break;
                        }
                    }
                }

                // Handle left outer join - include unmatched left rows
                if (!matched && (joinType == "left" || joinType == "leftouter"))
                {
                    result.Add(new Dictionary<string, object>(leftRow));
                }
            }

            Console.WriteLine($"    Matches found: {matchCount}");
            Console.WriteLine($"    Result rows: {result.Count}");

            return result;
        }


    }
}
