using System.ComponentModel.DataAnnotations;
using SitraLand_Api.Models.BasketModels;

namespace SitraLand_Api.Tests;

public class SaveBasketDtoValidationTests
{
    private static IList<ValidationResult> Validate(SaveBasketDTO model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static SaveBasketDTO ValidModel() => new()
    {
        Name = "Ali",
        LastName = "Rezaei",
        Address = "Tehran, Example Street 12",
        NationalCode = 1234567890,
        Count = new[] { 1 },
        ProductId = new[] { 10 },
        Mobile = "09120000000",
        Ostan = "Tehran",
        Status = 0,
        Titles = "Product",
        LastCount = new[] { 5 },
        BasketDate = "1405/09/12",
        TotalPrice = 1000
    };

    [Fact]
    public void ValidCustomerAndItemData_PassesValidation()
    {
        Assert.Empty(Validate(ValidModel()));
    }

    [Fact]
    public void MissingCustomerName_FailsValidation()
    {
        var model = ValidModel();
        model.Name = "";

        Assert.NotEmpty(Validate(model));
    }

    [Fact]
    public void OversizedItemArrays_FailValidation()
    {
        var model = ValidModel();
        model.ProductId = Enumerable.Range(1, 101).ToArray();
        model.Count = Enumerable.Repeat(1, 101).ToArray();

        Assert.NotEmpty(Validate(model));
    }

    [Theory]
    [InlineData("0912000000")]
    [InlineData("091200000000")]
    [InlineData("08120000000")]
    [InlineData("09abcdefgh")]
    public void InvalidMobileNumber_FailsValidation(string mobile)
    {
        var model = ValidModel();
        model.Mobile = mobile;

        Assert.NotEmpty(Validate(model));
    }

    [Fact]
    public void NationalCodeWithFewerThanTenDigits_FailsValidation()
    {
        var model = ValidModel();
        model.NationalCode = 123456789;

        Assert.NotEmpty(Validate(model));
    }

    [Fact]
    public void NationalCodeOutsideTenDigitRange_FailsValidation()
    {
        var model = ValidModel();
        model.NationalCode = 10000000000;

        Assert.NotEmpty(Validate(model));
    }
}
