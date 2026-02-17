namespace UnitTestsUsingAZDFTestFrameWrk.TestData
{
    /// <summary>
    /// Mock data for GWP Contingent Group CONT format testing.
    /// Provides mock contact/account data for df_pcg_cont_grp_gwp_outbound.
    /// </summary>
    public static class GwpContingentGroupMockData
    {
        /// <summary>
        /// Gets mock CONT account data with all required fields.
        /// </summary>
        public static List<Dictionary<string, object>> GetMockContAccountData()
        {
            return new List<Dictionary<string, object>>
            {
                new()
                {
                    { "Last_Name", "Smith" },
                    { "First_Name", "John" },
                    { "Uniqueness_Code", "SMITH001" },
                    { "Contact_Reference_Code", "CONT_001" },
                    { "Middle_Name", "Michael" },
                    { "Salutation", "Mr." },
                    { "Is_Client_Flag", "Y" },
                    { "Contact_Type_Code", "P" },
                    { "Gender_Code", "M" },
                    { "Birth_Date", "1975-05-15" },
                    { "Prim_Res_Country", "US" },
                    { "Reporting_Currency_Code", "USD" },
                    { "Account_Group_Code", "A00040_CONT" },
                    { "Is_Active_Flag", "Y" },
                    { "Risk_Tolerance_Type_Code", "MOD" }
                },
                new()
                {
                    { "Last_Name", "Johnson" },
                    { "First_Name", "Sarah" },
                    { "Uniqueness_Code", "JOHNS001" },
                    { "Contact_Reference_Code", "CONT_002" },
                    { "Middle_Name", "Ann" },
                    { "Salutation", "Mrs." },
                    { "Is_Client_Flag", "Y" },
                    { "Contact_Type_Code", "P" },
                    { "Gender_Code", "F" },
                    { "Birth_Date", "1980-08-22" },
                    { "Prim_Res_Country", "US" },
                    { "Reporting_Currency_Code", "USD" },
                    { "Account_Group_Code", "A00040_CONT" },
                    { "Is_Active_Flag", "Y" },
                    { "Risk_Tolerance_Type_Code", "AGG" }
                },
                new()
                {
                    { "Last_Name", "Williams" },
                    { "First_Name", "Robert" },
                    { "Uniqueness_Code", "WILLI001" },
                    { "Contact_Reference_Code", "CONT_003" },
                    { "Middle_Name", "James" },
                    { "Salutation", "Mr." },
                    { "Is_Client_Flag", "Y" },
                    { "Contact_Type_Code", "P" },
                    { "Gender_Code", "M" },
                    { "Birth_Date", "1968-12-10" },
                    { "Prim_Res_Country", "GB" },
                    { "Reporting_Currency_Code", "GBP" },
                    { "Account_Group_Code", "E00050_CONT" },
                    { "Is_Active_Flag", "Y" },
                    { "Risk_Tolerance_Type_Code", "CONS" }
                }
            };
        }

        /// <summary>
        /// Gets large mock dataset for performance testing.
        /// </summary>
        public static List<Dictionary<string, object>> GetLargeContAccountDataset(int recordCount)
        {
            var dataset = new List<Dictionary<string, object>>();
            var random = new Random(42);
            var genders = new[] { "M", "F" };
            var countries = new[] { "US", "GB", "CA", "AU" };
            var currencies = new[] { "USD", "GBP", "CAD", "AUD" };
            var riskTypes = new[] { "CONS", "MOD", "AGG" };

            for (int i = 1; i <= recordCount; i++)
            {
                dataset.Add(new Dictionary<string, object>
                {
                    { "Last_Name", $"LastName{i}" },
                    { "First_Name", $"FirstName{i}" },
                    { "Uniqueness_Code", $"UNIQUE{i:D6}" },
                    { "Contact_Reference_Code", $"CONT_{i:D6}" },
                    { "Middle_Name", $"Middle{i}" },
                    { "Salutation", i % 2 == 0 ? "Mr." : "Mrs." },
                    { "Is_Client_Flag", "Y" },
                    { "Contact_Type_Code", "P" },
                    { "Gender_Code", genders[i % 2] },
                    { "Birth_Date", $"{1950 + (i % 50)}-{(i % 12) + 1:D2}-{(i % 28) + 1:D2}" },
                    { "Prim_Res_Country", countries[i % countries.Length] },
                    { "Reporting_Currency_Code", currencies[i % currencies.Length] },
                    { "Account_Group_Code", $"A{i:D5}_CONT" },
                    { "Is_Active_Flag", "Y" },
                    { "Risk_Tolerance_Type_Code", riskTypes[i % riskTypes.Length] }
                });
            }

            return dataset;
        }
    }
}