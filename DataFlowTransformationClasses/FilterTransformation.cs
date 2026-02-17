using System.Text.RegularExpressions;

namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTransformationClasses
{
    /// <summary>
    /// Simulates Azure Data Factory filter transformations.
    /// Applies row-level filtering based on expressions.
    /// </summary>
    internal static class FilterTransformation
    {
        /// <summary>
        /// Simulates a filter transformation from parsed script.
        /// Example script: "vAllEGroupAccountRelationship filter(IsActive == true() && MinimumBalance > 100000) ~> FilterActiveGroups"
        /// </summary>
        /// <param name="dataStreams">Dictionary of all available data streams by name.</param>
        /// <param name="operation">The parsed filter operation.</param>
        /// <returns>Filtered dataset containing only rows matching the filter criteria.</returns>
        public static List<Dictionary<string, object>> FilterFromScript(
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

            // Parse the filter expression
            var filterExpression = ParseFilterExpression(operation.RawScript);

            Console.WriteLine($"  Filter Configuration:");
            Console.WriteLine($"    Expression: {filterExpression}");
            Console.WriteLine($"    Input Rows: {input.Count}");

            var result = new List<Dictionary<string, object>>();
            int filteredCount = 0;

            foreach (var row in input)
            {
                try
                {
                    if (EvaluateFilterExpression(filterExpression, row))
                    {
                        result.Add(new Dictionary<string, object>(row));
                    }
                    else
                    {
                        filteredCount++;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"    WARNING: Failed to evaluate filter for row: {ex.Message}");
                    // On error, exclude the row (conservative approach)
                    filteredCount++;
                }
            }

            Console.WriteLine($"    Output Rows: {result.Count}");
            Console.WriteLine($"    Filtered Out: {filteredCount}");
            Console.WriteLine($"    Pass Rate: {(input.Count > 0 ? (double)result.Count / input.Count * 100 : 0):F1}%");

            return result;
        }

        /// <summary>
        /// Parses the filter expression from script text.
        /// Extracts the condition between filter( and ) ~>
        /// </summary>
        private static string ParseFilterExpression(string scriptText)
        {
            // Pattern: "filter(expression) ~>"
            var filterMatch = Regex.Match(scriptText, @"filter\((.*?)\)\s*~>", RegexOptions.Singleline);

            if (filterMatch.Success)
            {
                return filterMatch.Groups[1].Value.Trim();
            }

            return "";
        }

        /// <summary>
        /// Evaluates a filter expression against a data row.
        /// Supports common ADF expression patterns.
        /// </summary>
        private static bool EvaluateFilterExpression(string expression, Dictionary<string, object> row)
        {
            if (string.IsNullOrWhiteSpace(expression))
            {
                return true; // No filter = pass all
            }

            // Handle logical operators
            if (expression.Contains("&&") || expression.Contains("||"))
            {
                return EvaluateLogicalExpression(expression, row);
            }

            // Handle simple comparisons
            return EvaluateSimpleComparison(expression, row);
        }

        /// <summary>
        /// Evaluates logical expressions with && and || operators.
        /// </summary>
        private static bool EvaluateLogicalExpression(string expression, Dictionary<string, object> row)
        {
            // Handle OR first (lower precedence)
            if (expression.Contains("||"))
            {
                var orParts = SplitByOperator(expression, "||");
                foreach (var part in orParts)
                {
                    if (EvaluateFilterExpression(part.Trim(), row))
                    {
                        return true; // OR: any true = true
                    }
                }
                return false;
            }

            // Handle AND
            if (expression.Contains("&&"))
            {
                var andParts = SplitByOperator(expression, "&&");
                foreach (var part in andParts)
                {
                    if (!EvaluateFilterExpression(part.Trim(), row))
                    {
                        return false; // AND: any false = false
                    }
                }
                return true;
            }

            return EvaluateSimpleComparison(expression, row);
        }

        /// <summary>
        /// Splits expression by operator while respecting parentheses.
        /// </summary>
        private static List<string> SplitByOperator(string expression, string operatorStr)
        {
            var parts = new List<string>();
            var currentPart = new System.Text.StringBuilder();
            int parenDepth = 0;
            int i = 0;

            while (i < expression.Length)
            {
                if (expression[i] == '(')
                {
                    parenDepth++;
                    currentPart.Append(expression[i]);
                    i++;
                }
                else if (expression[i] == ')')
                {
                    parenDepth--;
                    currentPart.Append(expression[i]);
                    i++;
                }
                else if (parenDepth == 0 && i + operatorStr.Length <= expression.Length &&
                         expression.Substring(i, operatorStr.Length) == operatorStr)
                {
                    parts.Add(currentPart.ToString());
                    currentPart.Clear();
                    i += operatorStr.Length;
                }
                else
                {
                    currentPart.Append(expression[i]);
                    i++;
                }
            }

            if (currentPart.Length > 0)
            {
                parts.Add(currentPart.ToString());
            }

            return parts;
        }

        /// <summary>
        /// Evaluates simple comparison expressions.
        /// Supports: ==, !=, >, <, >=, <=, isNull(), !isNull()
        /// </summary>
        private static bool EvaluateSimpleComparison(string expression, Dictionary<string, object> row)
        {
            expression = expression.Trim();

            // Handle NOT operator
            if (expression.StartsWith("!"))
            {
                return !EvaluateSimpleComparison(expression.Substring(1).Trim(), row);
            }

            // Handle parentheses
            if (expression.StartsWith("(") && expression.EndsWith(")"))
            {
                return EvaluateFilterExpression(expression.Substring(1, expression.Length - 2), row);
            }

            // Handle isNull() function
            var isNullMatch = Regex.Match(expression, @"isNull\((\w+)\)");
            if (isNullMatch.Success)
            {
                var columnName = isNullMatch.Groups[1].Value;
                return !row.ContainsKey(columnName) || row[columnName] == null || row[columnName] == DBNull.Value;
            }

            // Handle true() and false() functions
            if (expression.Trim() == "true()")
            {
                return true;
            }
            if (expression.Trim() == "false()")
            {
                return false;
            }

            // Handle comparison operators
            var operators = new[] { "==", "!=", ">=", "<=", ">", "<" };

            foreach (var op in operators)
            {
                if (expression.Contains(op))
                {
                    var parts = expression.Split(new[] { op }, 2, StringSplitOptions.None);
                    if (parts.Length == 2)
                    {
                        var leftValue = GetValue(parts[0].Trim(), row);
                        var rightValue = GetValue(parts[1].Trim(), row);

                        return CompareValues(leftValue, rightValue, op);
                    }
                }
            }

            // Handle boolean column reference
            if (row.ContainsKey(expression) && row[expression] is bool boolValue)
            {
                return boolValue;
            }

            // Default: expression not understood, return false (conservative)
            Console.WriteLine($"      WARNING: Could not parse filter expression: {expression}");
            return false;
        }

        /// <summary>
        /// Gets a value from an expression or row.
        /// </summary>
        private static object? GetValue(string expression, Dictionary<string, object> row)
        {
            expression = expression.Trim();

            // Handle string literals
            if (expression.StartsWith("'") && expression.EndsWith("'"))
            {
                return expression.Trim('\'');
            }

            // Handle numeric literals
            if (decimal.TryParse(expression, out var numValue))
            {
                return numValue;
            }

            // Handle boolean literals
            if (expression.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (expression.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // Handle true() and false() functions
            if (expression == "true()")
            {
                return true;
            }
            if (expression == "false()")
            {
                return false;
            }

            // Handle column reference
            if (row.ContainsKey(expression))
            {
                return row[expression];
            }

            // Handle null literal
            if (expression.Equals("null", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return null;
        }

        /// <summary>
        /// Compares two values using the specified operator.
        /// </summary>
        private static bool CompareValues(object? left, object? right, string operatorStr)
        {
            // Handle null comparisons
            if (left == null || left == DBNull.Value || right == null || right == DBNull.Value)
            {
                return operatorStr switch
                {
                    "==" => (left == null || left == DBNull.Value) && (right == null || right == DBNull.Value),
                    "!=" => !((left == null || left == DBNull.Value) && (right == null || right == DBNull.Value)),
                    _ => false
                };
            }

            // Handle boolean comparisons
            if (left is bool leftBool && right is bool rightBool)
            {
                return operatorStr switch
                {
                    "==" => leftBool == rightBool,
                    "!=" => leftBool != rightBool,
                    _ => false
                };
            }

            // Handle numeric comparisons
            if (IsNumeric(left) && IsNumeric(right))
            {
                var leftNum = Convert.ToDecimal(left);
                var rightNum = Convert.ToDecimal(right);

                return operatorStr switch
                {
                    "==" => leftNum == rightNum,
                    "!=" => leftNum != rightNum,
                    ">" => leftNum > rightNum,
                    "<" => leftNum < rightNum,
                    ">=" => leftNum >= rightNum,
                    "<=" => leftNum <= rightNum,
                    _ => false
                };
            }

            // Handle DateTime comparisons
            if (left is DateTime leftDate && right is DateTime rightDate)
            {
                return operatorStr switch
                {
                    "==" => leftDate == rightDate,
                    "!=" => leftDate != rightDate,
                    ">" => leftDate > rightDate,
                    "<" => leftDate < rightDate,
                    ">=" => leftDate >= rightDate,
                    "<=" => leftDate <= rightDate,
                    _ => false
                };
            }

            // Handle string comparisons
            var leftStr = left?.ToString() ?? "";
            var rightStr = right?.ToString() ?? "";

            return operatorStr switch
            {
                "==" => string.Equals(leftStr, rightStr, StringComparison.OrdinalIgnoreCase),
                "!=" => !string.Equals(leftStr, rightStr, StringComparison.OrdinalIgnoreCase),
                ">" => string.Compare(leftStr, rightStr, StringComparison.OrdinalIgnoreCase) > 0,
                "<" => string.Compare(leftStr, rightStr, StringComparison.OrdinalIgnoreCase) < 0,
                ">=" => string.Compare(leftStr, rightStr, StringComparison.OrdinalIgnoreCase) >= 0,
                "<=" => string.Compare(leftStr, rightStr, StringComparison.OrdinalIgnoreCase) <= 0,
                _ => false
            };
        }

        /// <summary>
        /// Checks if a value is numeric.
        /// </summary>
        private static bool IsNumeric(object value)
        {
            return value is int || value is long || value is decimal ||
                   value is double || value is float || value is short || value is byte;
        }

        /// <summary>
        /// Analyzes filter selectivity on a dataset.
        /// Useful for performance analysis and testing.
        /// </summary>
        public static FilterAnalysisReport AnalyzeFilter(
            List<Dictionary<string, object>> data,
            string filterExpression)
        {
            var report = new FilterAnalysisReport
            {
                TotalRows = data.Count,
                FilterExpression = filterExpression
            };

            foreach (var row in data)
            {
                try
                {
                    if (EvaluateFilterExpression(filterExpression, row))
                    {
                        report.PassedRows++;
                    }
                    else
                    {
                        report.FilteredRows++;
                    }
                }
                catch (Exception ex)
                {
                    report.ErrorRows++;
                    report.Errors.Add(ex.Message);
                }
            }

            report.Selectivity = report.TotalRows > 0
                ? (double)report.PassedRows / report.TotalRows
                : 0;

            return report;
        }
    }

    /// <summary>
    /// Analysis report for filter transformation.
    /// </summary>
    public class FilterAnalysisReport
    {
        public int TotalRows { get; set; }
        public int PassedRows { get; set; }
        public int FilteredRows { get; set; }
        public int ErrorRows { get; set; }
        public double Selectivity { get; set; }
        public string FilterExpression { get; set; } = "";
        public List<string> Errors { get; set; } = new();
    }
}