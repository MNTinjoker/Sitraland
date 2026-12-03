using SitraLand_Api.Services.Implementations;

namespace SitraLand_Api.Tests;

public class IranianMobileNumberTests
{
    [Theory]
    [InlineData("۰۹۱۲۳۴۵۶۷۸۹", "09123456789")]
    [InlineData("٠٩١٢٣٤٥٦٧٨٩", "09123456789")]
    [InlineData("+989123456789", "09123456789")]
    [InlineData("00989123456789", "09123456789")]
    [InlineData("9123456789", "09123456789")]
    [InlineData("0912-345-6789", "09123456789")]
    public void Normalize_AcceptsIranianMobileFormats(string input, string expected)
    {
        Assert.Equal(expected, IranianMobileNumber.Normalize(input));
    }

    [Theory]
    [InlineData("08123456789")]
    [InlineData("0912345678")]
    [InlineData("abcdefghijk")]
    [InlineData("")]
    public void Normalize_RejectsInvalidMobileFormats(string input)
    {
        Assert.Null(IranianMobileNumber.Normalize(input));
    }
}
