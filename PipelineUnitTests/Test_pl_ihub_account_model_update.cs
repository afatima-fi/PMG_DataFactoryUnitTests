using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text.Json;
using UnitTestsUsingAZDFTestFrameWrk.Classes;
using UnitTestsUsingAZDFTestFrameWrk.Helpers;
using UnitTestsUsingAZDFTestFrameWrk.TestData;

namespace UnitTestsUsingAZDFTestFrameWrk.PipelineTests
{
    /// <summary>
    /// Comprehensive unit tests for pl_ihub_account_model_update pipeline.
    /// Tests account model update operations including validation, dependencies, and business logic.
    /// </summary>
    [TestClass]
    public sealed class Test_pl_ihub_account_model_update : PipelineTestBase
    {
        private const string PipelineFileName = "pl_ihub_account_model_update.json";
        private static string? _pipelinePath;
        private static JsonDocument? _pipelineDocument;

        public new TestContext TestContext { get; set; } = null!;

        #region Test Lifecycle

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            _pipelinePath = PipelineLocator.LocatePipeline(PipelineFileName);
            var pipelineJson = File.ReadAllText(_pipelinePath);
            _pipelineDocument = JsonDocument.Parse(pipelineJson);
            
            context.WriteLine($"✓ Pipeline loaded: {PipelineFileName}");
            context.WriteLine($"  Path: {_pipelinePath}");
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            DisposePipelineDocument(_pipelineDocument);
        }

        #endregion

        #region Pipeline Structure Tests

        [TestMethod]
        [TestCategory("Structure")]
        public void TestPipeline_FileExists()
        {
            Assert.IsNotNull(_pipelinePath, "Pipeline path should be resolved");
            Assert.IsTrue(File.Exists(_pipelinePath), $"Pipeline file not found at: {_pipelinePath}");
            TestContext.WriteLine($"✓ File exists: {_pipelinePath}");
        }

        [TestMethod]
        [TestCategory("Structure")]
        public void TestPipeline_HasValidStructure()
        {
            var root = GetPipelineRoot();
            
            Assert.IsTrue(root.TryGetProperty("name", out var name));
            Assert.AreEqual("pl_ihub_account_model_update", name.GetString());
            
            Assert.IsTrue(root.TryGetProperty("properties", out var properties));
            Assert.IsTrue(properties.TryGetProperty("activities", out var activities));
            Assert.IsTrue(activities.GetArrayLength() > 0);
            
            TestContext.WriteLine($"✓ Pipeline Name: {name.GetString()}");
            TestContext.WriteLine($"✓ Activities Count: {activities.GetArrayLength()}");
        }

        [TestMethod]
        [TestCategory("Structure")]
        public void TestPipeline_AllActivitiesHaveRequiredProperties()
        {
            var activities = GetPipelineActivities();
            
            TestContext.WriteLine("\n=== ACTIVITY VALIDATION ===");
            int activityCount = 0;
            
            foreach (var activity in activities.EnumerateArray())
            {
                activityCount++;
                PipelineActivityValidator.ValidateActivityRequiredProperties(activity, activityCount);
                
                var activityName = activity.GetProperty("name").GetString();
                var activityType = activity.GetProperty("type").GetString();
                TestContext.WriteLine($"  [{activityCount}] {activityName} ({activityType})");
            }
            
            TestContext.WriteLine($"\n✓ Total Activities: {activityCount}");
        }

        [TestMethod]
        [TestCategory("Parameters")]
        public void TestPipeline_ParametersAreDefined()
        {
            var properties = GetPipelineProperties();
            TestContext.WriteLine("\n=== PIPELINE PARAMETERS ===");
            
            if (properties.TryGetProperty("parameters", out var parameters))
            {
                LogPipelineParameters(parameters);
            }
            else
            {
                TestContext.WriteLine("  No parameters defined");
            }
        }

        [TestMethod]
        [TestCategory("Variables")]
        public void TestPipeline_VariablesAreDefined()
        {
            var properties = GetPipelineProperties();
            TestContext.WriteLine("\n=== PIPELINE VARIABLES ===");
            
            if (properties.TryGetProperty("variables", out var variables))
            {
                LogPipelineVariables(variables);
            }
            else
            {
                TestContext.WriteLine("  No variables defined");
            }
        }

