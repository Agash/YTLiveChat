using YTLiveChat.Reading;

namespace YTLiveChat.Tests.Reading;

[TestClass]
public sealed class MoneyTests
{
    [TestMethod]
    [DataRow("$5.00", "5", "USD")]
    [DataRow("¥1,000", "1000", "JPY")]
    [DataRow("CA$10.00", "10", "CAD")]
    [DataRow("A$10.00", "10", "AUD")]
    [DataRow("HK$25.00", "25", "HKD")]
    [DataRow("€2.50", "2.5", "EUR")]
    [DataRow("₫20,000", "20000", "VND")]
    [DataRow("PHP 100.00", "100", "PHP")]
    [DataRow("PLN\u00a010.00", "10", "PLN")]
    [DataRow("ARS 2,500.00", "2500", "ARS")]
    [DataRow("$1,234.56", "1234.56", "USD")]
    [DataRow("1.234,56 €", "1234.56", "EUR")]
    [DataRow("₹1,00,000.00", "100000", "INR")]
    [DataRow("5.00", "5", null)]
    [DataRow("@@5.00", "5", null)]
    [DataRow("", null, null)]
    public void Read_Amount_HasValueAndCode(string text, string? value, string? currency)
    {
        (decimal? amount, string? code) = Money.Read(text);

        Assert.AreEqual(
            value is null
                ? null
                : decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture),
            amount
        );
        Assert.AreEqual(currency, code);
    }
}
