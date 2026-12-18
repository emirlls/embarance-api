using Embarance.Enums;
using Shouldly;
using Xunit;

namespace Embarance.Analysis;

public class FieldValueNormalizerTests
{
    [Theory]
    [InlineData(FieldType.Date, "14.11.2026", "2026-11-14")]
    [InlineData(FieldType.Date, "4/1/2026", "2026-01-04")]
    [InlineData(FieldType.Date, "2026-11-14", "2026-11-14")]
    [InlineData(FieldType.Time, "17.40", "17:40")]
    [InlineData(FieldType.Time, "9:05", "09:05")]
    [InlineData(FieldType.Money, "12.450,75", "12450.75")]
    [InlineData(FieldType.Money, "12 450", "12450")]
    [InlineData(FieldType.Money, "1250.5", "1250.5")]
    [InlineData(FieldType.Money, "1.250,00", "1250")]
    [InlineData(FieldType.Money, "12,5", "12.5")]
    [InlineData(FieldType.Money, "1.250,50", "1250.5")]
    [InlineData(FieldType.Money, "2.500,00 TL", "2500")]
    [InlineData(FieldType.Money, "₺1.250,50", "1250.5")]
    [InlineData(FieldType.Money, "€ 300", "300")]
    [InlineData(FieldType.Money, "1500 TRY", "1500")]
    [InlineData(FieldType.Currency, "TL", "TRY")]
    [InlineData(FieldType.Currency, "₺", "TRY")]
    [InlineData(FieldType.Currency, "€", "EUR")]
    [InlineData(FieldType.PlateNumber, "34 abc 123", "34ABC123")]
    [InlineData(FieldType.Vin, "wvwzzz1jzxw000001", "WVWZZZ1JZXW000001")]
    [InlineData(FieldType.NationalId, "100 000 001 46", "10000000146")]
    [InlineData(FieldType.Year, "2019", "2019")]
    [InlineData(FieldType.Text, "  Kadıköy   Moda Cd. ", "Kadıköy Moda Cd.")]
    [InlineData(FieldType.Identifier, " ksk-2026/00123 ", "KSK-2026/00123")]
    public void Valid_values_are_normalized(FieldType type, string value, string expected)
    {
        FieldValueNormalizer.Normalize(type, value).ShouldBe(expected);
    }

    [Theory]
    [InlineData(FieldType.Date, "31.02.2026")]
    [InlineData(FieldType.Date, "dün")]
    [InlineData(FieldType.Time, "25:10")]
    [InlineData(FieldType.Money, "on bin")]
    [InlineData(FieldType.Money, "1,250.00")]
    [InlineData(FieldType.Money, "1,250")]
    [InlineData(FieldType.Money, "12 elma")]
    [InlineData(FieldType.Money, "TL")]
    [InlineData(FieldType.Currency, "akçe")]
    [InlineData(FieldType.PlateNumber, "99 ABC 123")]
    [InlineData(FieldType.Vin, "WVWZZZ1JZXW00000")]
    [InlineData(FieldType.Vin, "WVWZZZ1JZXW00000O")]
    [InlineData(FieldType.NationalId, "12345678901")]
    [InlineData(FieldType.Year, "1890")]
    [InlineData(FieldType.Text, "   ")]
    public void Invalid_values_are_not_normalized(FieldType type, string value)
    {
        FieldValueNormalizer.Normalize(type, value).ShouldBeNull();
    }
}
