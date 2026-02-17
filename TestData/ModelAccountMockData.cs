

namespace UnitTestsUsingAZDFTestFrameWrk.TestData
{
    internal static class ModelAccountMockData
    {
        public static List<Dictionary<string, object>> GetMockModelAccountData()
        {
            return CreateMockModelAccountData();
        }
        
        private static List<Dictionary<string, object>> CreateMockModelAccountData()
        {
            return
            [
                new Dictionary<string, object>
                {
                    { "AID", "172699" },
                    { "CID", "4554" },
                    { "BenchmarkID", 1 },
                    { "Portfoliocode", "01800" },
                    { "AssetAllocation", "Equity" },
                    { "Distribution", 50 },
                    { "Strategy", "GTR" },
                    { "Model", "13102_SSM" },
                    { "EagleBenchmarkCode", "INDX15" }
                },
                new Dictionary<string, object>
                {
                    { "AID", "172699" },
                    { "CID", "4554" },
                    { "BenchmarkID", 1 },
                    { "Portfoliocode", "01800" },
                    { "AssetAllocation", "Fixed Income" },
                    { "Distribution", 50 },
                    { "Strategy", "FXDY" },
                    { "Model", "12105_SSM" },
                    { "EagleBenchmarkCode", "INDXBU" }
                }
            ];
        }
    }

}
