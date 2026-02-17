using System.Text.RegularExpressions;

namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTransformationClasses
{
    /// <summary>
    /// Simulates Azure Data Factory aggregate transformations.
    /// Parses and executes groupBy and aggregate functions from data flow scripts.
    /// </summary>
    internal static class AggregateTransformation
    {
        /// <summary>
        /// Simulates an aggregate transformation from parsed script.
        /// Example script: "vAllEGroupAccountRelationship aggregate(groupBy(GroupPortfolioCode),
        ///     GroupIPD = min(MemberPortfolioIPD),
        ///     GroupClearanceDate = min(MemberPortfolioClearanceDate),
        ///     GroupBaseCurrency = first(BaseCurrency)) ~> NewGroupMinDates"
        /// </summary>
        public static List<Dictionary<string, object>> AggregateFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            var inputStreamName = operation.InputStreams.FirstOrDefault();
            if (string.IsNullOrEmpty(inputStreamName) || !dataStreams.ContainsKey(inputStreamName))
            {
                Console.WriteLine($"  ERROR: Input stream '{inputStreamName}' not found");
                return new List<Dictionary<string, object>>();
            }

            var input = dataStreams[inputStreamName];

            // Parse the aggregate configuration
            var (groupByColumns, aggregations) = ParseAggregateConfiguration(operation.RawScript);

            Console.WriteLine($"  Aggregate:");
            Console.WriteLine($"    Group By: {string.Join(", ", groupByColumns)}");
            Console.WriteLine($"    Aggregations: {aggregations.Count}");

            // Perform grouping
            var grouped = GroupData(input, groupByColumns);

            Console.WriteLine($"    Groups: {grouped.Count}");

            // Apply aggregations
            var result = new List<Dictionary<string, object>>();

            foreach (var group in grouped)
            {
                var aggregatedRow = new Dictionary<string, object>();

                // Add group by columns
                foreach (var groupByColumn in groupByColumns)
                {
                    if (group.First().ContainsKey(groupByColumn))
                    {
                        aggregatedRow[groupByColumn] = group.First()[groupByColumn];
                    }
                }

                // Apply each aggregation
                foreach (var (outputColumn, function, sourceColumn) in aggregations)
                {
                    try
                    {
                        var aggregatedValue = ApplyAggregation(group, function, sourceColumn);
                        aggregatedRow[outputColumn] = aggregatedValue;

                        // Log first row for debugging
                        if (result.Count == 0)
                        {
                            Console.WriteLine($"      {outputColumn} = {function}({sourceColumn}) = {aggregatedValue}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"    WARNING: Failed to aggregate {outputColumn}: {ex.Message}");
                        aggregatedRow[outputColumn] = null!;
                    }
                }

                result.Add(aggregatedRow);
            }

            Console.WriteLine($"    Result: {result.Count} rows");
            return result;
        }

        /// <summary>
        /// Parses aggregate configuration from script text.
        /// Returns group by columns and list of (outputColumn, function, sourceColumn) tuples.
        /// </summary>
        private static (List<string> groupByColumns, List<(string outputColumn, string function, string sourceColumn)> aggregations)
            ParseAggregateConfiguration(string scriptText)
        {
            var groupByColumns = new List<string>();
            var aggregations = new List<(string, string, string)>();

            // Extract groupBy columns
            // Pattern: "groupBy(Column1, Column2, ...)"
            var groupByMatch = Regex.Match(scriptText, @"groupBy\(([^)]+)\)");
            if (groupByMatch.Success)
            {
                var groupByText = groupByMatch.Groups[1].Value;
                groupByColumns = groupByText.Split(',')
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToList();
            }

            // Extract aggregation expressions
            // Pattern: "outputColumn = function(sourceColumn),"
            var aggregateBlock = ExtractAggregateFunctionsBlock(scriptText);
            var lines = aggregateBlock.Split(new[] { '\n', '\r', ',' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith("groupBy"))
                    continue;

                // Match: "GroupIPD = min(MemberPortfolioIPD)"
                var aggMatch = Regex.Match(trimmed, @"(\w+)\s*=\s*(\w+)\(([^)]+)\)");
                if (aggMatch.Success)
                {
                    var outputColumn = aggMatch.Groups[1].Value.Trim();
                    var function = aggMatch.Groups[2].Value.Trim().ToLower();
                    var sourceColumn = aggMatch.Groups[3].Value.Trim();

                    aggregations.Add((outputColumn, function, sourceColumn));
                }
            }

            return (groupByColumns, aggregations);
        }

        /// <summary>
        /// Extracts the aggregate functions block from the script.
        /// </summary>
        private static string ExtractAggregateFunctionsBlock(string scriptText)
        {
            // Find the aggregate(...) block
            var aggregateMatch = Regex.Match(scriptText, @"aggregate\((.*?)\)\s*~>", RegexOptions.Singleline);
            if (aggregateMatch.Success)
            {
                return aggregateMatch.Groups[1].Value;
            }

            return string.Empty;
        }

        /// <summary>
        /// Groups data by specified columns.
        /// </summary>
        private static List<List<Dictionary<string, object>>> GroupData(
            List<Dictionary<string, object>> data,
            List<string> groupByColumns)
        {
            if (groupByColumns.Count == 0)
            {
                // No grouping - treat all data as one group
                return new List<List<Dictionary<string, object>>> { data };
            }

            // Create composite key for grouping
            var grouped = data.GroupBy(row =>
            {
                var keyParts = groupByColumns
                    .Select(col => row.ContainsKey(col) ? row[col]?.ToString() ?? "" : "")
                    .ToArray();
                return string.Join("|||", keyParts); // Use delimiter unlikely to appear in data
            });

            return grouped.Select(g => g.ToList()).ToList();
        }

        /// <summary>
        /// Applies an aggregation function to a group of rows.
        /// Supports: min, max, first, last, sum, count, avg
        /// </summary>
        private static object ApplyAggregation(
            List<Dictionary<string, object>> group,
            string function,
            string sourceColumn)
        {
            if (group.Count == 0)
            {
                return null!;
            }

            // Get values from the group for this column
            var values = group
                .Where(row => row.ContainsKey(sourceColumn) && row[sourceColumn] != null)
                .Select(row => row[sourceColumn])
                .ToList();

            if (values.Count == 0)
            {
                return null!;
            }

            return function.ToLower() switch
            {
                "min" => ApplyMin(values),
                "max" => ApplyMax(values),
                "first" => values.First(),
                "last" => values.Last(),
                "sum" => ApplySum(values),
                "count" => values.Count,
                "avg" or "average" => ApplyAverage(values),
                "countdistinct" => values.Distinct().Count(),
                _ => values.First() // Default to first value
            };
        }

        /// <summary>
        /// Applies MIN aggregation - works with dates, numbers, and strings.
        /// </summary>
        private static object? ApplyMin(List<object> values)
        {
            if (values.Count == 0) return null;

            var firstValue = values[0];

            return firstValue switch
            {
                DateTime _ => values.Cast<DateTime>().Min(),
                int _ => values.Cast<int>().Min(),
                long _ => values.Cast<long>().Min(),
                decimal _ => values.Cast<decimal>().Min(),
                double _ => values.Cast<double>().Min(),
                string _ => values.Cast<string>().Min(),
                _ => values.First()
            };
        }

        /// <summary>
        /// Applies MAX aggregation - works with dates, numbers, and strings.
        /// </summary>
        private static object? ApplyMax(List<object> values)
        {
            if (values.Count == 0) return null;

            var firstValue = values[0];

            return firstValue switch
            {
                DateTime _ => values.Cast<DateTime>().Max(),
                int _ => values.Cast<int>().Max(),
                long _ => values.Cast<long>().Max(),
                decimal _ => values.Cast<decimal>().Max(),
                double _ => values.Cast<double>().Max(),
                string _ => values.Cast<string>().Max(),
                _ => values.First()
            };
        }

        /// <summary>
        /// Applies SUM aggregation - works with numeric types.
        /// </summary>
        private static object ApplySum(List<object> values)
        {
            if (values.Count == 0) return 0;

            var firstValue = values[0];

            return firstValue switch
            {
                int _ => values.Cast<int>().Sum(),
                long _ => values.Cast<long>().Sum(),
                decimal _ => values.Cast<decimal>().Sum(),
                double _ => values.Cast<double>().Sum(),
                _ => values.Count // Fallback to count
            };
        }

        /// <summary>
        /// Applies AVERAGE aggregation - works with numeric types.
        /// </summary>
        private static object ApplyAverage(List<object> values)
        {
            if (values.Count == 0) return 0;

            var firstValue = values[0];

            return firstValue switch
            {
                int _ => values.Cast<int>().Average(),
                long _ => values.Cast<long>().Average(),
                decimal _ => values.Cast<decimal>().Average(),
                double _ => values.Cast<double>().Average(),
                _ => values.Count // Fallback to count
            };
        }
    }

    /// <summary>
    /// Represents a parsed data flow operation.
    /// </summary>
    internal class DataFlowOperation
    {
        public string Type { get; set; } = "";
        public string OutputName { get; set; } = "";
        public string RawScript { get; set; } = "";
        public List<string> InputStreams { get; set; } = new();

        // Join-specific
        public string? JoinLeftStream { get; set; }
        public string? JoinRightStream { get; set; }
        public string? JoinLeftColumn { get; set; }
        public string? JoinRightColumn { get; set; }
        public string? JoinType { get; set; }

        // Aggregate-specific
        public List<string>? AggregateGroupBy { get; set; }
    }
}