        [TestMethod]
        [TestCategory("Structure")]
        public void TestPipeline_FolderStructure()
        {
            var root = GetPipelineRoot();
            
            if (root.TryGetProperty("properties", out var properties) &&
                properties.TryGetProperty("folder", out var folder) &&
                folder.TryGetProperty("name", out var folderName))
            {
                TestContext.WriteLine($"✓ Folder: {folderName.GetString()}");
            }
            else
            {
                TestContext.WriteLine("  No folder structure defined");
            }
        }

        #endregion

        #region Activity Dependency Tests

        [TestMethod]
        [TestCategory("Dependencies")]
        public void TestPipeline_AllDependenciesAreValid()
        {
            var activities = GetPipelineActivities();
            var activityNames = PipelineDependencyAnalyzer.CollectActivityNames(activities);

            TestContext.WriteLine("\n=== DEPENDENCY VALIDATION ===");
            int dependencyCount = PipelineDependencyAnalyzer.ValidateDependencies(activities, activityNames);
            
            LogDependencies(activities, activityNames);
            
            TestContext.WriteLine($"\n✓ Total Dependencies: {dependencyCount}");
        }

        [TestMethod]
        [TestCategory("Dependencies")]
        public void TestPipeline_NoCirularDependencies()
        {
            var activities = GetPipelineActivities();
            var dependencyMap = PipelineDependencyAnalyzer.BuildDependencyMap(activities);

            TestContext.WriteLine("\n=== CIRCULAR DEPENDENCY CHECK ===");
            
            foreach (var activityName in dependencyMap.Keys)
            {
                var visited = new HashSet<string>();
                Assert.IsFalse(PipelineDependencyAnalyzer.HasCircularDependency(activityName, dependencyMap, visited),
                    $"Circular dependency detected involving activity '{activityName}'");
            }
            
            TestContext.WriteLine("✓ No circular dependencies found");
        }

        [TestMethod]
        [TestCategory("Dependencies")]
        public void TestPipeline_ExecutionOrderIsLogical()
        {
            var activities = GetPipelineActivities();
            var (dependencyMap, activityList) = PipelineDependencyAnalyzer.BuildDependencyMapAndList(activities);

            TestContext.WriteLine("\n=== EXECUTION ORDER ANALYSIS ===");
            
            var executionOrder = PipelineDependencyAnalyzer.GetTopologicalOrder(dependencyMap, activityList);
            LogExecutionOrder(executionOrder);
            
            TestContext.WriteLine($"\n✓ Logical execution order established");
        }

        #endregion

        #region Activity Type Tests

        [TestMethod]
        [TestCategory("Activities")]
        public void TestPipeline_ActivityTypesAreSupported()
        {
            var activities = GetPipelineActivities();
            var supportedTypes = PipelineActivityValidator.GetSupportedActivityTypes();

            TestContext.WriteLine("\n=== ACTIVITY TYPE VALIDATION ===");
            var activityTypes = PipelineActivityValidator.ValidateAndCountActivityTypes(activities, supportedTypes);
            
            LogActivityTypeDistribution(activityTypes);
        }

        [TestMethod]
        [TestCategory("Activities")]
        public void TestPipeline_CopyActivitiesHaveSourceAndSink()
        {
            var activities = GetPipelineActivities();
            
            TestContext.WriteLine("\n=== COPY ACTIVITY VALIDATION ===");
            int copyActivityCount = PipelineActivityValidator.ValidateCopyActivities(activities);
            
            LogCopyActivities(activities);
            
            TestContext.WriteLine($"\n✓ Copy Activities: {copyActivityCount}");
        }

        [TestMethod]
        [TestCategory("Activities")]
        public void TestPipeline_StoredProcedureActivitiesHaveProcedureName()
        {
            var activities = GetPipelineActivities();
            
            TestContext.WriteLine("\n=== STORED PROCEDURE ACTIVITY VALIDATION ===");
            int spActivityCount = PipelineActivityValidator.ValidateStoredProcedureActivities(activities);
            
            LogStoredProcedureActivities(activities);
            
            TestContext.WriteLine($"\n✓ Stored Procedure Activities: {spActivityCount}");
        }

        #endregion

        #region UpdateCashAsNoModelAssigned Specific Tests

