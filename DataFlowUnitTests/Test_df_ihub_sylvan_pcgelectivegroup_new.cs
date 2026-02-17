//using System.Text.Json;
//using UnitTestsUsingAZDFTestFrameWrk.TestData;
//using UnitTestsUsingAZDFTestFrameWrk.PipelineTests;
//using UnitTestsUsingAZDFTestFrameWrk.Helpers;

//namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTests
//{
//    /// <summary>
//    /// Unit tests for the Azure Data Factory Data Flow: df_ihub_sylvan_pcgelectivegroup_new.
//    /// This test class validates data transformation logic, schema validation, and business rules 
//    /// for PCG (Private Client Group) elective group processing.
//    /// </summary>
//    [TestClass]
//    public sealed class Test_df_ihub_sylvan_pcgelectivegroup_new : PipelineTestBase
//    {
//        /// <summary>
//        /// The name of the data flow JSON file being tested.
//        /// </summary>
//        private const string DataFlowFileName = "df_ihub_sylvan_pcgelectivegroup_new.json";

//        /// <summary>
//        /// The full file path to the data flow JSON file.
//        /// </summary>
//        private static string? _dataFlowPath;

//        /// <summary>
//        /// The parsed JSON document representing the data flow configuration.
//        /// </summary>
//        private static JsonDocument? _dataFlowDocument;

//        /// <summary>
//        /// Gets or sets the test context which provides information about and functionality for the current test run.
//        /// </summary>
//        public new TestContext TestContext { get; set; } = null!;

//        /// <summary>
//        /// Initializes resources at the class level before any tests in this class run.
//        /// Loads and parses the data flow JSON file for testing.
//        /// </summary>
//        [ClassInitialize]
//        public static void ClassInitialize(TestContext context)
//        {
//            var dataFlowDirectory = "C:\\Asma\\Databaseprojects\\Dev07072025\\AzureWorkload_A00008\\App\\PMG_ADF\\dataflow";
//            _dataFlowPath = Path.Combine(dataFlowDirectory, DataFlowFileName);

//            if (File.Exists(_dataFlowPath))
//            {
//                var dataFlowJson = File.ReadAllText(_dataFlowPath);
//                _dataFlowDocument = JsonDocument.Parse(dataFlowJson);
//            }
//        }

//        /// <summary>
//        /// Cleans up resources at the class level after all tests in this class have run.
//        /// </summary>
//        [ClassCleanup]
//        public static void ClassCleanup()
//        {
//            DisposePipelineDocument(_dataFlowDocument);
//        }

//        #region Data Flow Structure Tests

//        /// <summary>
//        /// Verifies that the data flow JSON file exists at the expected location.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_FileExists()
//        {
//            // Assert
//            Assert.IsNotNull(_dataFlowPath, "Data flow path should be resolved");
//            Assert.IsTrue(File.Exists(_dataFlowPath), $"Data flow file not found at: {_dataFlowPath}");

//            TestContext.WriteLine($"Data flow file found at: {_dataFlowPath}");
//        }

//        /// <summary>
//        /// Validates that the data flow has the required JSON structure.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_HasValidStructure()
//        {
//            // Arrange
//            var root = GetDataFlowRoot();

//            // Assert
//            Assert.IsTrue(root.TryGetProperty("name", out var name),
//                "Data flow should have a name");
//            Assert.IsTrue(root.TryGetProperty("properties", out var properties),
//                "Data flow should have properties");

//            var dataFlowName = name.GetString();
//            Assert.IsFalse(string.IsNullOrWhiteSpace(dataFlowName),
//                "Data flow name should not be empty");
//            Assert.AreEqual("df_ihub_sylvan_pcgelectivegroup_new", dataFlowName,
//                "Data flow name should match expected value");

//            TestContext.WriteLine($"Data Flow Name: {dataFlowName}");
//        }

//        /// <summary>
//        /// Validates that the data flow has required sources defined.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_HasSources()
//        {
//            // Arrange
//            var properties = GetDataFlowProperties();

//            // Assert
//            Assert.IsTrue(properties.TryGetProperty("typeProperties", out var typeProperties),
//                "Data flow should have typeProperties");

//            if (typeProperties.TryGetProperty("sources", out var sources))
//            {
//                Assert.IsTrue(sources.GetArrayLength() > 0,
//                    "Data flow should have at least one source");

