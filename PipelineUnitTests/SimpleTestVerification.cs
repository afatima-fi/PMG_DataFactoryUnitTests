using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTestsUsingAZDFTestFrameWrk.DataFlowTests
{
    [TestClass]
    public class SimpleTestVerification
    {
        [TestMethod]
        public void SimpleTest_ShouldAlwaysPass()
        {
            Assert.IsTrue(true);
        }

        [TestMethod]
        public void SimpleTest_BasicAssertion()
        {
            var expected = 5;
            var actual = 2 + 3;
            Assert.AreEqual(expected, actual);
        }
    }
}