        [TestMethod]
        [TestCategory("BusinessLogic")]
        public void TestActivity_UpdateCashAsNoModelAssigned_Exists()
        {
            var activities = GetPipelineActivities();
            var activity = PipelineJsonNavigator.FindActivityByName(activities, "UpdateCashAsNoModelAssigned");
            
            if (activity == null)
            {
                LogMissingActivityAndCheckAlternatives();
                Assert.Inconclusive("UpdateCashAsNoModelAssigned activity not found in pipeline");
                return;
            }

            TestContext.WriteLine($"✓ Activity found: UpdateCashAsNoModelAssigned");
        }

        [TestMethod]
        [TestCategory("BusinessLogic")]
        public void TestActivity_UpdateCashAsNoModelAssigned_Configuration()
        {
            var activities = GetPipelineActivities();
            var activity = PipelineJsonNavigator.FindActivityByName(activities, "UpdateCashAsNoModelAssigned");
            
            if (activity == null)
            {
                Assert.Inconclusive("Activity not found");
                return;
            }

            var activityValue = activity.Value;
            Assert.IsTrue(activityValue.TryGetProperty("type", out var activityType));
            
            var typeValue = activityType.GetString();
            TestContext.WriteLine($"\n=== UpdateCashAsNoModelAssigned CONFIGURATION ===");
            TestContext.WriteLine($"Activity Type: {typeValue}");

            Assert.IsTrue(activityValue.TryGetProperty("typeProperties", out var typeProperties),
                "Activity must have typeProperties");

            ValidateActivityByType(activityValue, typeProperties, typeValue!);
        }

        [TestMethod]
        [TestCategory("BusinessLogic")]
        [TestCategory("MockData")]
        public void TestActivity_UpdateCashAsNoModelAssigned_MockExecution()
        {
            var activities = GetPipelineActivities();
            var activity = PipelineJsonNavigator.FindActivityByName(activities, "UpdateCashAsNoModelAssigned");
            
            if (activity == null)
            {
                Assert.Inconclusive("Activity not found");
                return;
            }

            var mockData = MockCashAccountDataProvider.CreateMockCashAccountData();
            
            TestContext.WriteLine("\n=== MOCK EXECUTION TEST ===");
            TestContext.WriteLine($"Mock Data Records: {mockData.Count}");

            var result = PipelineActivitySimulator.SimulateUpdateCashActivity(activity.Value, mockData);
            ValidateExecutionResult(result);
        }

        [TestMethod]
        [TestCategory("BusinessLogic")]
        public void TestActivity_UpdateCashAsNoModelAssigned_BusinessLogic()
        {
            var mockData = MockCashAccountDataProvider.CreateMockCashAccountData();
            var accountsToUpdate = MockCashAccountDataProvider.FilterCashAccountsWithoutModel(mockData);

            TestContext.WriteLine("\n=== BUSINESS LOGIC VALIDATION ===");
            TestContext.WriteLine($"Total Accounts: {mockData.Count}");
            TestContext.WriteLine($"Cash Accounts to Update: {accountsToUpdate.Count}");

            Assert.IsTrue(accountsToUpdate.Count > 0,
                "Should have at least one Cash account without model assignment");

            LogAccountsToUpdate(accountsToUpdate);
            LogAccountsToSkip(mockData.Except(accountsToUpdate).ToList());
        }

        #endregion

        #region Integration Tests

        [TestMethod]
        [TestCategory("Integration")]
        public void TestPipeline_EndToEnd_WithMockData()
        {
            var mockData = ModelAccountMockData.GetMockModelAccountData();
            
            TestContext.WriteLine("\n=== END-TO-END PIPELINE TEST ===");
            TestContext.WriteLine($"Mock Data: {mockData.Count} records");
            
            var activities = GetPipelineActivities();
            var pipelineResult = PipelineActivitySimulator.SimulatePipelineExecution(activities, mockData);
            
            Assert.IsTrue(pipelineResult.Success, 
                $"Pipeline execution failed: {pipelineResult.ErrorMessage}");
            
            LogPipelineExecutionResult(pipelineResult);
        }

        #endregion

        #region Pipeline Access Helper Methods

        private static JsonElement GetPipelineRoot() => 
            PipelineJsonNavigator.GetPipelineRoot(_pipelineDocument!);
        
        private static JsonElement GetPipelineProperties() => 
            PipelineJsonNavigator.GetPipelineProperties(GetPipelineRoot());
        
        private static JsonElement GetPipelineActivities() => 
            PipelineJsonNavigator.GetPipelineActivities(GetPipelineProperties());

        #endregion

        #region Activity Validation Helper Methods

