namespace UnitTestsUsingAZDFTestFrameWrk.TestData
{
    /// <summary>
    /// Provides mock cash account data for testing.
    /// </summary>
    public static class MockCashAccountDataProvider
    {
        /// <summary>
        /// Creates mock cash account data for testing.
        /// </summary>
        public static List<Dictionary<string, object>> CreateMockCashAccountData()
        {
            return
            [
                new()
                {
                    { "AccountId", "CASH001" },
                    { "AccountType", "Cash" },
                    { "ModelId", null! },
                    { "AccountName", "Cash Account 1" },
                    { "Balance", 10000.00m },
                    { "LastUpdated", DateTime.UtcNow.AddDays(-5) }
                },
                new()
                {
                    { "AccountId", "CASH002" },
                    { "AccountType", "Cash" },
                    { "ModelId", "" },
                    { "AccountName", "Cash Account 2" },
                    { "Balance", 25000.00m },
                    { "LastUpdated", DateTime.UtcNow.AddDays(-3) }
                },
                new()
                {
                    { "AccountId", "INV001" },
                    { "AccountType", "Investment" },
                    { "ModelId", "MDL001" },
                    { "AccountName", "Investment Account 1" },
                    { "Balance", 50000.00m },
                    { "LastUpdated", DateTime.UtcNow.AddDays(-2) }
                },
                new()
                {
                    { "AccountId", "CASH003" },
                    { "AccountType", "Cash" },
                    { "ModelId", "MDL002" },
                    { "AccountName", "Cash Account with Model" },
                    { "Balance", 15000.00m },
                    { "LastUpdated", DateTime.UtcNow.AddDays(-1) }
                }
            ];
        }

        /// <summary>
        /// Filters cash accounts that don't have a model assigned.
        /// </summary>
        public static List<Dictionary<string, object>> FilterCashAccountsWithoutModel(
            List<Dictionary<string, object>> data)
        {
            return data.Where(account =>
                account.ContainsKey("AccountType") &&
                account["AccountType"]?.ToString()?.Equals("Cash", StringComparison.OrdinalIgnoreCase) == true &&
                account.ContainsKey("ModelId") &&
                (account["ModelId"] == null || string.IsNullOrWhiteSpace(account["ModelId"]?.ToString()))
            ).ToList();
        }
    }
}