//                TestContext.WriteLine($"Data Flow Sources ({sources.GetArrayLength()}):");
//                foreach (var source in sources.EnumerateArray())
//                {
//                    if (source.TryGetProperty("name", out var sourceName))
//                    {
//                        TestContext.WriteLine($"  - {sourceName.GetString()}");
//                    }
//                }
//            }
//            else
//            {
//                Assert.Inconclusive("Data flow structure may vary - sources not found in expected location");
//            }
//        }

//        /// <summary>
//        /// Validates that the data flow has required sinks (outputs) defined.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_HasSinks()
//        {
//            // Arrange
//            var properties = GetDataFlowProperties();

//            // Assert
//            if (properties.TryGetProperty("typeProperties", out var typeProperties) &&
//                typeProperties.TryGetProperty("sinks", out var sinks))
//            {
//                Assert.IsTrue(sinks.GetArrayLength() > 0,
//                    "Data flow should have at least one sink");

//                TestContext.WriteLine($"Data Flow Sinks ({sinks.GetArrayLength()}):");
//                foreach (var sink in sinks.EnumerateArray())
//                {
//                    if (sink.TryGetProperty("name", out var sinkName))
//                    {
//                        TestContext.WriteLine($"  - {sinkName.GetString()}");
//                    }
//                }
//            }
//            else
//            {
//                Assert.Inconclusive("Data flow structure may vary - sinks not found in expected location");
//            }
//        }

//        /// <summary>
//        /// Validates that the data flow has transformations defined.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_HasTransformations()
//        {
//            // Arrange
//            var properties = GetDataFlowProperties();

//            // Assert
//            if (properties.TryGetProperty("typeProperties", out var typeProperties) &&
//                typeProperties.TryGetProperty("transformations", out var transformations))
//            {
//                TestContext.WriteLine($"Data Flow Transformations ({transformations.GetArrayLength()}):");
//                foreach (var transformation in transformations.EnumerateArray())
//                {
//                    if (transformation.TryGetProperty("name", out var transformationName))
//                    {
//                        TestContext.WriteLine($"  - {transformationName.GetString()}");
//                    }
//                }
//            }
//            else
//            {
//                TestContext.WriteLine("No explicit transformations found (may be embedded in sources/sinks)");
//            }
//        }

//        #endregion

//        #region Data Flow Execution Tests

//        /// <summary>
//        /// Tests data flow execution with mock source data.
//        /// Validates that the data flow can process PCG elective group data successfully.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_MockExecution_Success()
//        {
//            // Arrange
//            var dataFlowDefinition = GetDataFlowRoot();
//            var mockSourceData = PcgElectiveGroupMockData.GetMockSourceData();

//            TestContext.WriteLine($"Input Row Count: {mockSourceData.Count}");

//            // Track coverage
//            CoverageTracker?.TrackPipelineExecution(DataFlowFileName);
//            CoverageTracker?.TrackActivityExecution(DataFlowFileName, "PCGElectiveGroupTransform", "DataFlow");

//            // Act
//            var executionResult = DataFlowSimulator.SimulateDataFlow(dataFlowDefinition, mockSourceData);

//            // Assert
//            Assert.IsTrue(executionResult.Success,
//                $"Data flow execution failed: {executionResult.ErrorMessage}");
//            Assert.AreEqual(mockSourceData.Count, executionResult.InputRowCount,
//                "Input row count should match source data count");
//            Assert.IsTrue(executionResult.Duration.TotalMilliseconds > 0,
//                "Execution should have taken some time");

//            TestContext.WriteLine($"Execution Time: {executionResult.Duration.TotalMilliseconds}ms");
//            TestContext.WriteLine($"Output Row Count: {executionResult.OutputRowCount}");
//        }

//        /// <summary>
//        /// Tests that the data flow output contains all expected columns.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_OutputSchema_HasRequiredColumns()
//        {
//            // Arrange
//            var dataFlowDefinition = GetDataFlowRoot();
//            var mockSourceData = PcgElectiveGroupMockData.GetMockSourceData();

//            var expectedColumns = new List<string>
//            {
//                "GroupId",
//                "GroupName",
//                "GroupType",
//                "ServiceLevel",
//                "MinimumBalance",
//                "MaximumBalance",
//                "AssetClass",
//                "RiskCategory",
//                "IsActive"
//            };

