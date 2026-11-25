using Core.Reports;

public class ReportServiceTests
{
    private static readonly string[] ExpectedTopSkus = ["SKU-BIG", "SKU-MID"];

    [Theory]
    [InlineData(10, 2)]
    [InlineData(1, 0)]
    public void LowStock_CountsOnlyBelowThreshold(int threshold, int expected)
    {
        Assert.Equal(expected, ReportService.LowStock(TestData.Items(), threshold).Count);
    }

    [Fact]
    public void TopByQuantity_IsDeterministic()
    {
        Assert.Equal(
            ExpectedTopSkus,
            ReportService.TopByQuantity(TestData.Items(), 2).Select(i => i.Sku)
        );
    }
}