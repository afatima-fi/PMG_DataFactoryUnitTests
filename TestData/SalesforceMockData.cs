

namespace UnitTestsUsingAZDFTestFrameWrk.TestData
{
    internal static class SalesforceMockData
    {
        public static List<Dictionary<string, object>> GetMockSalesforceClientData()
        {
            return CreateMockSalesforceClientData();
        }
        private static List<Dictionary<string, object>> CreateMockSalesforceClientData()
        {
            return
            [
                new Dictionary<string, object>
                {
                    { "Id", "001000000000001" },
                    { "Name", "Test Account 1" },
                    { "Type", "Customer" },
                    { "Industry", "Technology" },
                    { "BillingCity", "Seattle" },
                    { "CreatedDate", DateTime.UtcNow.AddDays(-30) }
                },
                new Dictionary<string, object>
                {
                    { "Id", "001000000000002" },
                    { "Name", "Test Account 2" },
                    { "Type", "Partner" },
                    { "Industry", "Finance" },
                    { "BillingCity", "New York" },
                    { "CreatedDate", DateTime.UtcNow.AddDays(-20) }
                },
                new Dictionary<string, object>
                {
                    { "Id", "001000000000003" },
                    { "Name", "Test Account 3" },
                    { "Type", "Customer" },
                    { "Industry", "Healthcare" },
                    { "BillingCity", "Boston" },
                    { "CreatedDate", DateTime.UtcNow.AddDays(-10) }
                }
            ];
        }
    }

}