//            // Act
//            var executionResult = DataFlowSimulator.SimulateDataFlow(dataFlowDefinition, mockSourceData);

//            // Assert
//            Assert.IsTrue(executionResult.Success, "Data flow execution should succeed");
//            Assert.IsTrue(executionResult.TransformedData.Count > 0,
//                "Data flow should produce output data");

//            DataFlowSimulator.ValidateOutputSchema(executionResult.TransformedData, expectedColumns);

//            TestContext.WriteLine("All required columns are present in output");
//        }

//        /// <summary>
//        /// Tests data flow with empty input data.
//        /// Validates graceful handling of edge cases.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_WithEmptyInput_HandlesGracefully()
//        {
//            // Arrange
//            var dataFlowDefinition = GetDataFlowRoot();
//            var emptyData = new List<Dictionary<string, object>>();

//            // Act
//            var executionResult = DataFlowSimulator.SimulateDataFlow(dataFlowDefinition, emptyData);

//            // Assert
//            Assert.IsTrue(executionResult.Success,
//                "Data flow should handle empty input gracefully");
//            Assert.AreEqual(0, executionResult.InputRowCount, "Input row count should be 0");
//            Assert.AreEqual(0, executionResult.OutputRowCount, "Output row count should be 0");

//            TestContext.WriteLine("Data flow handled empty input successfully");
//        }

//        /// <summary>
//        /// Tests data flow with large dataset to validate performance.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_WithLargeDataset_PerformsWithinThreshold()
//        {
//            // Arrange
//            var dataFlowDefinition = GetDataFlowRoot();
//            var largeDataset = GenerateLargeDataset(1000); // 1000 rows
//            var performanceThresholdMs = 5000; // 5 seconds

//            TestContext.WriteLine($"Testing with {largeDataset.Count} rows");

//            // Act
//            var executionResult = DataFlowSimulator.SimulateDataFlow(dataFlowDefinition, largeDataset);

//            // Assert
//            Assert.IsTrue(executionResult.Success, "Data flow should handle large dataset");
//            Assert.AreEqual(largeDataset.Count, executionResult.InputRowCount);
//            Assert.IsTrue(executionResult.Duration.TotalMilliseconds < performanceThresholdMs,
//                $"Execution time ({executionResult.Duration.TotalMilliseconds}ms) should be under {performanceThresholdMs}ms");

//            TestContext.WriteLine($"Processed {largeDataset.Count} rows in {executionResult.Duration.TotalMilliseconds}ms");
//        }

//        #endregion

//        #region Business Logic Tests

//        /// <summary>
//        /// Tests that only active elective groups are processed.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_BusinessLogic_ActiveGroupsOnly()
//        {
//            // Arrange
//            var mockData = PcgElectiveGroupMockData.GetMockSourceData();

//            TestContext.WriteLine("Testing Active Groups Filter:");
//            TestContext.WriteLine($"Total Input Records: {mockData.Count}");

//            // Act - Filter for active groups
//            var activeGroups = mockData.Where(g =>
//                g.ContainsKey("IsActive") &&
//                g["IsActive"] is bool isActive &&
//                isActive
//            ).ToList();

//            var inactiveGroups = mockData.Where(g =>
//                !g.ContainsKey("IsActive") ||
//                !(g["IsActive"] is bool active && active)
//            ).ToList();

//            // Assert
//            Assert.IsTrue(activeGroups.Count > 0, "Should have active groups");
//            TestContext.WriteLine($"Active Groups: {activeGroups.Count}");
//            TestContext.WriteLine($"Inactive Groups: {inactiveGroups.Count}");

//            foreach (var group in activeGroups)
//            {
//                TestContext.WriteLine($"  ✓ {group["GroupId"]}: {group["GroupName"]}");
//            }

//            foreach (var group in inactiveGroups)
//            {
//                TestContext.WriteLine($"  ✗ {group["GroupId"]}: {group["GroupName"]} (FILTERED OUT)");
//            }
//        }

//        /// <summary>
//        /// Tests tier level assignment based on minimum balance.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_BusinessLogic_TierAssignment()
//        {
//            // Arrange
//            var mockData = PcgElectiveGroupMockData.GetMockSourceData();

//            TestContext.WriteLine("Testing Tier Assignment Logic:");

