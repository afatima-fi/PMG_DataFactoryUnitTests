using System.Text.Json;
using System.Text.RegularExpressions;
using UnitTestsUsingAZDFTestFrameWrk.DataFlowTransformationClasses;

namespace UnitTestsUsingAZDFTestFrameWrk.Helpers
{
    /// <summary>
    /// Simulates Azure Data Factory Data Flow execution for testing purposes.
    /// Parses and executes the Data Flow DSL script.
    /// </summary>
    internal static class DataFlowSimulator
    {
        /// <summary>
        /// Simulates data flow execution with mock data.
        /// </summary>
        public static DataFlowExecutionResult SimulateDataFlow(
           JsonElement dataFlowDefinition,
           List<Dictionary<string, object>> sourceData)
        {
            var result = new DataFlowExecutionResult
            {
                Success = true,
                StartTime = DateTime.UtcNow
            };

            try
            {
                if (!dataFlowDefinition.TryGetProperty("name", out var nameElement))
                {
                    throw new InvalidOperationException("Data flow must have a name");
                }

                result.DataFlowName = nameElement.GetString() ?? "Unknown";
                result.InputRowCount = sourceData.Count;

                // Parse and execute the script
                result.TransformedData = SimulateTransformations(dataFlowDefinition, sourceData);
                result.OutputRowCount = result.TransformedData.Count;

                var processingTimeMs = Math.Max(100, sourceData.Count * 2);
                Thread.Sleep(processingTimeMs);

                result.EndTime = DateTime.UtcNow;
                result.Duration = result.EndTime - result.StartTime;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.EndTime = DateTime.UtcNow;
                result.Duration = result.EndTime - result.StartTime;

                Console.WriteLine($"ERROR: {ex.Message}");
                Console.WriteLine($"Stack: {ex.StackTrace}");
            }

            return result;
        }

        /// <summary>
        /// Parses Data Flow script DSL into operations.
        /// </summary>
        private static DataFlowScript ParseDataFlowScript(JsonElement scriptLines)
        {
            var script = new DataFlowScript();
            var currentOperation = new System.Text.StringBuilder();

            foreach (var line in scriptLines.EnumerateArray())
            {
                var lineText = line.GetString() ?? "";

                // Skip parameters section
                if (lineText.Trim().StartsWith("parameters{") || lineText.Trim() == "}")
                {
                    if (lineText.Trim() == "}" && currentOperation.Length > 0)
                    {
                        currentOperation.Clear();
                    }
                    continue;
                }

                currentOperation.AppendLine(lineText);

                // Operation ends with ~>
                if (lineText.Contains("~>"))
                {
                    var op = ParseOperation(currentOperation.ToString());
                    if (op != null)
                    {
                        script.Operations.Add(op);
                    }
                    currentOperation.Clear();
                }
            }
            return script;
        }

