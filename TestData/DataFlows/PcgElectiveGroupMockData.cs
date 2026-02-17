namespace UnitTestsUsingAZDFTestFrameWrk.TestData
{
    /// <summary>
    /// Provides mock data for testing the Sylvan PCG Elective Group data flow.
    /// </summary>
    internal static class PcgElectiveGroupMockData
    {

        //"SELECT DISTINCT GroupPortfolioCode, MemberPortfolioCode, MemberPortfolioIPD, MemberPortfolioClearanceDate, GroupPortfolioCodeCreateDate, MemberPortfolioCodeStartDate, MemberPortfolioCodeEndDate, BaseCurrency, ContractCountry, [ALT-INDEX], [ALT-INDEX2], VALUATION FROM   DBO.vNewEGroupAccountRelationship WHERE MemberPortfolioCodeStartDate > '{$PriorAsOfDate}' AND GroupPortfolioCodeCreateDate <= '{$CutoffDatePST}'"
        /// <summary>
        /// Gets mock source data for PCG elective group processing.
        /// Matches the schema from vNewEGroupAccountRelationship view.
        /// </summary>
        public static List<Dictionary<string, object>> GetMockSourceData()
        {
            var today = DateTime.Parse("2024-08-14"); // Matches CutoffDatePST parameter
            var yesterday = DateTime.Parse("2024-08-13"); // Matches PriorAsOfDate parameter

            return
            [
                // Active group with member that started after PriorAsOfDate
                new Dictionary<string, object>
                {
                    { "GroupPortfolioCode", "EPG001" },
                    { "MemberPortfolioCode", "MEM001" },
                    { "MemberPortfolioIPD", DateTime.Parse("2024-08-01") },
                    { "MemberPortfolioClearanceDate", DateTime.Parse("2024-08-02") },
                    { "GroupPortfolioCodeCreateDate", DateTime.Parse("2024-07-15") },
                    { "MemberPortfolioCodeStartDate", DateTime.Parse("2024-08-14") }, // After PriorAsOfDate
                    { "MemberPortfolioCodeEndDate", null! },
                    { "BaseCurrency", "USD" },
                    { "ContractCountry", "US" },
                    { "ALT-INDEX", "RUSSELL3000" },
                    { "ALT-INDEX2", "SP500" },
                    { "VALUATION", "DAILY" }
                },
                new Dictionary<string, object>
                {
                    { "GroupPortfolioCode", "EPG001" },
                    { "MemberPortfolioCode", "MEM002" },
                    { "MemberPortfolioIPD", DateTime.Parse("2024-08-03") },
                    { "MemberPortfolioClearanceDate", DateTime.Parse("2024-08-04") },
                    { "GroupPortfolioCodeCreateDate", DateTime.Parse("2024-07-15") },
                    { "MemberPortfolioCodeStartDate", DateTime.Parse("2024-08-14") },
                    { "MemberPortfolioCodeEndDate", null! },
                    { "BaseCurrency", "USD" },
                    { "ContractCountry", "US" },
                    { "ALT-INDEX", "RUSSELL3000" },
                    { "ALT-INDEX2", "SP500" },
                    { "VALUATION", "DAILY" }
                },
                // Second group
                new Dictionary<string, object>
                {
                    { "GroupPortfolioCode", "EPG002" },
                    { "MemberPortfolioCode", "MEM003" },
                    { "MemberPortfolioIPD", DateTime.Parse("2024-08-05") },
                    { "MemberPortfolioClearanceDate", DateTime.Parse("2024-08-05") }, // Same as IPD
                    { "GroupPortfolioCodeCreateDate", DateTime.Parse("2024-07-20") },
                    { "MemberPortfolioCodeStartDate", DateTime.Parse("2024-08-14") },
                    { "MemberPortfolioCodeEndDate", null! },
                    { "BaseCurrency", "EUR" },
                    { "ContractCountry", "DE" },
                    { "ALT-INDEX", "MSCIWORLD" },
                    { "ALT-INDEX2", "MSCIEUROPE" },
                    { "VALUATION", "MONTHLY" }
                },
                // Third group with multiple currencies
                new Dictionary<string, object>
                {
                    { "GroupPortfolioCode", "EPG003" },
                    { "MemberPortfolioCode", "MEM004" },
                    { "MemberPortfolioIPD", DateTime.Parse("2024-08-07") },
                    { "MemberPortfolioClearanceDate", DateTime.Parse("2024-08-08") },
                    { "GroupPortfolioCodeCreateDate", DateTime.Parse("2024-07-25") },
                    { "MemberPortfolioCodeStartDate", DateTime.Parse("2024-08-14") },
                    { "MemberPortfolioCodeEndDate", null! },
                    { "BaseCurrency", "GBP" },
                    { "ContractCountry", "GB" },
                    { "ALT-INDEX", "FTSE100" },
                    { "ALT-INDEX2", "FTSEALLSHARE" },
                    { "VALUATION", "DAILY" }
                },
                new Dictionary<string, object>
                {
                    { "GroupPortfolioCode", "EPG003" },
                    { "MemberPortfolioCode", "MEM005" },
                    { "MemberPortfolioIPD", DateTime.Parse("2024-08-09") },
                    { "MemberPortfolioClearanceDate", DateTime.Parse("2024-08-10") },
                    { "GroupPortfolioCodeCreateDate", DateTime.Parse("2024-07-25") },
                    { "MemberPortfolioCodeStartDate", DateTime.Parse("2024-08-14") },
                    { "MemberPortfolioCodeEndDate", null! },
                    { "BaseCurrency", "GBP" },
                    { "ContractCountry", "GB" },
                    { "ALT-INDEX", "FTSE100" },
                    { "ALT-INDEX2", "FTSEALLSHARE" },
                    { "VALUATION", "DAILY" }
                }
            ];
        }

        /// <summary>
        /// Gets expected transformed data after data flow processing.
        /// Based on the actual script transformations for Sylvan export.
        /// </summary>
        public static List<Dictionary<string, object>> GetExpectedTransformedData()
        {
            // The data flow produces 4 record types: PF, PFS, PFC, PFP
            // This is a complex union - simplified for testing
            return
            [
                // PF records (one per group)
                new Dictionary<string, object>
                {
                    { "RecordType", "PF" },
                    { "GroupPortfolioCode", "EPG001" },
                    { "EffectiveDate", "19800101" },
                    { "ActiveFlag", "Y" },
                    { "MergeGroupFlag", "Y" },
                    { "ZeroStartup", "N" },
                    { "StartupDate", "20240801" }, // Min IPD
                    { "BaseCurrencyCode", "USD" },
                    { "Basis", "T" },
                    { "PeriodType", "M" },
                    { "PeriodMonth", "" },
                    { "PeriodDay", "" },
                    { "Name", "EPG001" },
                    { "Firm", "PCG" },
                    { "FeePaying", "Y" },
                    { "Discretionary", "Y" },
                    { "BaseOnlyFlag", "Y" }
                },
                // PFS records (3 per group - replicated for hierarchies)
                new Dictionary<string, object>
                {
                    { "RecordType", "PFS" },
                    { "GroupPortfolioCode", "EPG001" },
                    { "HierarchyCode", "MAINPCG" },
                    { "HierarchyStartDate", "20240801" },
                    { "ActiveFlag", "Y" },
                    { "ReturnType", "ACG" },
                    { "ReturnTypeActive", "Y" },
                    { "CompositeEligible", "N" },
                    { "DefaultCompositeFlag", "N" },
                    { "CarveoutFlag", "N" },
                    { "CashAllocationStrategy", "" },
                    { "SaveCashflows", "N" },
                    { "SaveSecurityLevelResults", "N" }
                },
                // PFC records (one per group-member relationship)
                new Dictionary<string, object>
                {
                    { "RecordType", "PFC" },
                    { "GroupPortfolioCode", "EPG001" },
                    { "MemberPortfolioCode", "MEM001" },
                    { "JoinEffectiveDate ", "20240802" } // Note the space in property name
                },
                // PFP records (unpivoted properties)
                new Dictionary<string, object>
                {
                    { "RecordType", "PFP" },
                    { "GroupPortfolioCode", "EPG001" },
                    { "EffectiveDate ", "19800101" }, // Note the space in property name
                    { "PropertyCode", "SF4" },
                    { "ElementCode", "E" }
                },
                new Dictionary<string, object>
                {
                    { "RecordType", "PFP" },
                    { "GroupPortfolioCode", "EPG001" },
                    { "EffectiveDate ", "19800101" },
                    { "PropertyCode", "ALT-INDEX" },
                    { "ElementCode", "RUSSELL3000" }
                },
                new Dictionary<string, object>
                {
                    { "RecordType", "PFP" },
                    { "GroupPortfolioCode", "EPG001" },
                    { "EffectiveDate ", "19800101" },
                    { "PropertyCode", "ALT-INDEX2" },
                    { "ElementCode", "SP500" }
                },
                new Dictionary<string, object>
                {
                    { "RecordType", "PFP" },
                    { "GroupPortfolioCode", "EPG001" },
                    { "EffectiveDate ", "19800101" },
                    { "PropertyCode", "VALUATION" },
                    { "ElementCode", "DAILY" }
                }
            ];
        }

        /// <summary>
        /// Gets mock data for testing the aggregate transformation (NewGroupMinDates).
        /// </summary>
        public static List<Dictionary<string, object>> GetExpectedAggregateResult()
        {
            return
            [
                new Dictionary<string, object>
                {
                    { "GroupPortfolioCode", "EPG001" },
                    { "GroupIPD", DateTime.Parse("2024-08-01") }, // Min IPD
                    { "GroupClearanceDate", DateTime.Parse("2024-08-02") }, // Min Clearance
                    { "GroupBaseCurrency", "USD" },
                    { "GroupContractCountry", "US" },
                    { "ALT-INDEX", "RUSSELL3000" },
                    { "ALT-INDEX2", "SP500" },
                    { "VALUATION", "DAILY" }
                },
                new Dictionary<string, object>
                {
                    { "GroupPortfolioCode", "EPG002" },
                    { "GroupIPD", DateTime.Parse("2024-08-05") },
                    { "GroupClearanceDate", DateTime.Parse("2024-08-05") },
                    { "GroupBaseCurrency", "EUR" },
                    { "GroupContractCountry", "DE" },
                    { "ALT-INDEX", "MSCIWORLD" },
                    { "ALT-INDEX2", "MSCIEUROPE" },
                    { "VALUATION", "MONTHLY" }
                },
                new Dictionary<string, object>
                {
                    { "GroupPortfolioCode", "EPG003" },
                    { "GroupIPD", DateTime.Parse("2024-08-07") },
                    { "GroupClearanceDate", DateTime.Parse("2024-08-08") },
                    { "GroupBaseCurrency", "GBP" },
                    { "GroupContractCountry", "GB" },
                    { "ALT-INDEX", "FTSE100" },
                    { "ALT-INDEX2", "FTSEALLSHARE" },
                    { "VALUATION", "DAILY" }
                }
            ];
        }

        /// <summary>
        /// Gets mock data with invalid records for testing error handling.
        /// </summary>
        public static List<Dictionary<string, object>> GetMockDataWithInvalidRecords()
        {
            return
            [
                new Dictionary<string, object>
                {
                    { "GroupPortfolioCode", null! }, // Invalid - missing required field
                    { "MemberPortfolioCode", "MEM999" },
                    { "MemberPortfolioIPD", DateTime.Parse("2024-08-01") },
                    { "MemberPortfolioClearanceDate", DateTime.Parse("2024-08-02") },
                    { "GroupPortfolioCodeCreateDate", DateTime.Parse("2024-07-15") },
                    { "MemberPortfolioCodeStartDate", DateTime.Parse("2024-08-14") },
                    { "MemberPortfolioCodeEndDate", null! },
                    { "BaseCurrency", "" }, // Invalid - empty
                    { "ContractCountry", null! },
                    { "ALT-INDEX", null! },
                    { "ALT-INDEX2", null! },
                    { "VALUATION", null! }
                },
                new Dictionary<string, object>
                {
                    { "GroupPortfolioCode", "EPG_INVALID" },
                    { "MemberPortfolioCode", "MEM998" },
                    { "MemberPortfolioIPD", DateTime.Parse("2024-08-10") },
                    { "MemberPortfolioClearanceDate", DateTime.Parse("2024-08-05") }, // Invalid - clearance before IPD
                    { "GroupPortfolioCodeCreateDate", DateTime.Parse("2024-07-15") },
                    { "MemberPortfolioCodeStartDate", DateTime.Parse("2024-08-14") },
                    { "MemberPortfolioCodeEndDate", null! },
                    { "BaseCurrency", "USD" },
                    { "ContractCountry", "US" },
                    { "ALT-INDEX", "RUSSELL3000" },
                    { "ALT-INDEX2", "SP500" },
                    { "VALUATION", "DAILY" }
                }
            ];
        }

        /// <summary>
        /// Gets mock data filtered by group portfolio code.
        /// </summary>
        public static List<Dictionary<string, object>> GetMockDataByGroupCode(string groupCode)
        {
            return GetMockSourceData()
                .Where(g => g["GroupPortfolioCode"]?.ToString() == groupCode)
                .ToList();
        }

        /// <summary>
        /// Gets mock data for testing date filtering (WHERE clause simulation).
        /// </summary>
        public static List<Dictionary<string, object>> GetMockDataFilteredByDate(string priorAsOfDate, string cutoffDatePST)
        {
            var priorDate = DateTime.Parse(priorAsOfDate);
            var cutoffDate = DateTime.Parse(cutoffDatePST);

            return GetMockSourceData()
                .Where(g =>
                    g.ContainsKey("MemberPortfolioCodeStartDate") &&
                    g["MemberPortfolioCodeStartDate"] != null &&
                    (DateTime)g["MemberPortfolioCodeStartDate"] > priorDate &&
                    g.ContainsKey("GroupPortfolioCodeCreateDate") &&
                    g["GroupPortfolioCodeCreateDate"] != null &&
                    (DateTime)g["GroupPortfolioCodeCreateDate"] <= cutoffDate)
                .ToList();
        }
    }
}