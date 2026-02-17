using System.Text.RegularExpressions;

namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTransformationClasses
    {
        /// <summary>
        /// Simulates Azure Data Factory unpivot transformations.
        /// Converts columns into rows (normalizes wide data into tall format).
        /// </summary>
        internal static class UnpivotTransformation
        {
        /// <summary>
        /// Simulates an unpivot transformation from parsed script.
        /// Example script: "selectPFPPivot unpivot(output(PropertyCode as string, ElementCode as string),
        ///     ungroupBy(RecordType, GroupPortfolioCode, {EffectiveDate }),
        ///     lateral: true, ignoreNullPivots: false) ~> unpivotPFP"
        /// </summary>
        /// <param name="dataStreams">Dictionary of all available data streams by name.</param>
        /// <param name="operation">The parsed unpivot operation.</param>
        /// <returns>Unpivoted dataset with columns converted to rows.</returns>
        public static List<Dictionary<string, object>> UnpivotFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            Console.WriteLine($"  Unpivot Transformation:");

            // Enhanced error handling
            var inputStreamName = operation.InputStreams.FirstOrDefault();

            if (string.IsNullOrEmpty(inputStreamName))
            {
                Console.WriteLine($"  ERROR: No input stream specified in operation");
                Console.WriteLine($"  Operation: {operation.OutputName}");
                Console.WriteLine($"  Raw Script: {operation.RawScript?.Substring(0, Math.Min(100, operation.RawScript?.Length ?? 0))}...");

                // Try to extract from raw script as fallback
                var fallbackMatch = Regex.Match(operation.RawScript ?? "", @"^(\w+)\s+unpivot\(");
                if (fallbackMatch.Success)
                {
                    inputStreamName = fallbackMatch.Groups[1].Value;
                    Console.WriteLine($"  Recovered input stream from script: {inputStreamName}");
                }
                else
                {
                    Console.WriteLine($"  Available streams: {string.Join(", ", dataStreams.Keys)}");
                    return new List<Dictionary<string, object>>();
                }
            }

            if (!dataStreams.ContainsKey(inputStreamName))
            {
                Console.WriteLine($"  ERROR: Input stream '{inputStreamName}' not found");
                Console.WriteLine($"  Available streams: {string.Join(", ", dataStreams.Keys)}");
                return new List<Dictionary<string, object>>();
            }

            var input = dataStreams[inputStreamName];
            Console.WriteLine($"    Input Stream: {inputStreamName}");
            Console.WriteLine($"    Input Rows: {input.Count}");

            if (input.Count == 0)
            {
                Console.WriteLine($"    WARNING: Input stream is empty");
                return new List<Dictionary<string, object>>();
            }

            // Parse unpivot configuration
            var config = ParseUnpivotConfiguration(operation.RawScript);

            Console.WriteLine($"    Configuration:");
            Console.WriteLine($"      Key Columns: {string.Join(", ", config.KeyColumns)}");
            Console.WriteLine($"      Attribute Column: {config.AttributeColumn}");
            Console.WriteLine($"      Value Column: {config.ValueColumn}");
            Console.WriteLine($"      Ignore Null Pivots: {config.IgnoreNullPivots}");

            // Determine columns to unpivot from first row
            var firstRow = input[0];
            var columnsToUnpivot = config.ColumnsToUnpivot ??
                firstRow.Keys.Where(k => !config.KeyColumns.Contains(k, StringComparer.OrdinalIgnoreCase)).ToList();

            Console.WriteLine($"      Columns to Unpivot: {string.Join(", ", columnsToUnpivot)}");

            var result = new List<Dictionary<string, object>>();

            foreach (var row in input)
            {
                // Get the key column values (these stay the same for all unpivoted rows)
                var keyValues = new Dictionary<string, object>();
                foreach (var keyColumn in config.KeyColumns)
                {
                    if (row.ContainsKey(keyColumn))
                    {
                        keyValues[keyColumn] = row[keyColumn];
                    }
                }

                // Create a row for each unpivoted column
                foreach (var columnName in columnsToUnpivot)
                {
                    if (!row.ContainsKey(columnName))
                        continue;

                    var value = row[columnName];

                    // Skip nulls if configured
                    if (config.IgnoreNullPivots && value == null)
                        continue;

                    // Create new unpivoted row
                    var unpivotedRow = new Dictionary<string, object>(keyValues);
                    unpivotedRow[config.AttributeColumn] = columnName;
                    unpivotedRow[config.ValueColumn] = value ?? DBNull.Value;

                    result.Add(unpivotedRow);
                }
            }

            Console.WriteLine($"    Result:");
            Console.WriteLine($"      Output Rows: {result.Count}");
            Console.WriteLine($"      Expansion Factor: {(input.Count > 0 ? (double)result.Count / input.Count : 0):F2}x");

            // Show sample output
            if (result.Count > 0)
            {
                Console.WriteLine($"    Sample Output (First Row):");
                var sampleRow = result[0];
                foreach (var kvp in sampleRow)
                {
                    var displayValue = kvp.Value == null || kvp.Value is DBNull ? "NULL" :
                                      kvp.Value is string ? $"\"{kvp.Value}\"" :
                                      kvp.Value.ToString();
                    Console.WriteLine($"      {kvp.Key} = {displayValue}");
                }
            }

            return result;
        }

        /// <summary>
        /// Validates unpivot configuration before execution.
        /// </summary>
        public static List<string> ValidateUnpivotConfiguration(
            UnpivotConfiguration config,
            Dictionary<string, object> sampleRow)
        {
            var errors = new List<string>();

            // Check key columns exist
            foreach (var keyColumn in config.KeyColumns)
            {
                if (!sampleRow.ContainsKey(keyColumn))
                {
                    errors.Add($"Key column '{keyColumn}' not found in input data");
                }
            }

            // Check we have columns to unpivot
            var columnsToUnpivot = sampleRow.Keys
                .Where(k => !config.KeyColumns.Contains(k, StringComparer.OrdinalIgnoreCase))
                .ToList();

            if (columnsToUnpivot.Count == 0)
            {
                errors.Add("No columns available to unpivot (all columns are key columns)");
            }

            // Check for column name conflicts
            if (sampleRow.ContainsKey(config.AttributeColumn))
            {
                errors.Add($"Attribute column '{config.AttributeColumn}' conflicts with existing column");
            }

            if (sampleRow.ContainsKey(config.ValueColumn))
            {
                errors.Add($"Value column '{config.ValueColumn}' conflicts with existing column");
            }

            return errors;
        }
        /// <summary>
        /// Parses unpivot configuration from script text.
        /// </summary>
        private static UnpivotConfiguration ParseUnpivotConfiguration(string scriptText)
            {
                var config = new UnpivotConfiguration();

                // Extract output columns: "output(PropertyCode as string, ElementCode as string)"
                var outputMatch = Regex.Match(scriptText, @"output\(\s*(\w+)\s+as\s+\w+\s*,\s*(\w+)\s+as\s+\w+\s*\)");
                if (outputMatch.Success)
                {
                    config.AttributeColumn = outputMatch.Groups[1].Value;
                    config.ValueColumn = outputMatch.Groups[2].Value;
                }
                else
                {
                    // Defaults
                    config.AttributeColumn = "Attribute";
                    config.ValueColumn = "Value";
                }

                // Extract ungroupBy columns (key columns that don't get unpivoted)
                // Pattern: "ungroupBy(RecordType, GroupPortfolioCode, {EffectiveDate })"
                var ungroupByMatch = Regex.Match(scriptText, @"ungroupBy\(([^)]+)\)");
                if (ungroupByMatch.Success)
                {
                    var ungroupByText = ungroupByMatch.Groups[1].Value;
                    config.KeyColumns = ParseColumnList(ungroupByText);
                }

                // Extract ignoreNullPivots setting
                var ignoreNullMatch = Regex.Match(scriptText, @"ignoreNullPivots:\s*(true|false)", RegexOptions.IgnoreCase);
                if (ignoreNullMatch.Success)
                {
                    config.IgnoreNullPivots = string.Equals(ignoreNullMatch.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
                }

                // Extract lateral setting (for reference, though it doesn't affect our simulation)
                var lateralMatch = Regex.Match(scriptText, @"lateral:\s*(true|false)", RegexOptions.IgnoreCase);
                if (lateralMatch.Success)
                {
                    config.Lateral = string.Equals(lateralMatch.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
                }

                return config;
            }

            /// <summary>
            /// Parses a comma-separated list of column names, handling special characters.
            /// Handles columns with curly braces like {EffectiveDate } and spaces.
            /// </summary>
            private static List<string> ParseColumnList(string columnListText)
            {
                var columns = new List<string>();

                // Split by comma and clean up each column name
                var parts = columnListText.Split(',');

                foreach (var part in parts)
                {
                    var cleaned = part.Trim()
                        .TrimStart('{')
                        .TrimEnd('}')
                        .Trim();

                    if (!string.IsNullOrEmpty(cleaned))
                    {
                        columns.Add(cleaned);
                    }
                }

                return columns;
            }

            /// <summary>
            /// Creates a preview of what the unpivot operation will produce.
            /// Useful for debugging and validation.
            /// </summary>
            public static UnpivotPreview PreviewUnpivot(
                List<Dictionary<string, object>> inputData,
                UnpivotConfiguration config,
                int maxRows = 5)
            {
                var preview = new UnpivotPreview
                {
                    InputRowCount = inputData.Count,
                    Configuration = config
                };

                if (inputData.Count == 0)
                {
                    preview.EstimatedOutputRowCount = 0;
                    return preview;
                }

                // Analyze first row to estimate output
                var firstRow = inputData[0];
                var columnsToUnpivot = config.ColumnsToUnpivot ??
                    firstRow.Keys.Where(k => !config.KeyColumns.Contains(k, StringComparer.OrdinalIgnoreCase)).ToList();

                preview.ColumnsToUnpivot = columnsToUnpivot;
                preview.EstimatedOutputRowCount = inputData.Count * columnsToUnpivot.Count;

                // Generate sample output
                foreach (var row in inputData.Take(maxRows))
                {
                    var keyValues = new Dictionary<string, object>();
                    foreach (var keyColumn in config.KeyColumns)
                    {
                        if (row.ContainsKey(keyColumn))
                        {
                            keyValues[keyColumn] = row[keyColumn];
                        }
                    }

                    foreach (var columnName in columnsToUnpivot.Take(3)) // Max 3 columns per input row
                    {
                        if (!row.ContainsKey(columnName))
                            continue;

                        var value = row[columnName];

                        if (config.IgnoreNullPivots && value == null)
                            continue;

                        var unpivotedRow = new Dictionary<string, object>(keyValues)
                        {
                            [config.AttributeColumn] = columnName,
                            [config.ValueColumn] = value ?? DBNull.Value
                        };

                        preview.SampleOutputRows.Add(unpivotedRow);
                    }
                }

                return preview;
            }
        }

        /// <summary>
        /// Configuration for unpivot transformation.
        /// </summary>
        public class UnpivotConfiguration
        {
            /// <summary>
            /// Columns that should NOT be unpivoted (key columns).
            /// These columns appear in every output row.
            /// </summary>
            public List<string> KeyColumns { get; set; } = new();

            /// <summary>
            /// Name of the column that will contain the original column names.
            /// Default: "Attribute" or "PropertyCode" in your case.
            /// </summary>
            public string AttributeColumn { get; set; } = "Attribute";

            /// <summary>
            /// Name of the column that will contain the values.
            /// Default: "Value" or "ElementCode" in your case.
            /// </summary>
            public string ValueColumn { get; set; } = "Value";

            /// <summary>
            /// Optional: Specific columns to unpivot.
            /// If null, unpivots all columns except KeyColumns.
            /// </summary>
            public List<string>? ColumnsToUnpivot { get; set; }

            /// <summary>
            /// If true, rows with null values will be excluded from output.
            /// Default: false
            /// </summary>
            public bool IgnoreNullPivots { get; set; } = false;

            /// <summary>
            /// Lateral join setting (typically true for unpivot).
            /// </summary>
            public bool Lateral { get; set; } = true;
        }

        /// <summary>
        /// Preview of unpivot transformation results.
        /// </summary>
        public class UnpivotPreview
        {
            public int InputRowCount { get; set; }
            public int EstimatedOutputRowCount { get; set; }
            public UnpivotConfiguration Configuration { get; set; } = new();
            public List<string> ColumnsToUnpivot { get; set; } = new();
            public List<Dictionary<string, object>> SampleOutputRows { get; set; } = new();
        }
    }
    