        /// <summary>
        /// Parses a single operation from script text.
        /// </summary>
        /// <summary>
        /// Parses a single operation from script text.
        /// </summary>
        private static DataFlowOperation? ParseOperation(string operationText)
        {
            try
            {
                var op = new DataFlowOperation { RawScript = operationText };

                // Extract output name (after ~>)
                var outputMatch = Regex.Match(operationText, @"~>\s*(\w+)");
                if (outputMatch.Success)
                {
                    op.OutputName = outputMatch.Groups[1].Value;
                }

                // Extract input stream (before the operation keyword)
                // UPDATE: Add unpivot to the pattern
                var inputMatch = Regex.Match(operationText,
                    @"^(\w+)\s+(aggregate|derive|select|filter|sink|unpivot)\(");
                if (inputMatch.Success)
                {
                    op.InputStreams.Add(inputMatch.Groups[1].Value);
                }

                // Determine operation type and parse specific details
                if (operationText.Contains("source("))
                {
                    op.Type = "source";
                }
                else if (operationText.Contains(" aggregate("))
                {
                    op.Type = "aggregate";
                    ParseAggregateOperation(operationText, op);
                }
                else if (operationText.Contains(" derive("))
                {
                    op.Type = "derive";
                }
                else if (operationText.Contains(" filter("))
                {
                    op.Type = "filter";
                }
                else if (operationText.Contains(" select("))
                {
                    op.Type = "select";
                }
                else if (operationText.Contains(" join("))
                {
                    op.Type = "join";
                    ParseJoinOperation(operationText, op);
                }
                else if (operationText.Contains(" union("))
                {
                    op.Type = "union";
                    ParseUnionOperation(operationText, op);
                }
                else if (operationText.Contains(" unpivot("))  // ADD THIS
                {
                    op.Type = "unpivot";
                    ParseUnpivotOperation(operationText, op);  // ADD PARSING METHOD
                }
                else if (operationText.Contains(" sink("))
                {
                    op.Type = "sink";
                }

                return op;
            }
            catch
            {
                return null;
            }
        }
        /// <summary>
        /// Parses unpivot operation details.
        /// </summary>
        private static void ParseUnpivotOperation(string operationText, DataFlowOperation op)
        {
            // Extract input stream name (before unpivot keyword)
            // Pattern: "selectPFPPivot unpivot(...) ~> unpivotPFP"
            var inputMatch = Regex.Match(operationText, @"^(\w+)\s+unpivot\(");
            if (inputMatch.Success)
            {
                var inputStream = inputMatch.Groups[1].Value;
                if (!op.InputStreams.Contains(inputStream))
                {
                    op.InputStreams.Add(inputStream);
                }
                Console.WriteLine($"  Parsed unpivot input: {inputStream}");
            }
        }

        /// <summary>
        /// Parses aggregate operation details.
        /// </summary>
        private static void ParseAggregateOperation(string operationText, DataFlowOperation op)
        {
            // Extract groupBy columns
            var groupByMatch = Regex.Match(operationText, @"groupBy\(([^)]+)\)");
            if (groupByMatch.Success)
            {
                var groupByText = groupByMatch.Groups[1].Value;
                op.AggregateGroupBy = groupByText.Split(',')
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToList();
            }
        }

        /// <summary>
        /// Parses join operation details.
        /// </summary>
        private static void ParseJoinOperation(string operationText, DataFlowOperation op)
        {
            // Extract input streams (before join keyword)
            // Format: "stream1, stream2 join("
            var inputMatch = Regex.Match(operationText, @"(\w+),\s*(\w+)\s+join\(");
            if (inputMatch.Success)
            {
                op.InputStreams.Clear(); // Remove any previous
                op.JoinLeftStream = inputMatch.Groups[1].Value;
                op.JoinRightStream = inputMatch.Groups[2].Value;
                op.InputStreams.Add(op.JoinLeftStream);
                op.InputStreams.Add(op.JoinRightStream);

                Console.WriteLine($"  Parsed join inputs: {op.JoinLeftStream} + {op.JoinRightStream}");
            }

            // Extract join condition
            // Format: "stream1@column1 == stream2@column2"
            var conditionMatch = Regex.Match(operationText, @"(\w+)@(\w+)\s*==\s*(\w+)@(\w+)");
            if (conditionMatch.Success)
            {
                op.JoinLeftColumn = conditionMatch.Groups[2].Value;
                op.JoinRightColumn = conditionMatch.Groups[4].Value;

                Console.WriteLine($"  Parsed join condition: {op.JoinLeftColumn} == {op.JoinRightColumn}");
            }

            // Extract join type
            var joinTypeMatch = Regex.Match(operationText, @"joinType:\s*'(\w+)'");
            if (joinTypeMatch.Success)
            {
                op.JoinType = joinTypeMatch.Groups[1].Value.ToLower();
                Console.WriteLine($"  Parsed join type: {op.JoinType}");
            }
        }