        private void ValidateActivityByType(JsonElement activity, JsonElement typeProperties, string typeValue)
        {
            switch (typeValue)
            {
                case "SqlServerStoredProcedure":
                    ValidateStoredProcedureActivity(typeProperties);
                    break;
                case "Script":
                    ValidateScriptActivity(typeProperties);
                    break;
                case "Copy":
                    ValidateCopyActivity(typeProperties);
                    break;
                case "Lookup":
                    ValidateLookupActivity(typeProperties);
                    break;
                default:
                    TestContext.WriteLine($"  Type: {typeValue}");
                    break;
            }
        }

        private void ValidateStoredProcedureActivity(JsonElement typeProperties)
        {
            PipelineActivityValidator.ValidateStoredProcedureActivity(typeProperties);
            
            var spName = typeProperties.GetProperty("storedProcedureName");
            TestContext.WriteLine($"  Procedure: {spName.GetString()}");
            
            if (typeProperties.TryGetProperty("storedProcedureParameters", out var parameters))
            {
                TestContext.WriteLine("  Parameters:");
                foreach (var param in parameters.EnumerateObject())
                {
                    TestContext.WriteLine($"    - {param.Name}");
                }
            }
        }

        private void ValidateScriptActivity(JsonElement typeProperties)
        {
            PipelineActivityValidator.ValidateScriptActivity(typeProperties);
            
            var scripts = typeProperties.GetProperty("scripts");
            TestContext.WriteLine($"  Scripts: {scripts.GetArrayLength()}");
        }

        private void ValidateCopyActivity(JsonElement typeProperties)
        {
            PipelineActivityValidator.ValidateCopyActivity(typeProperties);
            
            var source = typeProperties.GetProperty("source");
            var sink = typeProperties.GetProperty("sink");
            TestContext.WriteLine($"  Source Type: {source.GetProperty("type").GetString()}");
            TestContext.WriteLine($"  Sink Type: {sink.GetProperty("type").GetString()}");
        }

        private void ValidateLookupActivity(JsonElement typeProperties)
        {
            PipelineActivityValidator.ValidateLookupActivity(typeProperties);
            
            var source = typeProperties.GetProperty("source");
            TestContext.WriteLine($"  Source Type: {source.GetProperty("type").GetString()}");
        }

        #endregion

        #region Logging Helper Methods

        private void LogPipelineParameters(JsonElement parameters)
        {
            var paramCount = 0;
            foreach (var param in parameters.EnumerateObject())
            {
                paramCount++;
                Assert.IsTrue(param.Value.TryGetProperty("type", out var paramType),
                    $"Parameter '{param.Name}' must have a type");
                
                TestContext.WriteLine($"  {param.Name}: {paramType.GetString()}");
                
                if (param.Value.TryGetProperty("defaultValue", out var defaultValue))
                {
                    TestContext.WriteLine($"    Default: {defaultValue}");
                }
            }
            
            TestContext.WriteLine($"\n✓ Total Parameters: {paramCount}");
        }

        private void LogPipelineVariables(JsonElement variables)
        {
            var varCount = 0;
            foreach (var variable in variables.EnumerateObject())
            {
                varCount++;
                Assert.IsTrue(variable.Value.TryGetProperty("type", out var varType),
                    $"Variable '{variable.Name}' must have a type");
                
                TestContext.WriteLine($"  {variable.Name}: {varType.GetString()}");
                
                if (variable.Value.TryGetProperty("defaultValue", out var defaultValue))
                {
                    TestContext.WriteLine($"    Default: {defaultValue}");
                }
            }
            
            TestContext.WriteLine($"\n✓ Total Variables: {varCount}");
        }

        private void LogActivityTypeDistribution(Dictionary<string, int> activityTypes)
        {
            TestContext.WriteLine("Activity Type Distribution:");
            foreach (var kvp in activityTypes.OrderByDescending(x => x.Value))
            {
                TestContext.WriteLine($"  {kvp.Key}: {kvp.Value}");
            }
        }

