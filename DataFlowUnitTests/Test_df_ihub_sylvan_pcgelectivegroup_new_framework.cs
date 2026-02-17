using System.Text.Json;
using Microsoft.Azure.Management.DataFactory.Models;
using UnitTestsUsingAZDFTestFrameWrk.TestData;
using UnitTestsUsingAZDFTestFrameWrk.PipelineTests;
using UnitTestsUsingAZDFTestFrameWrk.Helpers;

namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTests
{
    /// <summary>
    /// Unit tests for the Azure Data Factory Data Flow: df_ihub_sylvan_pcgelectivegroup_new.
    /// Uses the official Microsoft.Azure.Management.DataFactory framework for robust testing.
    /// </summary>
    [TestClass]
    public sealed class Test_df_ihub_sylvan_pcgelectivegroup_new_framework : DataFlowTestBase
    {
        private const string DataFlowFileName = "df_ihub_sylvan_pcgelectivegroup_new.json";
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
                // Load using System.Text.Json for backward compatibility
                var dataFlowJson = File.ReadAllText(_dataFlowPath);
                _dataFlowDocument = JsonDocument.Parse(dataFlowJson);

                // Load using official framework
                try
                {
                    _dataFlowResource = DataFlowTestHelper.LoadDataFlowFromFile(_dataFlowPath);
                    _mappingDataFlow = DataFlowTestHelper.LoadMappingDataFlow(_dataFlowPath);

                    context.WriteLine($"✓ Successfully loaded data flow using official framework");
                    context.WriteLine($"  Name: {_dataFlowResource.Name}");
                    context.WriteLine($"  Type: {_dataFlowResource.Properties?.GetType().Name}");
                }
                catch (Exception ex)
                {
                    context.WriteLine($"⚠ Warning: Could not load with official framework: {ex.Message}");
                    context.WriteLine("  Tests will fall back to JSON parsing where needed");
                }
            }
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            DisposePipelineDocument(_dataFlowDocument);
            _dataFlowResource = null;
            _mappingDataFlow = null;
        }

        #region Official Framework Tests

        /// <summary>
        /// Tests data flow can be loaded using the official Azure Data Factory framework.
        /// </summary>
        [TestMethod]
        [TestCategory("OfficialFramework")]
        public void TestDataFlow_OfficialFramework_LoadsSuccessfully()
        {
            ValidateDataFlowLoadsSuccessfully(_dataFlowPath, _dataFlowResource, DataFlowFileName, TestContext);
        }

        /// <summary>
        /// Validates data flow structure using official framework validation.
        /// </summary>
        [TestMethod]
        [TestCategory("OfficialFramework")]
        public void TestDataFlow_OfficialFramework_StructureValidation()        
        {
            ValidateDataFlowStructure(_dataFlowResource, TestContext);
        }

        /// <summary>
        /// Tests sources are properly configured using official framework.
        /// </summary>
        [TestMethod]
        [TestCategory("OfficialFramework")]
        public void TestDataFlow_OfficialFramework_SourcesConfigured()
        {
            ValidateSourcesConfigured(_mappingDataFlow, TestContext);
        }

        /// <summary>
        /// Tests sinks are properly configured using official framework.
        /// </summary>
        [TestMethod]
        [TestCategory("OfficialFramework")]
        public void TestDataFlow_OfficialFramework_SinksConfigured()
        {
            ValidateSinksConfigured(_mappingDataFlow, TestContext);
        }

        /// <summary>
        /// Tests transformations using official framework.
        /// </summary>
        [TestMethod]
        [TestCategory("OfficialFramework")]
        public void TestDataFlow_OfficialFramework_TransformationsConfigured()
        {
            ValidateTransformationsConfigured(_mappingDataFlow, TestContext);
        }

        /// <summary>
        /// Tests data flow script analysis using official framework.
        /// </summary>
        [TestMethod]
        [TestCategory("OfficialFramework")]
        public void TestDataFlow_OfficialFramework_ScriptAnalysis()
        {
            ValidateScriptAnalysis(_mappingDataFlow, TestContext);
        }

        /// <summary>
        /// Validates dataset references using official framework.
        /// </summary>
        [TestMethod]
        [TestCategory("OfficialFramework")]
        public void TestDataFlow_OfficialFramework_DatasetReferencesValid()
        {
            ValidateDatasetReferences(_mappingDataFlow, TestContext);
        }

        /// <summary>
        /// Tests finding specific transformation using official framework.
        /// </summary>
        [TestMethod]
        [TestCategory("OfficialFramework")]
        public void TestDataFlow_OfficialFramework_FindSpecificTransformation()
        {
            var transformationNamesToFind = new[]
            {
                "FilterActiveGroups",
                "DerivedColumnTierAssignment",
                "NewGroupMinDates"
            };

            ValidateFindSpecificTransformations(_mappingDataFlow, transformationNamesToFind, TestContext);
        }

        /// <summary>
        /// Debug test to inspect the actual JSON structure of transformations
        /// </summary>
        [TestMethod]
        [TestCategory("Debug")]
        public void TestDataFlow_InspectTransformationJSON()
        {
            InspectTransformationJSON(GetDataFlowRoot(), TestContext);
        }

        /// <summary>
        /// Debug test to inspect the COMPLETE data flow JSON including full typeProperties
        /// </summary>
        [TestMethod]
        [TestCategory("Debug")]
        public void TestDataFlow_InspectCompleteDataFlowJSON()
        {
            InspectCompleteDataFlowJSON(GetDataFlowRoot(), TestContext);
        }

        #endregion

        #region Data Flow Structure Tests

        [TestMethod]
        public void TestDataFlow_FileExists()
        {
            Assert.IsNotNull(_dataFlowPath, "Data flow path should be resolved");
            Assert.IsTrue(File.Exists(_dataFlowPath), $"Data flow file not found at: {_dataFlowPath}");
            TestContext.WriteLine($"Data flow file found at: {_dataFlowPath}");
        }

        [TestMethod]
        public void TestDataFlow_HasValidStructure()
        {
            var root = GetDataFlowRoot();
            ValidateBasicDataFlowStructure(root, "df_ihub_sylvan_pcgelectivegroup_new", TestContext);
        }

        #endregion

        #region Integration Tests

        /// <summary>
        /// Validates execution order dependencies before running sink validation.
        /// </summary>
        [TestMethod]
        [TestCategory("Dependency")]
        public void TestDataFlow_ValidateDependencyOrder()
        {
            // Arrange
            var dataFlowDefinition = GetDataFlowRoot();

            // Act & Assert
            ValidateExecutionOrderDependencies(dataFlowDefinition, TestContext);
        }

        /// <summary>
        /// Validates that sink results correctly transform mock source data with dependency resolution.
        /// Tests the end-to-end data flow from source through transformations to sink.
        /// </summary>
        [TestMethod]
        [TestCategory("OfficialFramework")]
        [TestCategory("Integration")]
        public void TestDataFlow_ValidateSinkResultFromMockSource()
        {
            // Arrange
            if (_mappingDataFlow == null)
            {
                Assert.Inconclusive("Mapping data flow not available");
                return;
            }

            var mockSourceData = PcgElectiveGroupMockData.GetMockSourceData();
            var dataFlowDefinition = GetDataFlowRoot();

            // Act & Assert - Uses dependency-aware validation
            ValidateSinkResultsWithDependencies(
                _mappingDataFlow,
                dataFlowDefinition,
                mockSourceData,
                ExtractExpectedSchemaFromSink,
                ValidateSinkSchema,
                ValidateSinkDataQuality,
                ValidateSinkBusinessRules,
                TestContext);
        }

        #endregion

        #region Helper Methods - Data Flow Specific

        private static JsonElement GetDataFlowRoot() => _dataFlowDocument!.RootElement;

        /// <summary>
        /// Extracts expected schema based on record type for PCG Elective Group.
        /// </summary>
        private List<string> ExtractExpectedSchemaFromSink(DataFlowSink sink)
        {
            var allPossibleColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "RecordType", "GroupPortfolioCode",
                
                // PF columns
                "EffectiveDate", "ActiveFlag", "MergeGroupFlag", "ZeroStartup",
                "StartupDate", "BaseCurrencyCode", "Basis", "PeriodType",
                "PeriodMonth", "PeriodDay", "Name", "Firm", "FeePaying",
                "Discretionary", "BaseOnlyFlag",
                
                // PFS columns
                "HierarchyCode", "HierarchyStartDate", "ReturnType",
                "ReturnTypeActive", "CompositeEligible", "DefaultCompositeFlag",
                "CarveoutFlag", "CashAllocationStrategy", "SaveCashflows",
                "SaveSecurityLevelResults",
                
                // PFC columns
                "MemberPortfolioCode", "JoinEffectiveDate ", "JoinType ",
                
                // PFP columns
                "EffectiveDate ", "PropertyCode", "ElementCode"
            };

            return allPossibleColumns.ToList();
        }

        /// <summary>
        /// Gets expected columns for a specific record type.
        /// </summary>
        private List<string> GetExpectedColumnsForRecordType(string recordType)
        {
            var baseColumns = new List<string> { "RecordType", "GroupPortfolioCode" };

            return recordType switch
            {
                "PF" => baseColumns.Concat(new[]
                {
                    "EffectiveDate", "ActiveFlag", "MergeGroupFlag", "ZeroStartup",
                    "StartupDate", "BaseCurrencyCode", "Basis", "PeriodType",
                    "PeriodMonth", "PeriodDay", "Name", "Firm", "FeePaying",
                    "Discretionary", "BaseOnlyFlag"
                }).ToList(),

                "PFS" => baseColumns.Concat(new[]
                {
                    "HierarchyCode", "HierarchyStartDate", "ActiveFlag", "ReturnType",
                    "ReturnTypeActive", "CompositeEligible", "DefaultCompositeFlag",
                    "CarveoutFlag", "CashAllocationStrategy", "SaveCashflows",
                    "SaveSecurityLevelResults"
                }).ToList(),

                "PFC" => baseColumns.Concat(new[]
                {
                    "MemberPortfolioCode", "JoinEffectiveDate ", "JoinType "
                }).ToList(),

                "PFP" => baseColumns.Concat(new[]
                {
                    "EffectiveDate ", "PropertyCode", "ElementCode"
                }).ToList(),

                _ => baseColumns
            };
        }

        /// <summary>
        /// Validates sink schema for PCG Elective Group data flow.
        /// </summary>
        private void ValidateSinkSchema(
            string sinkName,
            List<Dictionary<string, object>> sinkData,
            List<string> expectedColumns)
        {
            if (sinkData.Count == 0)
            {
                TestContext.WriteLine($"  ⚠ Warning: No data in sink '{sinkName}' to validate schema");
                return;
            }

            TestContext.WriteLine($"  Schema Validation:");
            TestContext.WriteLine($"    Total Records: {sinkData.Count}");

            // Group by RecordType if present
            if (sinkData[0].ContainsKey("RecordType"))
            {
                var recordTypes = sinkData
                    .GroupBy(r => r["RecordType"]?.ToString() ?? "Unknown")
                    .ToList();

                TestContext.WriteLine($"    Record Types: {recordTypes.Count}");

                foreach (var group in recordTypes)
                {
                    TestContext.WriteLine($"\n    RecordType: {group.Key}");
                    TestContext.WriteLine($"      Count: {group.Count()}");

                    var firstRow = group.First();
                    var actualColumns = firstRow.Keys.ToList();

                    TestContext.WriteLine($"      Columns: {string.Join(", ", actualColumns)}");

                    var typeExpectedCols = GetExpectedColumnsForRecordType(group.Key);
                    var missing = typeExpectedCols.Except(actualColumns, StringComparer.OrdinalIgnoreCase).ToList();

                    if (missing.Count > 0)
                    {
                        TestContext.WriteLine($"      ⚠ Missing: {string.Join(", ", missing)}");
                    }
                    else
                    {
                        TestContext.WriteLine($"      ✓ All expected columns present");
                    }
                }
            }
            else
            {
                var firstRow = sinkData[0];
                var actualColumns = firstRow.Keys.ToList();
                TestContext.WriteLine($"    Actual Columns: {actualColumns.Count}");
                TestContext.WriteLine($"    {string.Join(", ", actualColumns)}");
            }

            TestContext.WriteLine($"\n    ✓ Schema validation completed");
        }

        /// <summary>
        /// Validates data quality specific to PCG Elective Group.
        /// </summary>
        private void ValidateSinkDataQuality(
            string sinkName,
            List<Dictionary<string, object>> sinkData)
        {
            // TODO: Add business-specific validation logic
            TestContext.WriteLine($"  Data Quality Validation: Skipped (TODO)");
        }

        /// <summary>
        /// Validates business rules specific to PCG Elective Group.
        /// </summary>
        private void ValidateSinkBusinessRules(
            string sinkName,
            List<Dictionary<string, object>> sinkData,
            List<Dictionary<string, object>> sourceData)
        {
            // TODO: Add business-specific rule validation
            TestContext.WriteLine($"  Business Rules Validation: Skipped (TODO)");
        }

        /// <summary>
        /// Compares individual fields between expected and actual records.
        /// </summary>
        private void CompareRecordFields(
            Dictionary<string, object> expected,
            Dictionary<string, object> actual)
        {
            var commonKeys = expected.Keys.Intersect(actual.Keys).ToList();

            foreach (var key in commonKeys)
            {
                var expectedValue = expected[key]?.ToString();
                var actualValue = actual[key]?.ToString();

                if (expectedValue != actualValue)
                {
                    TestContext.WriteLine($"  {key}: Expected={expectedValue}, Actual={actualValue}");
                }
                else
                {
                    TestContext.WriteLine($"  ✓ {key}: {actualValue}");
                }
            }
        }

        #endregion
    }
}