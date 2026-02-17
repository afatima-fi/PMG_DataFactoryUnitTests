using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTransformationClasses
{
    internal static class DeriveTransformation
    {
        /// <summary>
        /// Simulates a derived column transformation from parsed script.
        /// </summary>
        internal static List<Dictionary<string, object>> DeriveFromScript(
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

            // Parse the derive expressions from the raw script
            var deriveExpressions = ParseDeriveExpressions(operation.RawScript);

            Console.WriteLine($"  Derive Transformation:");
            Console.WriteLine($"    Input Stream: {inputStreamName}");
            Console.WriteLine($"    Input Rows: {input.Count}");
            Console.WriteLine($"    Derived Columns: {deriveExpressions.Count}");
            Console.WriteLine($"    Column Definitions:");

            // Display all derive expressions
            foreach (var (columnName, expression) in deriveExpressions)
            {
                Console.WriteLine($"      {columnName} = {expression}");
            }

            if (input.Count == 0)
            {
                Console.WriteLine($"    WARNING: No input data to transform");
                return new List<Dictionary<string, object>>();
            }

            var result = new List<Dictionary<string, object>>();
            var evaluationErrors = new Dictionary<string, int>();

            foreach (var row in input)
            {
                var newRow = new Dictionary<string, object>(row);

                foreach (var (columnName, expression) in deriveExpressions)
                {
                    try
                    {
                        var value = EvaluateDeriveExpression(expression, row);
                        newRow[columnName] = value;

                        // Log first row evaluation for debugging
                        if (result.Count == 0)
                        {
                            var displayValue = value == null ? "NULL" : 
                                              value is string ? $"\"{value}\"" : 
                                              value.ToString();
                            Console.WriteLine($"      ✓ {columnName} = {displayValue}");
                        }
                    }
                    catch (Exception ex)
                    {
                        // Track errors
                        if (!evaluationErrors.ContainsKey(columnName))
                        {
                            evaluationErrors[columnName] = 0;
                        }
                        evaluationErrors[columnName]++;

                        // Log error for first occurrence
                        if (evaluationErrors[columnName] == 1)
                        {
                            Console.WriteLine($"      ✗ {columnName}: {ex.Message}");
                        }

                        // Keep original value or set to null
                        if (!newRow.ContainsKey(columnName))
                        {
                            newRow[columnName] = null!;
                        }
                    }
                }

                result.Add(newRow);
            }

            // Summary
            Console.WriteLine($"    Result Summary:");
            Console.WriteLine($"      Output Rows: {result.Count}");
            Console.WriteLine($"      Successful Columns: {deriveExpressions.Count - evaluationErrors.Count}");
            
            if (evaluationErrors.Count > 0)
            {
                Console.WriteLine($"      Columns with Errors: {evaluationErrors.Count}");
                foreach (var (column, errorCount) in evaluationErrors)
                {
                    Console.WriteLine($"        - {column}: {errorCount} error(s)");
                }
            }

            // Display sample output (first row)
            if (result.Count > 0)
            {
                Console.WriteLine($"    Sample Output (First Row):");
                var sampleRow = result[0];
                var newColumns = deriveExpressions.Select(e => e.columnName).ToHashSet();
                
                foreach (var kvp in sampleRow)
                {
                    var marker = newColumns.Contains(kvp.Key) ? "[NEW]" : "     ";
                    var displayValue = kvp.Value == null ? "NULL" : 
                                      kvp.Value is string ? $"\"{kvp.Value}\"" : 
                                      kvp.Value.ToString();
                    Console.WriteLine($"      {marker} {kvp.Key} = {displayValue}");
                }
            }

            return result;
        }

        /// <summary>
        /// Parses derived column expressions from script text.
        /// Format: "columnName = expression,"
        /// </summary>
        private static List<(string columnName, string expression)> ParseDeriveExpressions(string scriptText)
        {
            var expressions = new List<(string, string)>();

            // Find the derive(...) block
            var deriveMatch = Regex.Match(scriptText, @"derive\((.*?)\)\s*~>", RegexOptions.Singleline);
            if (!deriveMatch.Success)
            {
                return expressions;
            }

            var deriveBlock = deriveMatch.Groups[1].Value;

            // Split by lines and parse each column assignment
            var lines = deriveBlock.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines)
            {
                var trimmed = line.Trim().TrimEnd(',');

                if (string.IsNullOrWhiteSpace(trimmed))
                    continue;

                // Match pattern: "columnName = expression"
                var assignMatch = Regex.Match(trimmed, @"^([^=]+?)\s*=\s*(.+)$");
                if (assignMatch.Success)
                {
                    var columnName = assignMatch.Groups[1].Value.Trim();
                    var expression = assignMatch.Groups[2].Value.Trim();

                    expressions.Add((columnName, expression));
                }
            }

            return expressions;
        }

        /// <summary>
        /// Evaluates a derive expression based on the current row.
        /// Supports ADF expression language (simplified).
        /// </summary>
        private static object EvaluateDeriveExpression(string expression, Dictionary<string, object> row)
        {
            // Handle string literals
            if (expression.StartsWith("'") && expression.EndsWith("'"))
            {
                return expression.Trim('\'');
            }

            if (expression.StartsWith("\"") && expression.EndsWith("\""))
            {
                return expression.Trim('"');
            }

            // Handle column references (simple case)
            if (row.ContainsKey(expression))
            {
                return row[expression];
            }

            // Handle toString(date, format) function
            var toStringMatch = Regex.Match(expression, @"toString\(([^,]+),\s*'([^']+)'\)");
            if (toStringMatch.Success)
            {
                var dateColumn = toStringMatch.Groups[1].Value.Trim();
                var format = toStringMatch.Groups[2].Value;

                if (row.ContainsKey(dateColumn) && row[dateColumn] is DateTime dateValue)
                {
                    // Convert ADF format to C# format
                    var csharpFormat = format.Replace("yyyy", "yyyy")
                                             .Replace("MM", "MM")
                                             .Replace("dd", "dd");
                    return dateValue.ToString(csharpFormat);
                }
            }

            // Handle iif(condition, trueValue, falseValue)
            var iifMatch = Regex.Match(expression, @"iif\(([^,]+)==([^,]+),\s*([^,]+),\s*(.+)\)");
            if (iifMatch.Success)
            {
                var leftOperand = iifMatch.Groups[1].Value.Trim();
                var rightOperand = iifMatch.Groups[2].Value.Trim();
                var trueValue = iifMatch.Groups[3].Value.Trim();
                var falseValue = iifMatch.Groups[4].Value.Trim();

                // Evaluate condition
                var leftVal = row.ContainsKey(leftOperand) ? row[leftOperand] : null;
                var rightVal = row.ContainsKey(rightOperand) ? row[rightOperand] : null;

                bool condition = leftVal?.ToString() == rightVal?.ToString();

                // Return appropriate value
                return condition ?
                    EvaluateDeriveExpression(trueValue, row) :
                    EvaluateDeriveExpression(falseValue, row);
            }

            // Handle unfold() for replication
            if (expression.Contains("unfold("))
            {
                var unfoldMatch = Regex.Match(expression, @"unfold\(\[(.*?)\]\)");
                if (unfoldMatch.Success)
                {
                    var items = unfoldMatch.Groups[1].Value
                        .Split(',')
                        .Select(s => s.Trim().Trim('"'))
                        .ToArray();

                    // For replication, we need special handling
                    // This is a placeholder - actual implementation would need row replication
                    return items.FirstOrDefault() ?? "";
                }
            }

            // Handle split() function
            var splitMatch = Regex.Match(expression, @"split\(([^,]+),\s*'([^']+)'\)\[(\d+)\]");
            if (splitMatch.Success)
            {
                var sourceColumn = splitMatch.Groups[1].Value.Trim();
                var delimiter = splitMatch.Groups[2].Value;
                var index = int.Parse(splitMatch.Groups[3].Value);

                if (row.ContainsKey(sourceColumn) && row[sourceColumn] != null)
                {
                    var parts = row[sourceColumn].ToString()!.Split(delimiter);
                    if (index > 0 && index <= parts.Length)
                    {
                        return parts[index - 1]; // ADF uses 1-based indexing
                    }
                }
            }

            // Handle first() and min() aggregate functions (just return column value)
            var funcMatch = Regex.Match(expression, @"(first|min)\(([^)]+)\)");
            if (funcMatch.Success)
            {
                var columnName = funcMatch.Groups[2].Value.Trim();
                if (row.ContainsKey(columnName))
                {
                    return row[columnName];
                }
            }

            // Default: return the expression as a literal string
            return expression;
        }

        /// <summary>
        /// Gets a summary of the derive transformation for reporting.
        /// </summary>
        public static DeriveTransformationSummary GetTransformationSummary(
            Dictionary<string, List<Dictionary<string, object>>> dataStreams,
            DataFlowOperation operation)
        {
            var summary = new DeriveTransformationSummary
            {
                InputStreamName = operation.InputStreams.FirstOrDefault() ?? "Unknown",
                OutputStreamName = operation.OutputName
            };

            if (dataStreams.ContainsKey(summary.InputStreamName))
            {
                summary.InputRowCount = dataStreams[summary.InputStreamName].Count;
            }

            var expressions = ParseDeriveExpressions(operation.RawScript);
            summary.DerivedColumns = expressions.Select(e => new DerivedColumnInfo
            {
                ColumnName = e.columnName,
                Expression = e.expression
            }).ToList();

            return summary;
        }
    }

    /// <summary>
    /// Summary information about a derive transformation.
    /// </summary>
    public class DeriveTransformationSummary
    {
        public string InputStreamName { get; set; } = "";
        public string OutputStreamName { get; set; } = "";
        public int InputRowCount { get; set; }
        public List<DerivedColumnInfo> DerivedColumns { get; set; } = new();
    }

    /// <summary>
    /// Information about a single derived column.
    /// </summary>
    public class DerivedColumnInfo
    {
        public string ColumnName { get; set; } = "";
        public string Expression { get; set; } = "";
    }
}