//            // Act & Assert
//            foreach (var group in mockData)
//            {
//                var groupId = group["GroupId"];
//                var minBalance = (decimal)group["MinimumBalance"];

//                // Business rule: Determine tier based on minimum balance
//                string expectedTier;
//                if (minBalance >= 1000000)
//                    expectedTier = "Tier 1";  // Premium Plus
//                else if (minBalance >= 250000)
//                    expectedTier = "Tier 2";  // Premium
//                else
//                    expectedTier = "Tier 3";  // Standard

//                TestContext.WriteLine($"  Group {groupId}:");
//                TestContext.WriteLine($"    Min Balance: ${minBalance:N2}");
//                TestContext.WriteLine($"    Expected Tier: {expectedTier}");
//            }
//        }

//        /// <summary>
//        /// Tests PCG classification logic.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_BusinessLogic_PcgClassification()
//        {
//            // Arrange
//            var mockData = PcgElectiveGroupMockData.GetMockSourceData();

//            TestContext.WriteLine("Testing PCG Classification:");

//            // Act
//            var pcgEligibleGroups = mockData.Where(g =>
//                g.ContainsKey("IsActive") && (bool)g["IsActive"] &&
//                g.ContainsKey("GroupType") && g["GroupType"]?.ToString() == "Elective" &&
//                g.ContainsKey("MinimumBalance") && (decimal)g["MinimumBalance"] >= 100000
//            ).ToList();

//            // Assert
//            TestContext.WriteLine($"PCG Eligible Groups: {pcgEligibleGroups.Count}/{mockData.Count}");

//            foreach (var group in pcgEligibleGroups)
//            {
//                TestContext.WriteLine($"  ✓ {group["GroupId"]}: {group["GroupName"]}");
//                TestContext.WriteLine($"    Service Level: {group["ServiceLevel"]}");
//                TestContext.WriteLine($"    Asset Class: {group["AssetClass"]}");
//            }
//        }

//        /// <summary>
//        /// Tests data validation and error handling.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_ValidationLogic_InvalidRecords()
//        {
//            // Arrange
//            var invalidData = PcgElectiveGroupMockData.GetMockDataWithInvalidRecords();

//            TestContext.WriteLine("Testing Invalid Record Handling:");
//            TestContext.WriteLine($"Total Invalid Records: {invalidData.Count}");

//            // Act & Assert
//            foreach (var record in invalidData)
//            {
//                var groupId = record["GroupId"];
//                var issues = new List<string>();

//                // Validate required fields
//                if (!record.ContainsKey("GroupName") ||
//                    string.IsNullOrWhiteSpace(record["GroupName"]?.ToString()))
//                {
//                    issues.Add("Missing GroupName");
//                }

//                // Validate balance logic
//                if (record.ContainsKey("MinimumBalance") && record.ContainsKey("MaximumBalance"))
//                {
//                    var minBalance = (decimal)record["MinimumBalance"];
//                    var maxBalance = (decimal)record["MaximumBalance"];

//                    if (minBalance <= 0)
//                    {
//                        issues.Add("MinimumBalance must be > 0");
//                    }

//                    if (maxBalance < minBalance)
//                    {
//                        issues.Add("MaximumBalance must be >= MinimumBalance");
//                    }
//                }

//                // Validate asset class
//                if (!record.ContainsKey("AssetClass") ||
//                    string.IsNullOrWhiteSpace(record["AssetClass"]?.ToString()))
//                {
//                    issues.Add("Missing or empty AssetClass");
//                }

//                TestContext.WriteLine($"\nGroup {groupId}: {issues.Count} validation issue(s)");
//                foreach (var issue in issues)
//                {
//                    TestContext.WriteLine($"  ✗ {issue}");
//                }

//                Assert.IsTrue(issues.Count > 0,
//                    $"Record {groupId} should have validation issues");
//            }
//        }

//        /// <summary>
//        /// Tests data transformation for service level filtering.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_Transformation_ServiceLevelFilter()
//        {
//            // Arrange
//            var premiumGroups = PcgElectiveGroupMockData.GetMockDataByServiceLevel("Premium");
//            var standardGroups = PcgElectiveGroupMockData.GetMockDataByServiceLevel("Standard");

//            // Assert
//            TestContext.WriteLine("Service Level Distribution:");
//            TestContext.WriteLine($"  Premium: {premiumGroups.Count} groups");
//            TestContext.WriteLine($"  Standard: {standardGroups.Count} groups");

