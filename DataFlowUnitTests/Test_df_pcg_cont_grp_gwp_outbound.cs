using System.Text.Json;
using Microsoft.Azure.Management.DataFactory.Models;
using UnitTestsUsingAZDFTestFrameWrk.TestData;
using UnitTestsUsingAZDFTestFrameWrk.PipelineTests;
using UnitTestsUsingAZDFTestFrameWrk.Helpers;

namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTests
{
    /// <summary>
    /// Unit tests for Azure Data Factory Data Flow: df_pcg_cont_grp_gwp_outbound.
    /// Tests contingent group account outbound data export to GWP.
    /// This is a pass-through data flow (source → sink only, no transformations).
    /// Source: Stored procedure iHUBGWPCONT_PCG_AccountGroupOutboundData
    /// Sink: CSV file in blob storage with CONT format
    /// </summary>
    [TestClass]
    public sealed class Test_df_pcg_cont_grp_gwp_outbound : DataFlowTestBase
    {
        private const string DataFlowFileName = "df_pcg_cont_grp_gwp_outbound.json";
        private static string? _dataFlowPath;
        private static JsonDocument? _dataFlowDocument;

        // Official framework objects
        private static DataFlowResource? _dataFlowResource;
        private static MappingDataFlow? _mappingDataFlow;

        public new TestContext TestContext { get; set; } = null!;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            var dataFlowDirectory = "C:\\Asma\\Databaseprojects\\Dev07072025\\AzureWorkload_A00008\\App\\PMG_ADF\\dataflow";
            _dataFlowPath = Path.Combine(dataFlowDirectory, DataFlowFileName);

            if (File.Exists(_dataFlowPath))
            {
                var dataFlowJson = File.ReadAllText(_dataFlowPath);
                _dataFlowDocument = JsonDocument.Parse(dataFlowJson);

                try
                {
                    _dataFlowResource = DataFlowTestHelper.LoadDataFlowFromFile(_dataFlowPath);
                    _mappingDataFlow = DataFlowTestHelper.LoadMappingDataFlow(_dataFlowPath);

                    context.WriteLine($"✓ Successfully loaded data flow: {DataFlowFileName}");
                    context.WriteLine($"  Type: Pass-through (no transformations)");
                }
                catch (Exception ex)
                {
                    context.WriteLine($"⚠ Warning: Could not load with official framework: {ex.Message}");
                }
            }
            else
            {
                context.WriteLine($"❌ Data flow file not found: {_dataFlowPath}");
            }
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            DisposePipelineDocument(_dataFlowDocument);
            _dataFlowResource = null;
            _mappingDataFlow = null;
        }

        #region Structure Tests

        [TestMethod]
        [TestCategory("Structure")]
        public void TestDataFlow_FileExists()
        {
            Assert.IsNotNull(_dataFlowPath);
            Assert.IsTrue(File.Exists(_dataFlowPath));
            TestContext.WriteLine($"✓ File: {_dataFlowPath}");
        }

        [TestMethod]
        [TestCategory("Structure")]
        public void TestDataFlow_HasValidStructure()
        {
            var root = GetDataFlowRoot();
            ValidateBasicDataFlowStructure(root, "df_pcg_cont_grp_gwp_outbound", TestContext);
        }

        [TestMethod]
        [TestCategory("Structure")]
        public void TestDataFlow_FolderLocation_IsCorrect()
        {
            var root = GetDataFlowRoot();
            Assert.IsTrue(root.TryGetProperty("properties", out var properties));
            Assert.IsTrue(properties.TryGetProperty("folder", out var folder));
            Assert.IsTrue(folder.TryGetProperty("name", out var folderName));

            Assert.AreEqual("Accounts/Egress", folderName.GetString());
            TestContext.WriteLine($"✓ Folder: Accounts/Egress");
        }

        #endregion

        #region Parameter Tests

        [TestMethod]
        [TestCategory("Parameters")]
        public void TestDataFlow_AllParametersDefined()
        {
            var root = GetDataFlowRoot();
            var scriptText = GetScriptText(root);

            var expectedParams = new[]
            {
                "contFileName",
                "blobContainerAccounts", 
                "RunId",
                "blobContainerSubfolder",
                "gwpFolder"
            };

            TestContext.WriteLine("\n=== PARAMETER VALIDATION ===");
            foreach (var param in expectedParams)
            {
                Assert.IsTrue(scriptText.Contains($"{param} as string"), 
                    $"Parameter '{param}' should be defined");
                TestContext.WriteLine($"  ✓ {param}");
            }
        }

        [TestMethod]
        [TestCategory("Parameters")]
        public void TestDataFlow_RunIdParameter_MappedToStoredProcedure()
        {
            var root = GetDataFlowRoot();
            var scriptText = GetScriptText(root);

            Assert.IsTrue(scriptText.Contains("'@p_runId' -> (toInteger($RunId))"),
                "RunId parameter should be mapped to @p_runId stored procedure parameter");
            
            TestContext.WriteLine("✓ RunId parameter correctly mapped to @p_runId");
            TestContext.WriteLine("  Expression: toInteger($RunId)");
        }

        #endregion

        #region Source Tests

        [TestMethod]
        [TestCategory("Source")]
        public void TestDataFlow_Source_DatasetReference()
        {
            Assert.IsTrue(_mappingDataFlow != null);
            
            var sources = DataFlowTestHelper.GetSourceNames(_mappingDataFlow);
            
            TestContext.WriteLine("\n=== SOURCE VALIDATION ===");
            Assert.AreEqual(1, sources.Count, "Should have exactly 1 source");
            Assert.AreEqual("GetContGroupAccountOutboundData", sources[0]);
            
            var source = _mappingDataFlow.Sources.First();
            Assert.AreEqual("ds_ihub_gwp", source.Dataset.ReferenceName);
            
            TestContext.WriteLine($"✓ Source: {source.Name}");
            TestContext.WriteLine($"  Dataset: {source.Dataset.ReferenceName}");
        }

        [TestMethod]
        [TestCategory("Source")]
        public void TestDataFlow_Source_StoredProcedureConfiguration()
        {
            var root = GetDataFlowRoot();
            var scriptText = GetScriptText(root);

            TestContext.WriteLine("\n=== STORED PROCEDURE CONFIGURATION ===");

            // Procedure name
            Assert.IsTrue(scriptText.Contains("procedureName: 'iHUBGWPCONT_PCG_AccountGroupOutboundData'"));
            TestContext.WriteLine("✓ Procedure: iHUBGWPCONT_PCG_AccountGroupOutboundData");

            // Format
            Assert.IsTrue(scriptText.Contains("format: 'procedure'"));
            TestContext.WriteLine("✓ Format: procedure");

            // Result set
            Assert.IsTrue(scriptText.Contains("resultSet: true"));
            TestContext.WriteLine("✓ Result Set: enabled");

            // Isolation level
            Assert.IsTrue(scriptText.Contains("isolationLevel: 'READ_UNCOMMITTED'"));
            TestContext.WriteLine("✓ Isolation Level: READ_UNCOMMITTED");

            // Schema drift
            Assert.IsTrue(scriptText.Contains("allowSchemaDrift: true"));
            TestContext.WriteLine("✓ Allow Schema Drift: true");
        }

        [TestMethod]
        [TestCategory("Source")]
        [TestCategory("Schema")]
        public void TestDataFlow_Source_SchemaHasRequiredCONTColumns()
        {
            var root = GetDataFlowRoot();
            var scriptText = GetScriptText(root);

            var requiredColumns = new[]
            {
                "Last_Name",
                "First_Name", 
                "Uniqueness_Code",
                "Contact_Reference_Code",
                "Is_Client_Flag",
                "Contact_Type_Code",
                "Account_Group_Code"
            };

            TestContext.WriteLine("\n=== REQUIRED CONT COLUMNS ===");
            foreach (var col in requiredColumns)
            {
                Assert.IsTrue(scriptText.Contains($"{col} as string"),
                    $"Required column '{col}' missing from schema");
                TestContext.WriteLine($"  ✓ {col}");
            }
        }

        [TestMethod]
        [TestCategory("Schema")]
        public void TestDataFlow_Source_SchemaColumnCount()
        {
            var root = GetDataFlowRoot();
            var scriptText = GetScriptText(root);

            // Count output columns
            var columnMatches = System.Text.RegularExpressions.Regex.Matches(
                scriptText, @"^\s+(\w+) as string", 
                System.Text.RegularExpressions.RegexOptions.Multiline);

            var columnCount = columnMatches.Count;
            
            TestContext.WriteLine($"\n=== SCHEMA COLUMN COUNT ===");
            TestContext.WriteLine($"Total Columns: {columnCount}");
            
            Assert.IsTrue(columnCount >= 85, 
                "CONT format should have at least 85 columns");
            
            TestContext.WriteLine("✓ Column count validated for CONT format");
        }

        #endregion

        #region Sink Tests

        [TestMethod]
        [TestCategory("Sink")]
        public void TestDataFlow_Sink_LinkedServiceReference()
        {
            Assert.IsTrue(_mappingDataFlow != null);
            
            var sinks = DataFlowTestHelper.GetSinkNames(_mappingDataFlow);
            
            TestContext.WriteLine("\n=== SINK VALIDATION ===");
            Assert.AreEqual(1, sinks.Count, "Should have exactly 1 sink");
            Assert.AreEqual("gwpContGroupAccountOutbounddata", sinks[0]);
            
            TestContext.WriteLine($"✓ Sink: {sinks[0]}");
        }

        [TestMethod]
        [TestCategory("Sink")]
        public void TestDataFlow_Sink_CSVFormatConfiguration()
        {
            var root = GetDataFlowRoot();
            var scriptText = GetScriptText(root);

            TestContext.WriteLine("\n=== CSV FORMAT CONFIGURATION ===");

            // Delimited format
            Assert.IsTrue(scriptText.Contains("format: 'delimited'"));
            TestContext.WriteLine("✓ Format: delimited (CSV)");

            // Comma delimiter
            Assert.IsTrue(scriptText.Contains("columnDelimiter: ','"));
            TestContext.WriteLine("✓ Delimiter: comma");

            // No column headers
            Assert.IsTrue(scriptText.Contains("columnNamesAsHeader: false"));
            TestContext.WriteLine("✓ Column Names As Header: false");
        }

        [TestMethod]
        [TestCategory("Sink")]
        public void TestDataFlow_Sink_CustomHeaderConfiguration()
        {
            var root = GetDataFlowRoot();
            var scriptText = GetScriptText(root);

            TestContext.WriteLine("\n=== CUSTOM HEADER VALIDATION ===");

            // DataType=CONT header
            Assert.IsTrue(scriptText.Contains("DataType=CONT"));
            TestContext.WriteLine("✓ Header includes: DataType=CONT");

            // Label from filename
            Assert.IsTrue(scriptText.Contains("Label="));
            Assert.IsTrue(scriptText.Contains("replace($contFileName, '.csv', '')"));
            TestContext.WriteLine("✓ Label generated from filename (without .csv)");

            // Header array syntax
            Assert.IsTrue(scriptText.Contains("header: ([concat"));
            TestContext.WriteLine("✓ Header configured as array");
        }

        [TestMethod]
        [TestCategory("Sink")]
        public void TestDataFlow_Sink_PartitioningStrategy()
        {
            var root = GetDataFlowRoot();
            var scriptText = GetScriptText(root);

            TestContext.WriteLine("\n=== PARTITIONING STRATEGY ===");

            // Single partition (single file output)
            Assert.IsTrue(scriptText.Contains("partitionBy('hash', 1)"));
            TestContext.WriteLine("✓ Partition Type: hash");
            TestContext.WriteLine("✓ Partition Count: 1 (single file)");

            // Partition file name from parameter
            Assert.IsTrue(scriptText.Contains("partitionFileNames:[($contFileName)]"));
            TestContext.WriteLine("✓ File Name: from $contFileName parameter");
        }

        [TestMethod]
        [TestCategory("Sink")]
        public void TestDataFlow_Sink_FolderPathConfiguration()
        {
            var root = GetDataFlowRoot();
            var scriptText = GetScriptText(root);

            TestContext.WriteLine("\n=== FOLDER PATH CONFIGURATION ===");

            // Container parameter
            Assert.IsTrue(scriptText.Contains("container: ($blobContainerAccounts)"));
            TestContext.WriteLine("✓ Container: $blobContainerAccounts");

            // Folder path concatenation
            Assert.IsTrue(scriptText.Contains("folderPath: (concat($gwpFolder,$blobContainerSubfolder))"));
            TestContext.WriteLine("✓ Folder Path: concat($gwpFolder, $blobContainerSubfolder)");
        }

        #endregion

        #region Transformation Tests

        [TestMethod]
        [TestCategory("Transformations")]
        public void TestDataFlow_NoTransformations_PassThrough()
        {
            Assert.IsTrue(_mappingDataFlow != null);
            
            var transformations = DataFlowTestHelper.GetTransformationNames(_mappingDataFlow);
            
            TestContext.WriteLine("\n=== TRANSFORMATION VALIDATION ===");
            TestContext.WriteLine($"Transformation Count: {transformations.Count}");
            
            Assert.AreEqual(0, transformations.Count,
                "This is a pass-through data flow and should have NO transformations");
            
            TestContext.WriteLine("✓ Confirmed: Pass-through flow (source → sink only)");
        }

        #endregion

        #region Integration Tests

        [TestMethod]
        [TestCategory("Integration")]
        [TestCategory("MockData")]
        public void TestDataFlow_WithMockData_PassThroughExecution()
        {
            var mockData = GwpContingentGroupMockData.GetMockContAccountData();
            var dataFlowDefinition = GetDataFlowRoot();

            TestContext.WriteLine("\n=== PASS-THROUGH EXECUTION TEST ===");
            TestContext.WriteLine($"Mock Records: {mockData.Count}");

            var result = DataFlowSimulator.SimulateDataFlow(dataFlowDefinition, mockData);

            Assert.IsTrue(result.Success, $"Execution failed: {result.ErrorMessage}");
            Assert.AreEqual(mockData.Count, result.TransformedData.Count,
                "Pass-through should preserve all input records");

            TestContext.WriteLine($"✓ Status: SUCCESS");
            TestContext.WriteLine($"  Input: {result.InputRowCount}");
            TestContext.WriteLine($"  Output: {result.OutputRowCount}");
            TestContext.WriteLine($"  Duration: {result.Duration.TotalMilliseconds:F2}ms");
        }

        [TestMethod]
        [TestCategory("Integration")]
        [TestCategory("Schema")]
        public void TestDataFlow_OutputSchema_ValidatesCONTFormat()
        {
            var mockData = GwpContingentGroupMockData.GetMockContAccountData();
            var dataFlowDefinition = GetDataFlowRoot();

            var result = DataFlowSimulator.SimulateDataFlow(dataFlowDefinition, mockData);
            
            Assert.IsTrue(result.Success);
            Assert.IsTrue(result.TransformedData.Count > 0);

            var firstRow = result.TransformedData[0];

            TestContext.WriteLine("\n=== OUTPUT SCHEMA VALIDATION ===");
            TestContext.WriteLine($"Total Columns: {firstRow.Count}");

            var requiredColumns = new[]
            {
                "Last_Name", "First_Name", "Uniqueness_Code",
                "Contact_Reference_Code", "Account_Group_Code"
            };

            foreach (var col in requiredColumns)
            {
                Assert.IsTrue(firstRow.ContainsKey(col), 
                    $"Output missing required column: {col}");
                TestContext.WriteLine($"  ✓ {col}: {firstRow[col]}");
            }
        }

        [TestMethod]
        [TestCategory("Integration")]
        [TestCategory("DataQuality")]
        public void TestDataFlow_DataQuality_RequiredFieldsNotEmpty()
        {
            var mockData = GwpContingentGroupMockData.GetMockContAccountData();
            var dataFlowDefinition = GetDataFlowRoot();

            var result = DataFlowSimulator.SimulateDataFlow(dataFlowDefinition, mockData);

            TestContext.WriteLine("\n=== DATA QUALITY VALIDATION ===");

            var issues = new List<string>();
            int recordCount = 0;

            foreach (var record in result.TransformedData)
            {
                recordCount++;

                // Required fields
                if (string.IsNullOrWhiteSpace(record["Contact_Reference_Code"]?.ToString()))
                    issues.Add($"Record {recordCount}: Missing Contact_Reference_Code");

                if (string.IsNullOrWhiteSpace(record["Account_Group_Code"]?.ToString()))
                    issues.Add($"Record {recordCount}: Missing Account_Group_Code");
            }

            TestContext.WriteLine($"Records Checked: {recordCount}");
            TestContext.WriteLine($"Issues Found: {issues.Count}");

            if (issues.Count > 0)
            {
                foreach (var issue in issues.Take(5))
                    TestContext.WriteLine($"  • {issue}");
            }

            Assert.IsTrue(issues.Count == 0, 
                $"Data quality issues: {issues.Count} records with missing required fields");
        }

        [TestMethod]
        [TestCategory("Performance")]
        public void TestDataFlow_Performance_LargeDataset()
        {
            var largeDataset = GwpContingentGroupMockData.GetLargeContAccountDataset(1000);
            var dataFlowDefinition = GetDataFlowRoot();

            TestContext.WriteLine("\n=== PERFORMANCE TEST ===");
            TestContext.WriteLine($"Dataset Size: {largeDataset.Count}");

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var result = DataFlowSimulator.SimulateDataFlow(dataFlowDefinition, largeDataset);
            stopwatch.Stop();

            TestContext.WriteLine($"Duration: {stopwatch.Elapsed.TotalSeconds:F2}s");
            TestContext.WriteLine($"Throughput: {result.OutputRowCount / stopwatch.Elapsed.TotalSeconds:F0} records/sec");

            Assert.IsTrue(result.Success);
            Assert.IsTrue(stopwatch.Elapsed.TotalSeconds < 30,
                $"Performance issue: {stopwatch.Elapsed.TotalSeconds:F2}s exceeded 30s limit");
        }

        #endregion

        #region Helper Methods

        private static JsonElement GetDataFlowRoot() => _dataFlowDocument!.RootElement;

        private static string GetScriptText(JsonElement root)
        {
            Assert.IsTrue(root.TryGetProperty("properties", out var properties));
            Assert.IsTrue(properties.TryGetProperty("typeProperties", out var typeProperties));
            Assert.IsTrue(typeProperties.TryGetProperty("scriptLines", out var scriptLines));

            return string.Join("\n", 
                scriptLines.EnumerateArray().Select(l => l.GetString() ?? ""));
        }

        #endregion
    }
}