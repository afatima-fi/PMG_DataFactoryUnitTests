using System.Text.RegularExpressions;

namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTransformationClasses
{
    /// <summary>
    /// Simulates Azure Data Factory union transformations.
    /// Combines multiple data streams into a single output stream.
    /// </summary>
    internal static class UnionTransformation
    {
        /// <summary>
        /// Simulates a union transformation from parsed script.
        /// Example script: "SelectPFNewGroup, selectPFSColumns, selectPFC, selectPFP union(byName: false)~> unionPFPFSPFC"
        /// </summary>
        /// <param name="dataStreams">Dictionary of all available data streams by name.</param>
        /// <param name="operation">The parsed union operation containing input streams and configuration.</param>
        /// <returns>Combined dataset from all input streams.</returns>
        public static List<Dictionary<string, object>> UnionFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            Console.WriteLine($"  Union Configuration:");
            Console.WriteLine($"    Input Streams: {operation.InputStreams.Count}");

            if (operation.InputStreams.Count == 0)
            {
                Console.WriteLine($"  ERROR: No input streams specified for union");
                return new List<Dictionary<string, object>>();
            }

            // Parse union configuration
            var byName = ParseUnionByName(operation.RawScript);
            Console.WriteLine($"    Union By Name: {byName}");

            var result = new List<Dictionary<string, object>>();
            var streamRowCounts = new List<(string streamName, int rowCount)>();

            // Collect all schemas if byName is true
            HashSet<string>? allColumnNames = null;
            if (byName)
            {
                allColumnNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var streamName in operation.InputStreams)
                {
                    if (dataStreams.ContainsKey(streamName) && dataStreams[streamName].Count > 0)
                    {
                        var firstRow = dataStreams[streamName][0];
                        foreach (var key in firstRow.Keys)
                        {
                            allColumnNames.Add(key);
                        }
                    }
                }
                Console.WriteLine($"    Total Unique Columns: {allColumnNames.Count}");
            }

            // Combine all streams
            foreach (var streamName in operation.InputStreams)
            {
                if (!dataStreams.ContainsKey(streamName))
                {
                    Console.WriteLine($"    WARNING: Stream '{streamName}' not found, skipping");
                    continue;
                }

                var streamData = dataStreams[streamName];
                streamRowCounts.Add((streamName, streamData.Count));

                if (byName && allColumnNames != null)
                {
                    // Union by name: ensure all rows have all columns
                    foreach (var row in streamData)
                    {
                        var normalizedRow = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

                        // Add all columns from the schema, use null for missing ones
                        foreach (var columnName in allColumnNames)
                        {
                            if (row.ContainsKey(columnName))
                            {
                                normalizedRow[columnName] = row[columnName];
                            }
                            else
                            {
                                normalizedRow[columnName] = null!;
                            }
                        }

                        result.Add(normalizedRow);
                    }
                }
                else
                {
                    // Union by position: just append rows as-is
                    result.AddRange(streamData.Select(row => new Dictionary<string, object>(row)));
                }
            }

            // Log summary
            Console.WriteLine($"    Stream Details:");
            foreach (var (streamName, rowCount) in streamRowCounts)
            {
                Console.WriteLine($"      {streamName}: {rowCount} rows");
            }
            Console.WriteLine($"    Total Result: {result.Count} rows");

            return result;
        }

        /// <summary>
        /// Parses the union configuration to determine if it's byName or byPosition.
        /// Default is byPosition (false) if not specified.
        /// </summary>
        /// <param name="scriptText">The raw script text containing the union operation.</param>
        /// <returns>True if union is byName, false if byPosition.</returns>
        private static bool ParseUnionByName(string scriptText)
        {
            // Look for "byName: true" or "byName: false" in the union configuration
            var byNameMatch = Regex.Match(scriptText, @"byName:\s*(true|false)", RegexOptions.IgnoreCase);

            if (byNameMatch.Success)
            {
                return string.Equals(byNameMatch.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
            }

            // Default to byPosition (false) if not specified
            return false;
        }

        /// <summary>
        /// Validates that all input streams exist in the data streams dictionary.
        /// </summary>
        /// <param name="dataStreams">Available data streams.</param>
        /// <param name="inputStreams">Required input stream names.</param>
        /// <returns>List of missing stream names.</returns>
        public static List<string> ValidateInputStreams(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            List<string> inputStreams)
        {
            return inputStreams
                .Where(streamName => !dataStreams.ContainsKey(streamName))
                .ToList();
        }

        /// <summary>
        /// Gets the combined schema from all input streams.
        /// Useful for schema validation and analysis.
        /// </summary>
        /// <param name="dataStreams">Available data streams.</param>
        /// <param name="inputStreams">Input stream names to analyze.</param>
        /// <returns>Dictionary mapping column names to their source streams.</returns>
        public static Dictionary<string, List<string>> GetCombinedSchema(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            List<string> inputStreams)
        {
            var schema = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (var streamName in inputStreams)
            {
                if (!dataStreams.ContainsKey(streamName) || dataStreams[streamName].Count == 0)
                    continue;

                var firstRow = dataStreams[streamName][0];
                foreach (var columnName in firstRow.Keys)
                {
                    if (!schema.ContainsKey(columnName))
                    {
                        schema[columnName] = new List<string>();
                    }

                    if (!schema[columnName].Contains(streamName))
                    {
                        schema[columnName].Add(streamName);
                    }
                }
            }

            return schema;
        }

        /// <summary>
        /// Analyzes union compatibility between input streams.
        /// Helps identify potential data quality issues.
        /// </summary>
        /// <param name="dataStreams">Available data streams.</param>
        /// <param name="inputStreams">Input stream names to analyze.</param>
        /// <returns>Analysis report containing warnings and recommendations.</returns>
        public static UnionAnalysisReport AnalyzeUnionCompatibility(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            List<string> inputStreams)
        {
            var report = new UnionAnalysisReport();
            var schema = GetCombinedSchema(dataStreams, inputStreams);

            // Find columns that appear in all streams
            report.CommonColumns = schema
                .Where(kvp => kvp.Value.Count == inputStreams.Count)
                .Select(kvp => kvp.Key)
                .ToList();

            // Find columns that appear in only some streams
            report.PartialColumns = schema
                .Where(kvp => kvp.Value.Count > 0 && kvp.Value.Count < inputStreams.Count)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            // Generate warnings
            if (report.PartialColumns.Count > 0)
            {
                report.Warnings.Add($"Found {report.PartialColumns.Count} columns that don't appear in all streams");
                report.Warnings.Add("These columns will have NULL values for streams that don't contain them");
            }

            // Check for empty streams
            var emptyStreams = inputStreams
                .Where(name => !dataStreams.ContainsKey(name) || dataStreams[name].Count == 0)
                .ToList();

            if (emptyStreams.Count > 0)
            {
                report.Warnings.Add($"Empty or missing streams: {string.Join(", ", emptyStreams)}");
            }

            return report;
        }
    }

    /// <summary>
    /// Represents an analysis report for union compatibility.
    /// </summary>
    public class UnionAnalysisReport
    {
        /// <summary>
        /// Columns that appear in all input streams.
        /// </summary>
        public List<string> CommonColumns { get; set; } = new();

        /// <summary>
        /// Columns that appear in only some streams.
        /// Dictionary maps column name to list of streams containing it.
        /// </summary>
        public Dictionary<string, List<string>> PartialColumns { get; set; } = new();

        /// <summary>
        /// List of warnings about potential data quality issues.
        /// </summary>
        public List<string> Warnings { get; set; } = new();

        /// <summary>
        /// Gets a value indicating whether the union is fully compatible.
        /// </summary>
        public bool IsFullyCompatible => PartialColumns.Count == 0 && Warnings.Count == 0;
    }
}