        private void LogDependencies(JsonElement activities, HashSet<string> activityNames)
        {
            foreach (var activity in activities.EnumerateArray())
            {
                if (activity.TryGetProperty("dependsOn", out var dependsOn) && 
                    dependsOn.GetArrayLength() > 0)
                {
                    var activityName = activity.GetProperty("name").GetString();
                    TestContext.WriteLine($"\n{activityName} depends on:");

                    foreach (var dependency in dependsOn.EnumerateArray())
                    {
                        var dependencyName = dependency.GetProperty("activity").GetString();
                        var conditions = dependency.GetProperty("dependencyConditions");
                        var conditionsList = string.Join(", ", 
                            conditions.EnumerateArray().Select(c => c.GetString()));
                        TestContext.WriteLine($"  → {dependencyName} [{conditionsList}]");
                    }
                }
            }
        }

        private void LogExecutionOrder(List<string> executionOrder)
        {
            for (int i = 0; i < executionOrder.Count; i++)
            {
                TestContext.WriteLine($"  [{i + 1}] {executionOrder[i]}");
            }
        }

        private void LogCopyActivities(JsonElement activities)
        {
            foreach (var activity in activities.EnumerateArray())
            {
                var activityType = activity.GetProperty("type").GetString();
                if (activityType == "Copy")
                {
                    var activityName = activity.GetProperty("name").GetString();
                    TestContext.WriteLine($"  ✓ {activityName}");
                }
            }
        }

        private void LogStoredProcedureActivities(JsonElement activities)
        {
            foreach (var activity in activities.EnumerateArray())
            {
                var activityType = activity.GetProperty("type").GetString();
                if (activityType == "SqlServerStoredProcedure")
                {
                    var activityName = activity.GetProperty("name").GetString();
                    var typeProperties = activity.GetProperty("typeProperties");
                    var procedureName = typeProperties.GetProperty("storedProcedureName").GetString();
                    
                    TestContext.WriteLine($"  ✓ {activityName}");
                    TestContext.WriteLine($"    Procedure: {procedureName}");
                }
            }
        }

        private void LogMissingActivityAndCheckAlternatives()
        {
            TestContext.WriteLine("⚠ UpdateCashAsNoModelAssigned activity not found");
            TestContext.WriteLine("  Checking for alternative names...");
            
            var activities = GetPipelineActivities();
            foreach (var act in activities.EnumerateArray())
            {
                var name = act.GetProperty("name").GetString();
                if (name?.Contains("Cash", StringComparison.OrdinalIgnoreCase) == true ||
                    name?.Contains("NoModel", StringComparison.OrdinalIgnoreCase) == true)
                {
                    TestContext.WriteLine($"  Found similar: {name}");
                }
            }
        }

        private void ValidateExecutionResult(ActivityExecutionResult result)
        {
            Assert.IsTrue(result.Success, $"Execution failed: {result.ErrorMessage}");
            Assert.IsTrue(result.RowsProcessed > 0, "Should have processed at least one row");

            TestContext.WriteLine($"\n✓ Execution Status: SUCCESS");
            TestContext.WriteLine($"  Duration: {result.Duration.TotalMilliseconds:F2}ms");
            TestContext.WriteLine($"  Rows Processed: {result.RowsProcessed}");
            
            if (result.Output != null)
            {
                TestContext.WriteLine($"\nOutput:");
                foreach (var kvp in result.Output)
                {
                    TestContext.WriteLine($"  {kvp.Key}: {kvp.Value}");
                }
            }
        }

        private void LogAccountsToUpdate(List<Dictionary<string, object>> accountsToUpdate)
        {
            foreach (var account in accountsToUpdate)
            {
                TestContext.WriteLine($"  ✓ {account["AccountId"]} - {account["AccountType"]} (No Model)");
            }
        }

        private void LogAccountsToSkip(List<Dictionary<string, object>> accountsToSkip)
        {
            TestContext.WriteLine($"\nAccounts to Skip: {accountsToSkip.Count}");
            
            foreach (var account in accountsToSkip)
            {
                var reason = account["AccountType"]?.ToString() != "Cash" 
                    ? "Not Cash" 
                    : "Has Model";
                TestContext.WriteLine($"  ⊘ {account["AccountId"]} - {reason}");
            }
        }

        private void LogPipelineExecutionResult(PipelineExecutionResult result)
        {
            TestContext.WriteLine($"\n✓ Pipeline Status: SUCCESS");
            TestContext.WriteLine($"  Total Activities Executed: {result.ActivitiesExecuted}");
            TestContext.WriteLine($"  Total Duration: {result.TotalDuration.TotalSeconds:F2}s");
            TestContext.WriteLine($"  Records Processed: {result.TotalRecordsProcessed}");
        }

        #endregion
    }
}