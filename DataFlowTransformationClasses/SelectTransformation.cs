using System.Text.RegularExpressions;

namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTransformationClasses
{
    /// <summary>
    /// Simulates Azure Data Factory select transformations.
    /// Handles column selection, renaming, and mapping operations.
    /// </summary>
    internal static class SelectTransformation
    {
        /// <summary>
        /// Simulates a select transformation from parsed script.
        /// Example script: "stream select(mapColumn(
        ///     NewColumnName = OldColumnName,
        ///     Column2,
        ///     Column3
        /// ), skipDuplicateMapInputs: true, skipDuplicateMapOutputs: true) ~> SelectOutput"
        /// </summary>
        public static List<Dictionary<string, object>> SelectFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            var inputStreamName = operation.InputStreams.FirstOrDefault();

            if (string.IsNullOrEmpty(inputStreamName) || !dataStreams.ContainsKey(inputStreamName))
            {
                Console.WriteLine($"  ERROR: Input stream '{inputStreamName}' not found");
                Console.WriteLine($"  Available streams: {string.Join(", ", dataStreams.Keys)}");
                return new List<Dictionary<string, object>>();
            }

            var input = dataStreams[inputStreamName];

            Console.WriteLine($"  Select Transformation:");
            Console.WriteLine($"    Input Stream: {inputStreamName}");
            Console.WriteLine($"    Input Rows: {input.Count}");

            if (input.Count == 0)
            {
                Console.WriteLine($"    WARNING: No input data to transform");
                return new List<Dictionary<string, object>>();
            }

            // Parse the select configuration
            var selectConfig = ParseSelectConfiguration(operation.RawScript);

            Console.WriteLine($"    Configuration:");
            Console.WriteLine($"      Skip Duplicate Map Inputs: {selectConfig.SkipDuplicateMapInputs}");
            Console.WriteLine($"      Skip Duplicate Map Outputs: {selectConfig.SkipDuplicateMapOutputs}");
            Console.WriteLine($"      Column Mappings: {selectConfig.ColumnMappings.Count}");

            // Display column mappings
            if (selectConfig.ColumnMappings.Count > 0)
            {
                Console.WriteLine($"    Column Mappings:");
                foreach (var (outputName, sourceName) in selectConfig.ColumnMappings)
                {
                    if (outputName == sourceName)
                    {
                        Console.WriteLine($"      {outputName}");
                    }
                    else
                    {
                        Console.WriteLine($"      {outputName} = {sourceName}");
                    }
                }
            }
            else
            {
                Console.WriteLine($"    No explicit mappings - passing through all columns");
            }

            var result = new List<Dictionary<string, object>>();

            // Apply select transformation
            foreach (var row in input)
            {
                var newRow = ApplySelectMapping(row, selectConfig);
                result.Add(newRow);
            }

            // Summary
            Console.WriteLine($"    Result Summary:");
            Console.WriteLine($"      Output Rows: {result.Count}");
            if (result.Count > 0)
            {
                Console.WriteLine($"      Output Columns: {result[0].Count}");
                Console.WriteLine($"      Column Names: {string.Join(", ", result[0].Keys)}");
            }

            return result;
        }

        /// <summary>
        /// Parses select configuration from script text.
        /// </summary>
        private static SelectConfiguration ParseSelectConfiguration(string scriptText)
        {
            var config = new SelectConfiguration();

            // Parse skipDuplicateMapInputs
            var skipInputsMatch = Regex.Match(scriptText, @"skipDuplicateMapInputs:\s*(true|false)", RegexOptions.IgnoreCase);
            if (skipInputsMatch.Success)
            {
                config.SkipDuplicateMapInputs = bool.Parse(skipInputsMatch.Groups[1].Value);
            }

            // Parse skipDuplicateMapOutputs
            var skipOutputsMatch = Regex.Match(scriptText, @"skipDuplicateMapOutputs:\s*(true|false)", RegexOptions.IgnoreCase);
            if (skipOutputsMatch.Success)
            {
                config.SkipDuplicateMapOutputs = bool.Parse(skipOutputsMatch.Groups[1].Value);
            }

            // Parse mapColumn block
            var mapColumnMatch = Regex.Match(scriptText, @"mapColumn\((.*?)\)", RegexOptions.Singleline);
            if (mapColumnMatch.Success)
            {
                var mapColumnBlock = mapColumnMatch.Groups[1].Value;
                config.ColumnMappings = ParseColumnMappings(mapColumnBlock);
            }

            return config;
        }

        /// <summary>
        /// Parses column mappings from mapColumn block.
        /// Supports: "Column1", "NewName = OldName", "each(match(...))"
        /// </summary>
        private static List<(string outputName, string sourceName)> ParseColumnMappings(string mapColumnBlock)
        {
            var mappings = new List<(string, string)>();

            // Split by comma, but be careful with nested parentheses
            var lines = SplitMapColumnEntries(mapColumnBlock);

            foreach (var line in lines)
            {
                var trimmed = line.Trim();

                if (string.IsNullOrWhiteSpace(trimmed))
                    continue;

                // Handle "each(match(...))" pattern - pattern-based column selection
                if (trimmed.StartsWith("each(", StringComparison.OrdinalIgnoreCase))
                {
                    // For now, treat as pass-through (advanced pattern matching not implemented)
                    continue;
                }

                // Handle column renaming: "NewName = OldName"
                var renameMatch = Regex.Match(trimmed, @"^(\w+)\s*=\s*(\w+)$");
                if (renameMatch.Success)
                {
                    var outputName = renameMatch.Groups[1].Value.Trim();
                    var sourceName = renameMatch.Groups[2].Value.Trim();
                    mappings.Add((outputName, sourceName));
                    continue;
                }

                // Handle simple column selection: "ColumnName"
                var simpleMatch = Regex.Match(trimmed, @"^(\w+)$");
                if (simpleMatch.Success)
                {
                    var columnName = simpleMatch.Groups[1].Value.Trim();
                    mappings.Add((columnName, columnName)); // Same name for input and output
                    continue;
                }
            }

            return mappings;
        }

        /// <summary>
        /// Splits mapColumn entries by comma, respecting nested parentheses.
        /// </summary>
        private static List<string> SplitMapColumnEntries(string mapColumnBlock)
        {
            var entries = new List<string>();
            var currentEntry = new System.Text.StringBuilder();
            int parenthesesDepth = 0;

            foreach (char c in mapColumnBlock)
            {
                if (c == '(')
                {
                    parenthesesDepth++;
                    currentEntry.Append(c);
                }
                else if (c == ')')
                {
                    parenthesesDepth--;
                    currentEntry.Append(c);
                }
                else if (c == ',' && parenthesesDepth == 0)
                {
                    // This comma is a separator, not part of a nested expression
                    entries.Add(currentEntry.ToString());
                    currentEntry.Clear();
                }
                else
                {
                    currentEntry.Append(c);
                }
            }

            // Add the last entry
            if (currentEntry.Length > 0)
            {
                entries.Add(currentEntry.ToString());
            }

            return entries;
        }

        /// <summary>
        /// Applies select mapping to a single row.
        /// </summary>
        private static Dictionary<string, object> ApplySelectMapping(
            Dictionary<string, object> sourceRow,
            SelectConfiguration config)
        {
            var outputRow = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            // If no mappings specified, pass through all columns
            if (config.ColumnMappings.Count == 0)
            {
                return new Dictionary<string, object>(sourceRow);
            }

            // Apply mappings
            foreach (var (outputName, sourceName) in config.ColumnMappings)
            {
                if (sourceRow.ContainsKey(sourceName))
                {
                    // Check for duplicate output names if skipDuplicateMapOutputs is true
                    if (config.SkipDuplicateMapOutputs && outputRow.ContainsKey(outputName))
                    {
                        continue; // Skip duplicate
                    }

                    outputRow[outputName] = sourceRow[sourceName];
                }
                else
                {
                    // Source column not found - set to null or skip based on config
                    if (!config.SkipDuplicateMapInputs)
                    {
                        outputRow[outputName] = null!;
                    }
                }
            }

            return outputRow;
        }

        /// <summary>
        /// Gets a summary of columns that will be selected.
        /// </summary>
        public static SelectTransformationSummary GetTransformationSummary(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            var summary = new SelectTransformationSummary
            {
                InputStreamName = operation.InputStreams.FirstOrDefault() ?? "Unknown",
                OutputStreamName = operation.OutputName
            };

            var config = ParseSelectConfiguration(operation.RawScript);
            summary.ColumnMappings = config.ColumnMappings
                .Select(m => new ColumnMapping { OutputName = m.outputName, SourceName = m.sourceName })
                .ToList();

            if (dataStreams.ContainsKey(summary.InputStreamName))
            {
                var inputData = dataStreams[summary.InputStreamName];
                summary.InputRowCount = inputData.Count;

                if (inputData.Count > 0)
                {
                    summary.AvailableInputColumns = inputData[0].Keys.ToList();
                }
            }

            return summary;
        }
    }

    /// <summary>
    /// Configuration for select transformation.
    /// </summary>
    internal class SelectConfiguration
    {
        public List<(string outputName, string sourceName)> ColumnMappings { get; set; } = new();
        public bool SkipDuplicateMapInputs { get; set; } = false;
        public bool SkipDuplicateMapOutputs { get; set; } = false;
    }

    /// <summary>
    /// Summary information about a select transformation.
    /// </summary>
    public class SelectTransformationSummary
    {
        public string InputStreamName { get; set; } = "";
        public string OutputStreamName { get; set; } = "";
        public int InputRowCount { get; set; }
        public List<string> AvailableInputColumns { get; set; } = new();
        public List<ColumnMapping> ColumnMappings { get; set; } = new();
    }

    /// <summary>
    /// Represents a column mapping.
    /// </summary>
    public class ColumnMapping
    {
        public string OutputName { get; set; } = "";
        public string SourceName { get; set; } = "";
    }
}