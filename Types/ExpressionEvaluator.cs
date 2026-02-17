namespace UnitTestsUsingAZDFTestFrameWrk
{

    // Add a minimal ExpressionEvaluator implementation to resolve CS0246.
    // Place this in the same namespace as your test class for immediate resolution.
    namespace Microsoft.Azure.DataFactoryTestingFramework.Expressions
    {
        public class ExpressionEvaluator
        {
            private readonly Dictionary<string, object> _parameters = new();
            private readonly Dictionary<string, object> _variables = new();
            private readonly Dictionary<string, object> _activityOutputs = new();

            public void AddParameter(string name, object value)
            {
                _parameters[name] = value;
            }

            /// <summary>
            /// Adds a pipeline variable for expression evaluation.
            /// </summary>
            public void AddVariable(string name, object value)
            {
                _variables[name] = value;
            }

            /// <summary>
            /// Adds an activity output for expression evaluation.
            /// </summary>
            public void AddActivityOutput(string activityName, string outputKey, object value)
            {
                _activityOutputs[$"{activityName}.{outputKey}"] = value;
            }

            /// <summary>
            /// Evaluates ADF-style expressions.
            /// Supports: @pipeline().parameters.X, @variables('X'), @activity('Y').output.Z
            /// </summary>
            public object? Evaluate(string expression)
            {
                if (string.IsNullOrWhiteSpace(expression))
                    return null;

                // Remove leading/trailing whitespace
                expression = expression.Trim();

                // Pipeline parameters: @pipeline().parameters.paramName
                if (expression.StartsWith("@pipeline().parameters."))
                {
                    var paramName = expression["@pipeline().parameters.".Length..];
                    return _parameters.TryGetValue(paramName, out var value) ? value : null;
                }

                // Variables: @variables('variableName')
                if (expression.StartsWith("@variables('") && expression.EndsWith("')"))
                {
                    var varName = expression["@variables('".Length..^"')".Length];
                    return _variables.TryGetValue(varName, out var value) ? value : null;
                }

                // Activity outputs: @activity('activityName').output.propertyName
                if (expression.StartsWith("@activity('"))
                {
                    var activityEndIndex = expression.IndexOf("').output.", StringComparison.Ordinal);
                    if (activityEndIndex > 0)
                    {
                        var activityName = expression["@activity('".Length..activityEndIndex];
                        var outputProperty = expression[(activityEndIndex + "').output.".Length)..];
                        var key = $"{activityName}.{outputProperty}";
                        return _activityOutputs.TryGetValue(key, out var value) ? value : null;
                    }
                }

                // Concat function: @concat('string1', 'string2', ...)
                if (expression.StartsWith("@concat(") && expression.EndsWith(")"))
                {
                    var argsString = expression["@concat(".Length..^1];
                    var args = SplitConcatArguments(argsString);
                    return string.Concat(args.Select(arg => EvaluateArgument(arg)?.ToString() ?? string.Empty));
                }

                // If no pattern matches, return the literal value (without @ prefix)
                return expression.StartsWith("@") ? null : expression;
            }

            private List<string> SplitConcatArguments(string argsString)
            {
                var args = new List<string>();
                var currentArg = new System.Text.StringBuilder();
                var inString = false;
                var depth = 0;

                for (var i = 0; i < argsString.Length; i++)
                {
                    var c = argsString[i];

                    if (c == '\'' && (i == 0 || argsString[i - 1] != '\\'))
                    {
                        inString = !inString;
                        currentArg.Append(c);
                    }
                    else if (c == '(' && !inString)
                    {
                        depth++;
                        currentArg.Append(c);
                    }
                    else if (c == ')' && !inString)
                    {
                        depth--;
                        currentArg.Append(c);
                    }
                    else if (c == ',' && !inString && depth == 0)
                    {
                        args.Add(currentArg.ToString().Trim());
                        currentArg.Clear();
                    }
                    else
                    {
                        currentArg.Append(c);
                    }
                }

                if (currentArg.Length > 0)
                {
                    args.Add(currentArg.ToString().Trim());
                }

                return args;
            }

            private object? EvaluateArgument(string arg)
            {
                arg = arg.Trim();

                // String literal: 'value'
                if (arg.StartsWith("'") && arg.EndsWith("'"))
                {
                    return arg[1..^1]; // Remove quotes
                }

                // Nested expression
                if (arg.StartsWith("@"))
                {
                    return Evaluate(arg);
                }

                // Literal value
                return arg;
            }
        }
    }

}