using System.Text.Json;
using UnitTestsUsingAZDFTestFrameWrk.Classes;

namespace UnitTestsUsingAZDFTestFrameWrk.Helpers
{
    internal static class CopyActivitySimulator
    {
        public static Dictionary<string, object> CreateMockPipelineParameters()
        {
            return new Dictionary<string, object>
            {
                { "environment", "dev" },
                { "watermarkColumn", "LastModifiedDate" },
                { "watermarkValue", DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-ddTHH:mm:ssZ") }
            };
        }

        public static CopyActivityExecutionResultBase SimulateCopyActivity(
            JsonElement activity,
            List<Dictionary<string, object>> sourceData)
        {
            var result = new CopyActivityExecutionResultBase
            {
                Success = true,
                StartTime = DateTime.UtcNow
            };

            try
            {
                // Simulate reading from source
                result.RowsRead = sourceData.Count;

                // Simulate data transformation/mapping
                var typeProperties = activity.GetProperty("typeProperties");
                List<Dictionary<string, object>> copiedData;

                if (typeProperties.TryGetProperty("translator", out var translator))
                {
                    copiedData = ApplyColumnMappings(sourceData, translator);
                }
                else
                {
                    copiedData = sourceData.Select(record => new Dictionary<string, object>(record)).ToList();
                }

                // Simulate writing to sink
                result.RowsCopied = copiedData.Count;
                result.CopiedData = copiedData;

                // Simulate processing time
                Thread.Sleep(100);

                result.EndTime = DateTime.UtcNow;
                result.Duration = result.EndTime - result.StartTime;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.EndTime = DateTime.UtcNow;
                result.Duration = result.EndTime - result.StartTime;
            }

            return result;
        }

        public static List<Dictionary<string, object>> ApplyColumnMappings(
            List<Dictionary<string, object>> sourceData,
            JsonElement translator)
        {
            // For now, return data as-is
            // In a real implementation, parse translator and apply mappings
            return sourceData.Select(record => new Dictionary<string, object>(record)).ToList();
        }

        public static void ValidateDataIntegrity(
            List<Dictionary<string, object>> sourceData,
            List<Dictionary<string, object>> copiedData)
        {
            for (int i = 0; i < sourceData.Count; i++)
            {
                var sourceRecord = sourceData[i];
                var copiedRecord = copiedData[i];

                foreach (var key in sourceRecord.Keys)
                {
                    Assert.IsTrue(copiedRecord.ContainsKey(key),
                        $"Record {i} missing field '{key}'");
                    Assert.AreEqual(sourceRecord[key], copiedRecord[key],
                        $"Record {i} field '{key}' mismatch");
                }
            }
        }
    }
}