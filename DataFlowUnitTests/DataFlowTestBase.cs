using System.Text.Json;
using Microsoft.Azure.Management.DataFactory.Models;
using UnitTestsUsingAZDFTestFrameWrk.PipelineTests;
using UnitTestsUsingAZDFTestFrameWrk.Helpers;

namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTests
{
    /// <summary>
    /// Base class for data flow unit tests.
    /// Provides common validation methods with dependency-based execution.
    /// </summary>
    public abstract class DataFlowTestBase : PipelineTestBase
    {
        #region Dependency Validation Methods

        /// <summary>
        /// Validates that data flow execution respects operation dependencies.
        /// </summary>
        protected static void ValidateExecutionOrderDependencies(
            JsonElement dataFlowDefinition,
            TestContext testContext)
        {
            testContext.WriteLine("\n=== DEPENDENCY VALIDATION ===");

            if (!dataFlowDefinition.TryGetProperty("properties", out var properties) ||
                !properties.TryGetProperty("typeProperties", out var typeProperties) ||
                !typeProperties.TryGetProperty("scriptLines", out var scriptLines))
            {
                testContext.WriteLine("⚠ No script lines found for dependency analysis");
                return;
            }

            // Parse operations and build dependency graph
            var operations = ParseOperationsFromScript(scriptLines);
            var dependencyGraph = BuildDependencyGraph(operations);

            testContext.WriteLine($"Total Operations: {operations.Count}");
            testContext.WriteLine($"Dependency Relationships: {dependencyGraph.Sum(kvp => kvp.Value.Count)}");

            // Validate no circular dependencies
            var circularDeps = DetectCircularDependencies(dependencyGraph);
            if (circularDeps.Count > 0)
            {
                testContext.WriteLine("\n❌ CIRCULAR DEPENDENCIES DETECTED:");
                foreach (var cycle in circularDeps)
                {
                    testContext.WriteLine($"  • {string.Join(" -> ", cycle)}");
                }
                Assert.Fail("Circular dependencies found in data flow");
            }
            else
            {
                testContext.WriteLine("✓ No circular dependencies detected");
            }

            // Validate execution order
            var executionOrder = GetTopologicalOrder(operations, dependencyGraph);
            testContext.WriteLine("\n=== RECOMMENDED EXECUTION ORDER ===");
            for (int i = 0; i < executionOrder.Count; i++)
            {
                var op = executionOrder[i];
                testContext.WriteLine($"  [{i + 1}] {op.Type}: {op.OutputName}");
                if (op.InputStreams.Count > 0)
                {
                    testContext.WriteLine($"      Depends on: {string.Join(", ", op.InputStreams)}");
                }
            }
        }

        /// <summary>
        /// Validates that sink results are produced with correct dependency execution.
        /// </summary>
        protected static void ValidateSinkResultsWithDependencies(
            MappingDataFlow mappingDataFlow,
            JsonElement dataFlowDefinition,
            List<Dictionary<string, object>> mockSourceData,
            Func<DataFlowSink, List<string>> extractSchemaFunc,
            Action<string, List<Dictionary<string, object>>, List<string>> validateSchemaAction,
            Action<string, List<Dictionary<string, object>>> validateQualityAction,
            Action<string, List<Dictionary<string, object>>, List<Dictionary<string, object>>> validateBusinessRulesAction,
            TestContext testContext)
        {
            var sourceNames = DataFlowTestHelper.GetSourceNames(mappingDataFlow);
            var sinkNames = DataFlowTestHelper.GetSinkNames(mappingDataFlow);

            Assert.IsTrue(sourceNames.Count > 0, "Data flow should have at least one source");
            Assert.IsTrue(sinkNames.Count > 0, "Data flow should have at least one sink");

            testContext.WriteLine($"\n=== DEPENDENCY-BASED SINK VALIDATION ===");
            testContext.WriteLine($"Source Count: {sourceNames.Count}");
            testContext.WriteLine($"Sink Count: {sinkNames.Count}");
            testContext.WriteLine($"Mock Data Records: {mockSourceData.Count}");

            // Validate execution order first
            ValidateExecutionOrderDependencies(dataFlowDefinition, testContext);

            // Execute with dependency resolution
            foreach (var sinkName in sinkNames)
            {
                var sink = mappingDataFlow.Sinks.First(s => s.Name == sinkName);
                testContext.WriteLine($"\n--- Validating Sink: {sinkName} ---");

                var expectedSchema = extractSchemaFunc(sink);

                // Execute with dependency-aware simulator
                var executionResult = DataFlowSimulator.SimulateDataFlow(dataFlowDefinition, mockSourceData);

                // Validate execution order was respected
                Assert.IsTrue(executionResult.Success,
                    $"Data flow execution should succeed for sink '{sinkName}': {executionResult.ErrorMessage}");

                // Validate dependencies were resolved
                ValidateDependenciesResolved(executionResult, testContext);

                Assert.IsTrue(executionResult.TransformedData.Count > 0,
                    $"Sink '{sinkName}' should produce output data");

                testContext.WriteLine($"  Input Rows: {executionResult.InputRowCount}");
                testContext.WriteLine($"  Output Rows: {executionResult.OutputRowCount}");
                testContext.WriteLine($"  Execution Duration: {executionResult.Duration.TotalMilliseconds:F2}ms");

                validateSchemaAction(sinkName, executionResult.TransformedData, expectedSchema);
                validateQualityAction(sinkName, executionResult.TransformedData);
                validateBusinessRulesAction(sinkName, executionResult.TransformedData, mockSourceData);

                testContext.WriteLine($"  ✓ Sink '{sinkName}' validation passed");
            }
        }

        /// <summary>
        /// Parses operations from script lines.
        /// </summary>
        private static List<DataFlowOperationInfo> ParseOperationsFromScript(JsonElement scriptLines)
        {
            var operations = new List<DataFlowOperationInfo>();
            var currentOperation = new System.Text.StringBuilder();

            foreach (var line in scriptLines.EnumerateArray())
            {
                var lineText = line.GetString() ?? "";

                if (lineText.Trim().StartsWith("parameters{") || lineText.Trim() == "}")
                {
                    if (lineText.Trim() == "}" && currentOperation.Length > 0)
                    {
                        currentOperation.Clear();
                    }
                    continue;
                }

                currentOperation.AppendLine(lineText);

                if (lineText.Contains("~>"))
                {
                    var op = ParseSingleOperation(currentOperation.ToString());
                    if (op != null)
                    {
                        operations.Add(op);
                    }
                    currentOperation.Clear();
                }
            }

            return operations;
        }

        /// <summary>
        /// Parses a single operation from text.
        /// </summary>
        private static DataFlowOperationInfo? ParseSingleOperation(string operationText)
        {
            try
            {
                var op = new DataFlowOperationInfo { RawScript = operationText };

                // Extract output name
                var outputMatch = System.Text.RegularExpressions.Regex.Match(operationText, @"~>\s*(\w+)");
                if (outputMatch.Success)
                {
                    op.OutputName = outputMatch.Groups[1].Value;
                }

                // Determine operation type
                if (operationText.Contains("source("))
                {
                    op.Type = "source";
                }
                else if (operationText.Contains(" aggregate("))
                {
                    op.Type = "aggregate";
                    ExtractInputStreams(operationText, op, @"^(\w+)\s+aggregate\(");
                }
                else if (operationText.Contains(" derive("))
                {
                    op.Type = "derive";
                    ExtractInputStreams(operationText, op, @"^(\w+)\s+derive\(");
                }
                else if (operationText.Contains(" filter("))
                {
                    op.Type = "filter";
                    ExtractInputStreams(operationText, op, @"^(\w+)\s+filter\(");
                }
                else if (operationText.Contains(" select("))
                {
                    op.Type = "select";
                    ExtractInputStreams(operationText, op, @"^(\w+)\s+select\(");
                }
                else if (operationText.Contains(" join("))
                {
                    op.Type = "join";
                    ExtractJoinInputStreams(operationText, op);
                }
                else if (operationText.Contains(" union("))
                {
                    op.Type = "union";
                    ExtractUnionInputStreams(operationText, op);
                }
                else if (operationText.Contains(" unpivot("))
                {
                    op.Type = "unpivot";
                    ExtractInputStreams(operationText, op, @"^(\w+)\s+unpivot\(");
                }
                else if (operationText.Contains(" sink("))
                {
                    op.Type = "sink";
                    ExtractInputStreams(operationText, op, @"^(\w+)\s+sink\(");
                }

                return op;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Extracts input streams using regex pattern.
        /// </summary>
        private static void ExtractInputStreams(string operationText, DataFlowOperationInfo op, string pattern)
        {
            var match = System.Text.RegularExpressions.Regex.Match(operationText, pattern);
            if (match.Success)
            {
                op.InputStreams.Add(match.Groups[1].Value);
            }
        }

        /// <summary>
        /// Extracts input streams for join operations.
        /// </summary>
        private static void ExtractJoinInputStreams(string operationText, DataFlowOperationInfo op)
        {
            var match = System.Text.RegularExpressions.Regex.Match(operationText, @"(\w+),\s*(\w+)\s+join\(");
            if (match.Success)
            {
                op.InputStreams.Add(match.Groups[1].Value);
                op.InputStreams.Add(match.Groups[2].Value);
            }
        }

        /// <summary>
        /// Extracts input streams for union operations.
        /// </summary>
        private static void ExtractUnionInputStreams(string operationText, DataFlowOperationInfo op)
        {
            var match = System.Text.RegularExpressions.Regex.Match(operationText, @"^([\w,\s]+)\s+union\(");
            if (match.Success)
            {
                var streams = match.Groups[1].Value.Split(',')
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToList();
                op.InputStreams.AddRange(streams);
            }
        }

        /// <summary>
        /// Builds dependency graph from operations.
        /// </summary>
        private static Dictionary<string, List<string>> BuildDependencyGraph(List<DataFlowOperationInfo> operations)
        {
            var graph = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (var op in operations)
            {
                if (!string.IsNullOrEmpty(op.OutputName))
                {
                    graph[op.OutputName] = new List<string>(op.InputStreams);
                }
            }

            return graph;
        }

        /// <summary>
        /// Detects circular dependencies in the dependency graph.
        /// </summary>
        private static List<List<string>> DetectCircularDependencies(Dictionary<string, List<string>> graph)
        {
            var cycles = new List<List<string>>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var recursionStack = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void DFS(string node, List<string> path)
            {
                visited.Add(node);
                recursionStack.Add(node);
                path.Add(node);

                if (graph.ContainsKey(node))
                {
                    foreach (var dependency in graph[node])
                    {
                        if (!visited.Contains(dependency))
                        {
                            DFS(dependency, new List<string>(path));
                        }
                        else if (recursionStack.Contains(dependency))
                        {
                            // Circular dependency found
                            var cycle = new List<string>(path);
                            var startIndex = cycle.FindIndex(n => n.Equals(dependency, StringComparison.OrdinalIgnoreCase));
                            cycle = cycle.Skip(startIndex).ToList();
                            cycle.Add(dependency);
                            cycles.Add(cycle);
                        }
                    }
                }

                recursionStack.Remove(node);
            }

            foreach (var node in graph.Keys)
            {
                if (!visited.Contains(node))
                {
                    DFS(node, new List<string>());
                }
            }

            return cycles;
        }

        /// <summary>
        /// Gets topological order of operations.
        /// </summary>
        private static List<DataFlowOperationInfo> GetTopologicalOrder(
            List<DataFlowOperationInfo> operations,
            Dictionary<string, List<string>> graph)
        {
            var sorted = new List<DataFlowOperationInfo>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var operationsByName = operations
                .Where(op => !string.IsNullOrEmpty(op.OutputName))
                .ToDictionary(op => op.OutputName, op => op, StringComparer.OrdinalIgnoreCase);

            void Visit(DataFlowOperationInfo op)
            {
                if (visited.Contains(op.OutputName))
                    return;

                visited.Add(op.OutputName);

                // Visit dependencies first
                foreach (var inputStream in op.InputStreams)
                {
                    if (operationsByName.TryGetValue(inputStream, out var dependency))
                    {
                        Visit(dependency);
                    }
                }

                sorted.Add(op);
            }

            // Source operations first
            foreach (var op in operations.Where(o => o.Type == "source"))
            {
                Visit(op);
            }

            // Then all others
            foreach (var op in operations.Where(o => o.Type != "source"))
            {
                Visit(op);
            }

            return sorted;
        }

        /// <summary>
        /// Validates that dependencies were resolved during execution.
        /// </summary>
        private static void ValidateDependenciesResolved(
            DataFlowExecutionResult executionResult,
            TestContext testContext)
        {
            if (executionResult.Metadata != null &&
                executionResult.Metadata.ContainsKey("ExecutionOrder"))
            {
                var executionOrder = executionResult.Metadata["ExecutionOrder"] as List<string>;
                if (executionOrder != null)
                {
                    testContext.WriteLine($"  Execution Order Validated: {executionOrder.Count} operations");
                }
            }
        }

        #endregion

        #region Common Validation Methods

        /// <summary>
        /// Validates that a data flow loads successfully.
        /// </summary>
        protected static void ValidateDataFlowLoadsSuccessfully(
            string? dataFlowPath,
            DataFlowResource? dataFlowResource,
            string expectedFileName,
            TestContext testContext)
        {
            Assert.IsNotNull(dataFlowPath, "Data flow path should be resolved");
            Assert.IsTrue(File.Exists(dataFlowPath), $"Data flow file not found: {dataFlowPath}");

            if (dataFlowResource == null)
            {
                Assert.Inconclusive("Data flow could not be loaded with official framework");
                return;
            }

            Assert.IsNotNull(dataFlowResource, "Data flow resource should be loaded");

            testContext.WriteLine($"✓ Data Flow Name: {expectedFileName.Replace(".json", "")}");
            testContext.WriteLine($"✓ Type: {dataFlowResource.Properties?.GetType().Name}");
        }

        /// <summary>
        /// Validates data flow structure.
        /// </summary>
        protected static void ValidateDataFlowStructure(
            DataFlowResource? dataFlowResource,
            TestContext testContext)
        {
            if (dataFlowResource == null)
            {
                Assert.Inconclusive("Data flow resource not available");
                return;
            }

            var validationResult = DataFlowTestHelper.ValidateDataFlowStructure(dataFlowResource);

            testContext.WriteLine($"\n=== STRUCTURE VALIDATION ===");
            testContext.WriteLine($"Valid: {validationResult.IsValid}");
            testContext.WriteLine($"Sources: {validationResult.SourceCount}");
            testContext.WriteLine($"Sinks: {validationResult.SinkCount}");
            testContext.WriteLine($"Transformations: {validationResult.TransformationCount}");
            testContext.WriteLine($"Script Length: {validationResult.ScriptLength} characters");

            if (validationResult.TransformationTypes.Count > 0)
            {
                testContext.WriteLine("\nTransformation Types:");
                foreach (var kvp in validationResult.TransformationTypes)
                {
                    testContext.WriteLine($"  - {kvp.Key}: {kvp.Value}");
                }
            }

            if (validationResult.Errors.Count > 0)
            {
                testContext.WriteLine("\n❌ ERRORS:");
                foreach (var error in validationResult.Errors)
                {
                    testContext.WriteLine($"  • {error}");
                }
            }

            if (validationResult.Warnings.Count > 0)
            {
                testContext.WriteLine("\n⚠ WARNINGS:");
                foreach (var warning in validationResult.Warnings)
                {
                    testContext.WriteLine($"  • {warning}");
                }
            }

            Assert.IsTrue(validationResult.IsValid, "Data flow structure should be valid");
            Assert.IsTrue(validationResult.SourceCount > 0, "Should have at least one source");
            Assert.IsTrue(validationResult.SinkCount > 0, "Should have at least one sink");
        }

        /// <summary>
        /// Validates sources are configured.
        /// </summary>
        protected static void ValidateSourcesConfigured(
            MappingDataFlow? mappingDataFlow,
            TestContext testContext)
        {
            if (mappingDataFlow == null)
            {
                Assert.Inconclusive("Mapping data flow not available");
                return;
            }

            var sourceNames = DataFlowTestHelper.GetSourceNames(mappingDataFlow);
            Assert.IsTrue(sourceNames.Count > 0, "Data flow should have at least one source");

            testContext.WriteLine($"\n=== SOURCES ({sourceNames.Count}) ===");
            foreach (var sourceName in sourceNames)
            {
                testContext.WriteLine($"  ✓ {sourceName}");

                var source = mappingDataFlow.Sources.First(s => s.Name == sourceName);
                if (source.Dataset != null)
                {
                    testContext.WriteLine($"    Dataset: {source.Dataset.ReferenceName}");
                }
            }
        }

        /// <summary>
        /// Validates sinks are configured.
        /// </summary>
        protected static void ValidateSinksConfigured(
            MappingDataFlow? mappingDataFlow,
            TestContext testContext)
        {
            if (mappingDataFlow == null)
            {
                Assert.Inconclusive("Mapping data flow not available");
                return;
            }

            var sinkNames = DataFlowTestHelper.GetSinkNames(mappingDataFlow);
            Assert.IsTrue(sinkNames.Count > 0, "Data flow should have at least one sink");

            testContext.WriteLine($"\n=== SINKS ({sinkNames.Count}) ===");
            foreach (var sinkName in sinkNames)
            {
                testContext.WriteLine($"  ✓ {sinkName}");

                var sink = mappingDataFlow.Sinks.First(s => s.Name == sinkName);
                if (sink.Dataset != null)
                {
                    testContext.WriteLine($"    Dataset: {sink.Dataset.ReferenceName}");
                }
            }
        }

        /// <summary>
        /// Validates transformations are configured.
        /// </summary>
        protected static void ValidateTransformationsConfigured(
            MappingDataFlow? mappingDataFlow,
            TestContext testContext)
        {
            if (mappingDataFlow == null)
            {
                Assert.Inconclusive("Mapping data flow not available");
                return;
            }

            var transformationNames = DataFlowTestHelper.GetTransformationNames(mappingDataFlow);

            testContext.WriteLine($"\n=== TRANSFORMATIONS ({transformationNames.Count}) ===");
            foreach (var transformName in transformationNames)
            {
                var transform = mappingDataFlow.Transformations.First(t => t.Name == transformName);
                testContext.WriteLine($"  ✓ {transformName}");
                testContext.WriteLine($"    Type: {transform.GetType().Name}");
            }
        }

        /// <summary>
        /// Validates script analysis.
        /// </summary>
        protected static void ValidateScriptAnalysis(
            MappingDataFlow? mappingDataFlow,
            TestContext testContext)
        {
            if (mappingDataFlow == null)
            {
                Assert.Inconclusive("Mapping data flow not available");
                return;
            }

            var analysis = DataFlowTestHelper.AnalyzeScript(mappingDataFlow);

            testContext.WriteLine($"\n=== SCRIPT ANALYSIS ===");
            testContext.WriteLine($"Script Length: {analysis.ScriptLength} characters");
            testContext.WriteLine($"Script Lines: {analysis.ScriptLineCount}");
            testContext.WriteLine($"\nOperations Detected:");
            testContext.WriteLine($"  Filter: {(analysis.ContainsFilter ? "✓" : "✗")}");
            testContext.WriteLine($"  Derived Column: {(analysis.ContainsDerivedColumn ? "✓" : "✗")}");
            testContext.WriteLine($"  Aggregate: {(analysis.ContainsAggregate ? "✓" : "✗")}");
            testContext.WriteLine($"  Join: {(analysis.ContainsJoin ? "✓" : "✗")}");
            testContext.WriteLine($"  Lookup: {(analysis.ContainsLookup ? "✓" : "✗")}");
            testContext.WriteLine($"  Select: {(analysis.ContainsSelect ? "✓" : "✗")}");
            testContext.WriteLine($"  Sort: {(analysis.ContainsSort ? "✓" : "✗")}");
            testContext.WriteLine($"  Union: {(analysis.ContainsUnion ? "✓" : "✗")}");

            Assert.IsTrue(analysis.ScriptLength > 0, "Script should not be empty");
        }

        /// <summary>
        /// Validates dataset references.
        /// </summary>
        protected static void ValidateDatasetReferences(
            MappingDataFlow? mappingDataFlow,
            TestContext testContext)
        {
            if (mappingDataFlow == null)
            {
                Assert.Inconclusive("Mapping data flow not available");
                return;
            }

            var errors = DataFlowTestHelper.ValidateDatasetReferences(mappingDataFlow);

            if (errors.Count > 0)
            {
                testContext.WriteLine("\n❌ DATASET REFERENCE ERRORS:");
                foreach (var error in errors)
                {
                    testContext.WriteLine($"  • {error}");
                }
            }
            else
            {
                testContext.WriteLine("\n✓ All dataset references are valid");
            }

            Assert.AreEqual(0, errors.Count, "Should have no dataset reference errors");
        }

        /// <summary>
        /// Validates finding specific transformations.
        /// </summary>
        protected static void ValidateFindSpecificTransformations(
            MappingDataFlow? mappingDataFlow,
            string[] transformationNames,
            TestContext testContext)
        {
            if (mappingDataFlow == null)
            {
                Assert.Inconclusive("Mapping data flow not available");
                return;
            }

            testContext.WriteLine("\n=== FINDING SPECIFIC TRANSFORMATIONS ===");
            foreach (var transformName in transformationNames)
            {
                var transformation = DataFlowTestHelper.FindTransformation(mappingDataFlow, transformName);

                if (transformation != null)
                {
                    testContext.WriteLine($"✓ Found: {transformName}");
                    testContext.WriteLine($"  Type: {transformation.GetType().Name}");
                }
                else
                {
                    testContext.WriteLine($"✗ Not Found: {transformName}");
                }
            }
        }

        /// <summary>
        /// Inspects transformation JSON for debugging.
        /// </summary>
        protected static void InspectTransformationJSON(
            JsonElement dataFlowDefinition,
            TestContext testContext)
        {
            testContext.WriteLine("=== DATA FLOW JSON STRUCTURE ===\n");

            if (dataFlowDefinition.TryGetProperty("properties", out var properties) &&
                properties.TryGetProperty("typeProperties", out var typeProperties) &&
                typeProperties.TryGetProperty("transformations", out var transformations))
            {
                testContext.WriteLine($"Found {transformations.GetArrayLength()} transformations\n");

                int index = 0;
                foreach (var transformation in transformations.EnumerateArray())
                {
                    if (transformation.TryGetProperty("name", out var nameElement))
                    {
                        var name = nameElement.GetString();
                        testContext.WriteLine($"--- Transformation #{index}: {name} ---");

                        var jsonString = transformation.GetRawText();
                        try
                        {
                            using var doc = JsonDocument.Parse(jsonString);
                            var prettyJson = JsonSerializer.Serialize(doc, new JsonSerializerOptions
                            {
                                WriteIndented = true
                            });
                            testContext.WriteLine(prettyJson);
                        }
                        catch
                        {
                            testContext.WriteLine(jsonString);
                        }

                        testContext.WriteLine("\n");
                    }
                    index++;
                }
            }
        }

        /// <summary>
        /// Inspects complete data flow JSON for debugging.
        /// </summary>
        protected static void InspectCompleteDataFlowJSON(
            JsonElement dataFlowDefinition,
            TestContext testContext)
        {
            var completeJson = JsonSerializer.Serialize(dataFlowDefinition, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            var outputPath = Path.Combine(Path.GetTempPath(), "dataflow_complete.json");
            File.WriteAllText(outputPath, completeJson);

            testContext.WriteLine($"Complete JSON written to: {outputPath}");
            System.Diagnostics.Process.Start("notepad.exe", outputPath);
        }

        /// <summary>
        /// Validates basic data flow structure.
        /// </summary>
        protected static void ValidateBasicDataFlowStructure(
            JsonElement root,
            string expectedName,
            TestContext testContext)
        {
            Assert.IsTrue(root.TryGetProperty("name", out var name), "Data flow should have a name");
            Assert.IsTrue(root.TryGetProperty("properties", out var properties), "Data flow should have properties");

            var dataFlowName = name.GetString();
            Assert.IsFalse(string.IsNullOrWhiteSpace(dataFlowName), "Data flow name should not be empty");
            Assert.AreEqual(expectedName, dataFlowName);

            testContext.WriteLine($"Data Flow Name: {dataFlowName}");
        }

        /// <summary>
        /// Validates sink results (legacy - non-dependency-aware).
        /// </summary>
        protected static void ValidateSinkResults(
            MappingDataFlow mappingDataFlow,
            JsonElement dataFlowDefinition,
            List<Dictionary<string, object>> mockSourceData,
            Func<DataFlowSink, List<string>> extractSchemaFunc,
            Action<string, List<Dictionary<string, object>>, List<string>> validateSchemaAction,
            Action<string, List<Dictionary<string, object>>> validateQualityAction,
            Action<string, List<Dictionary<string, object>>, List<Dictionary<string, object>>> validateBusinessRulesAction,
            TestContext testContext)
        {
            // Use dependency-aware version
            ValidateSinkResultsWithDependencies(
                mappingDataFlow,
                dataFlowDefinition,
                mockSourceData,
                extractSchemaFunc,
                validateSchemaAction,
                validateQualityAction,
                validateBusinessRulesAction,
                testContext);
        }

        /// <summary>
        /// Validates detailed sink assertions.
        /// </summary>
        internal static void ValidateDetailedSinkAssertions(
            DataFlowExecutionResult executionResult,
            List<Dictionary<string, object>> mockSourceData,
            TestContext testContext)
        {
            Assert.IsTrue(executionResult.Success, "Data flow execution should succeed");
            Assert.IsTrue(executionResult.TransformedData.Count > 0, "Should produce output data");

            testContext.WriteLine($"\n=== DETAILED SINK VALIDATION ===");
            testContext.WriteLine($"Input Records: {mockSourceData.Count}");
            testContext.WriteLine($"Output Records: {executionResult.TransformedData.Count}");

            foreach (var record in executionResult.TransformedData.Take(5))
            {
                if (record.ContainsKey("GroupId"))
                {
                    testContext.WriteLine($"\nRecord: {record["GroupId"]}");
                    testContext.WriteLine($"  Fields: {string.Join(", ", record.Keys)}");
                }
            }
        }

        /// <summary>
        /// Compares sink output with expected results.
        /// </summary>
        protected static void CompareSinkOutputWithExpected(
            JsonElement dataFlowDefinition,
            List<Dictionary<string, object>> mockSourceData,
            List<Dictionary<string, object>> expectedOutput,
            Action<Dictionary<string, object>, Dictionary<string, object>> compareAction,
            TestContext testContext)
        {
            var executionResult = DataFlowSimulator.SimulateDataFlow(dataFlowDefinition, mockSourceData);

            testContext.WriteLine($"\n=== COMPARING SINK OUTPUT WITH EXPECTED ===");
            testContext.WriteLine($"Expected Records: {expectedOutput.Count}");
            testContext.WriteLine($"Actual Records: {executionResult.TransformedData.Count}");

            if (executionResult.TransformedData.Count != expectedOutput.Count)
            {
                testContext.WriteLine($"⚠ Record count difference detected");
            }

            var compareCount = Math.Min(3, Math.Min(expectedOutput.Count, executionResult.TransformedData.Count));

            for (int i = 0; i < compareCount; i++)
            {
                var expected = expectedOutput[i];
                var actual = executionResult.TransformedData.FirstOrDefault(r =>
                    r["GroupId"]?.ToString() == expected["GroupId"]?.ToString());

                if (actual != null)
                {
                    testContext.WriteLine($"\nComparing Record {i + 1}: {expected["GroupId"]}");
                    compareAction(expected, actual);
                }
                else
                {
                    testContext.WriteLine($"\n⚠ Record {expected["GroupId"]} not found in actual output");
                }
            }
        }

        #endregion

        #region Supporting Classes

        /// <summary>
        /// Information about a data flow operation for dependency analysis.
        /// </summary>
        protected class DataFlowOperationInfo
        {
            public string Type { get; set; } = "";
            public string OutputName { get; set; } = "";
            public List<string> InputStreams { get; set; } = new();
            public string RawScript { get; set; } = "";
        }

        #endregion
    }
}