        /// <summary>
        /// Parses union operation details.
        /// </summary>
        private static void ParseUnionOperation(string operationText, DataFlowOperation op)
        {
            // Extract all input streams (before union keyword)
            // Format: "stream1, stream2, stream3, stream4 union("
            var inputMatch = Regex.Match(operationText, @"^([\w,\s]+)\s+union\(");
            if (inputMatch.Success)
            {
                op.InputStreams.Clear();
                var streams = inputMatch.Groups[1].Value.Split(',')
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToList();
                op.InputStreams.AddRange(streams);

                Console.WriteLine($"  Parsed union inputs: {string.Join(", ", streams)}");
            }
        }

        /// <summary>
        /// Simulates a join operation from parsed script.
        /// </summary>
        private static List<Dictionary<string, object>> SimulateJoinFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            return JoinTransformation.JoinFromScript(dataStreams, operation);
        }

        /// <summary>
        /// Simulates an aggregate transformation from parsed script.
        /// </summary>
        private static List<Dictionary<string, object>> SimulateAggregateFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            return AggregateTransformation.AggregateFromScript(dataStreams, operation);
        }

        private static List<Dictionary<string, object>> SimulateDeriveFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            return DeriveTransformation.DeriveFromScript(dataStreams, operation);
        }

        private static List<Dictionary<string, object>> SimulateSelectFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            return dataStreams[operation.InputStreams.FirstOrDefault() ?? ""] ?? new();
        }

        private static List<Dictionary<string, object>> SimulateUnionFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            return UnionTransformation.UnionFromScript(dataStreams, operation);
        }

        private static List<Dictionary<string, object>> SimulateUnpivotFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            return UnpivotTransformation.UnpivotFromScript(dataStreams, operation);
        }

        /// <summary>
        /// Simulates a filter transformation from parsed script.
        /// </summary>
        private static List<Dictionary<string, object>> SimulateFilterFromScript(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            return FilterTransformation.FilterFromScript(dataStreams, operation);
        }

        private static List<Dictionary<string, object>> SimulateTransformations(
            JsonElement dataFlowDefinition,
            List<Dictionary<string, object>> sourceData)
        {
            // Get script lines
            if (!dataFlowDefinition.TryGetProperty("properties", out var properties) ||
                !properties.TryGetProperty("typeProperties", out var typeProperties) ||
                !typeProperties.TryGetProperty("scriptLines", out var scriptLines))
            {
                Console.WriteLine("No scriptLines found");
                return sourceData;
            }

            // Get source name dynamically from the sources array
            string? sourceName = null;
            if (typeProperties.TryGetProperty("sources", out var sources) &&
                sources.GetArrayLength() > 0)
            {
                var firstSource = sources.EnumerateArray().First();
                if (firstSource.TryGetProperty("name", out var sourceNameElement))
                {
                    sourceName = sourceNameElement.GetString();
                    Console.WriteLine($"Source name: {sourceName}");
                }
            }

            // Fallback to parsing from script if not found in sources
            if (string.IsNullOrEmpty(sourceName))
            {
                // Try to extract from script lines (source definition)
                foreach (var line in scriptLines.EnumerateArray())
                {
                    var lineText = line.GetString() ?? "";
                    // Look for pattern: "source(...) ~> SourceName"
                    var sourceMatch = System.Text.RegularExpressions.Regex.Match(lineText, @"source\([^)]+\)\s*~>\s*(\w+)");
                    if (sourceMatch.Success)
                    {
                        sourceName = sourceMatch.Groups[1].Value;
                        Console.WriteLine($"Source name extracted from script: {sourceName}");
                        break;
                    }
                }
            }

            // Final fallback - use generic name
            if (string.IsNullOrEmpty(sourceName))
            {
                sourceName = "source";
                Console.WriteLine($"Using default source name: {sourceName}");
            }

            // Parse script
            var script = ParseDataFlowScript(scriptLines);

            Console.WriteLine($"\n=== EXECUTING DATA FLOW SCRIPT ===");
            Console.WriteLine($"Total operations: {script?.Operations?.Count}");

            // Data streams dictionary
            var dataStreams = new Dictionary<string, List<Dictionary<string, object>>>(StringComparer.OrdinalIgnoreCase)
            {
                [sourceName] = new List<Dictionary<string, object>>(sourceData)
            };

            // Execute each operation
            if (script?.Operations != null)
            {
                foreach (var operation in script.Operations)
                {
                    Console.WriteLine($"\n{operation.Type.ToUpper()}: {operation.OutputName}");

                    try
                    {
                        var result = operation.Type switch
                        {
                            "aggregate" => SimulateAggregateFromScript(dataStreams, operation),
                            "derive" => SimulateDeriveFromScript(dataStreams, operation),
                            "filter" => SimulateFilterFromScript(dataStreams, operation),
                            "select" => SimulateSelectFromScript(dataStreams, operation),
                            "join" => SimulateJoinFromScript(dataStreams, operation),
                            "union" => SimulateUnionFromScript(dataStreams, operation),
                            "unpivot" => SimulateUnpivotFromScript(dataStreams, operation),
                            "sink" => dataStreams.Values.LastOrDefault() ?? new(),
                            "source" => sourceData,
                            _ => dataStreams.Values.LastOrDefault() ?? new()
                        };

                        if (!string.IsNullOrEmpty(operation.OutputName) && operation.Type != "sink")
                        {
                            dataStreams[operation.OutputName] = result;
                            Console.WriteLine($"  Output: {result.Count} rows");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"  ERROR: {ex.Message}");
                    }
                }
            }

            return dataStreams.Values.LastOrDefault() ?? sourceData;
        }
    }

    /// <summary>
    /// Represents the result of a data flow execution simulation.
    /// Contains execution metrics, status, and transformed data.
    /// </summary>
    internal class DataFlowExecutionResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the data flow execution was successful.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the name of the data flow that was executed.
        /// </summary>
        public string? DataFlowName { get; set; }

        /// <summary>
        /// Gets or sets the number of input rows provided to the data flow.
        /// </summary>
        public int InputRowCount { get; set; }

        /// <summary>
        /// Gets or sets the number of output rows produced by the data flow.
        /// </summary>
        public int OutputRowCount { get; set; }

        /// <summary>
        /// Gets or sets the transformed data output from the data flow.
        /// </summary>
        public List<Dictionary<string, object>> TransformedData { get; set; } = new();

        /// <summary>
        /// Gets or sets the start time of the data flow execution.
        /// </summary>
        public DateTime StartTime { get; set; }

        /// <summary>
        /// Gets or sets the end time of the data flow execution.
        /// </summary>
        public DateTime EndTime { get; set; }

        /// <summary>
        /// Gets or sets the total duration of the data flow execution.
        /// </summary>
        public TimeSpan Duration { get; set; }

        /// <summary>
        /// Gets or sets the error message if the execution failed.
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets additional metadata about the execution.
        /// </summary>
        public Dictionary<string, object>? Metadata { get; set; }
    }
}
// Helper classes
internal class DataFlowScript
{
    public List<DataFlowOperation> Operations { get; set; } = new();
}

//internal class DataFlowOperation
//{
//    public string Type { get; set; } = "";
//    public string OutputName { get; set; } = "";
//    public string RawScript { get; set; } = "";
//    public List<string> InputStreams { get; set; } = new();

//    // Join-specific
//    public string? JoinLeftStream { get; set; }
//    public string? JoinRightStream { get; set; }
//    public string? JoinLeftColumn { get; set; }
//    public string? JoinRightColumn { get; set; }
//    public string? JoinType { get; set; }

//    // Aggregate-specific
//    public List<string>? AggregateGroupBy { get; set; }
//}