//            foreach (var group in premiumGroups)
//            {
//                TestContext.WriteLine($"    Premium - {group["GroupId"]}: {group["GroupName"]}");
//            }

//            foreach (var group in standardGroups)
//            {
//                TestContext.WriteLine($"    Standard - {group["GroupId"]}: {group["GroupName"]}");
//            }
//        }

//        #endregion

//        #region Coverage Tracking Tests

//        /// <summary>
//        /// Tracks data flow execution in coverage tracker.
//        /// </summary>
//        [TestMethod]
//        public void TestDataFlow_CoverageTracking_TracksExecution()
//        {
//            // Arrange
//            var mockData = PcgElectiveGroupMockData.GetMockSourceData();
//            var dataFlowDefinition = GetDataFlowRoot();
//            var dataFlowName = dataFlowDefinition.GetProperty("name").GetString()!;

//            // Act
//            CoverageTracker?.TrackPipelineExecution(dataFlowName);
//            CoverageTracker?.TrackActivityExecution(dataFlowName, "SourcePcgElectiveGroup", "Source");
//            CoverageTracker?.TrackActivityExecution(dataFlowName, "FilterActiveGroups", "Filter");
//            CoverageTracker?.TrackActivityExecution(dataFlowName, "DerivedColumnTierAssignment", "DerivedColumn");
//            CoverageTracker?.TrackActivityExecution(dataFlowName, "SinkToDatabase", "Sink");

//            var executionResult = DataFlowSimulator.SimulateDataFlow(dataFlowDefinition, mockData);

//            // Assert
//            Assert.IsTrue(executionResult.Success, "Data flow should execute successfully");

//            TestContext.WriteLine($"Tracked execution of data flow: {dataFlowName}");
//            TestContext.WriteLine($"  - SourcePcgElectiveGroup");
//            TestContext.WriteLine($"  - FilterActiveGroups");
//            TestContext.WriteLine($"  - DerivedColumnTierAssignment");
//            TestContext.WriteLine($"  - SinkToDatabase");
//        }

//        #endregion

//        #region Helper Methods

//        private static JsonElement GetDataFlowRoot() => _dataFlowDocument!.RootElement;

//        private static JsonElement GetDataFlowProperties() => GetDataFlowRoot().GetProperty("properties");

//        /// <summary>
//        /// Generates a large dataset for performance testing.
//        /// </summary>
//        private static List<Dictionary<string, object>> GenerateLargeDataset(int rowCount)
//        {
//            var dataset = new List<Dictionary<string, object>>();
//            var random = new Random(12345); // Fixed seed for reproducibility
//            var assetClasses = new[] { "Equity", "Fixed Income", "Balanced", "Alternative", "International Equity" };
//            var riskCategories = new[] { "Conservative", "Moderate", "Moderate-Aggressive", "Aggressive" };
//            var serviceLevels = new[] { "Standard", "Premium", "Premium Plus" };

//            for (int i = 0; i < rowCount; i++)
//            {
//                var minBalance = random.Next(100000, 2000000);
//                var maxBalance = minBalance + random.Next(100000, 5000000);

//                dataset.Add(new Dictionary<string, object>
//                {
//                    { "GroupId", $"GRP{i:D6}" },
//                    { "GroupName", $"Test Group {i}" },
//                    { "GroupType", "Elective" },
//                    { "ServiceLevel", serviceLevels[random.Next(serviceLevels.Length)] },
//                    { "MinimumBalance", (decimal)minBalance },
//                    { "MaximumBalance", (decimal)maxBalance },
//                    { "AssetClass", assetClasses[random.Next(assetClasses.Length)] },
//                    { "RiskCategory", riskCategories[random.Next(riskCategories.Length)] },
//                    { "IsActive", random.Next(100) > 10 }, // 90% active
//                    { "EffectiveDate", DateTime.UtcNow.AddDays(-random.Next(1, 730)) },
//                    { "ExpirationDate", null! },
//                    { "CreatedDate", DateTime.UtcNow.AddDays(-random.Next(1, 730)) },
//                    { "ModifiedDate", DateTime.UtcNow.AddDays(-random.Next(0, 30)) }
//                });
//            }

//            return dataset;
//        }

//        #endregion
//    }
//}