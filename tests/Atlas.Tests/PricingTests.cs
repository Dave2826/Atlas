using Atlas.Models.Shared;

namespace Atlas.Tests;

public class PricingTests
{
    [Theory]
    [InlineData("100", "130")]
    [InlineData("102.30", "140")]
    [InlineData("102.31", "140")]
    [InlineData("77", "110")]
    [InlineData("10", "20")]
    [InlineData("1000", "1300")]
    [InlineData("0", "0")]
    public void Suggest_adds_30_percent_and_rounds_up_to_tens(string cost, string expected)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;

        Assert.Equal(decimal.Parse(expected, culture), Pricing.Suggest(decimal.Parse(cost, culture)));
    }

    [Fact]
    public void Format_shows_pending_without_amount()
    {
        Assert.Equal("Pendiente", Pricing.Format(null));
        Assert.Equal("$1,300.00", Pricing.Format(1300m));
    }
}
