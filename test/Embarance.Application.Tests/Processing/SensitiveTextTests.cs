using Embarance.Mappings;
using Shouldly;
using Xunit;

namespace Embarance.Processing;

public class SensitiveTextTests
{
    [Theory]
    [InlineData("T.C. Kimlik No: 10000000146", "T.C. Kimlik No: *******0146")]
    [InlineData("TCKN 100 000 001 46 Adı ALİ", "TCKN *** *** *01 46 Adı ALİ")]
    [InlineData("No: 100.000.001.46.", "No: ***.***.*01.46.")]
    [InlineData("Tel: 0532 123 45 67", "Tel: 0532 123 45 67")]
    [InlineData("Tutar 12345678901 TL", "Tutar 12345678901 TL")]
    [InlineData("Seri 10000000146123", "Seri 10000000146123")]
    public void Only_valid_national_ids_are_masked_however_they_are_spaced(string text, string expected)
    {
        SensitiveText.MaskNationalIds(text).ShouldBe(expected);
    }
}
