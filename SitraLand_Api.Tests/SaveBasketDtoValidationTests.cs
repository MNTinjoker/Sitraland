using System.ComponentModel.DataAnnotations;
using System.Text.Json;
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
        NationalCode = "0123456789",
        RequestId = Guid.NewGuid(),
        Count = new[] { 1 },
        ProductId = new[] { 10 },
        Mobile = "09120000000",
        Ostan = "Tehran",
        Status = 0,
        Titles = "Product",
        LastCount = new int?[] { 5 },
        BasketDate = "1405/09/12",
        TotalPrice = 1000
    };

    [Fact]
    public void LastCountAcceptsNullElementsFromLegacyCheckoutClients()
    {
        // ASP.NET Core uses web JSON defaults, including case-insensitive camelCase binding.
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var model = JsonSerializer.Deserialize<SaveBasketDTO>("{\"lastCount\":[null, 3]}", options);

        Assert.NotNull(model);
        Assert.Equal(new int?[] { null, 3 }, model!.LastCount);
    }

    [Fact]
    public void MissingRequestId_FailsValidation()
    {
        var model = ValidModel();
        model.RequestId = null;

        Assert.NotEmpty(Validate(model));
    }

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

    [Theory]
    [InlineData("123456789")]
    [InlineData("12345678901")]
    [InlineData("abcdefghij")]
    [InlineData("۱۲۳۴۵۶۷۸۹۰")]
    [InlineData("1234567890")]
    [InlineData("1111111111")]
    public void InvalidNationalCode_FailsValidation(string nationalCode)
    {
        var model = ValidModel();
        model.NationalCode = nationalCode;

        Assert.NotEmpty(Validate(model));
    }


    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingNationalCode_PassesValidation(string? nationalCode)
    {
        var model = ValidModel();
        model.NationalCode = nationalCode;

        Assert.Empty(Validate(model));
    }

    [Fact]
    public void NationalCodeStartingWithZero_PassesValidationWithoutLosingZero()
    {
        var model = ValidModel();

        Assert.Empty(Validate(model));
        Assert.Equal("0123456789", model.NationalCode);
    }
}
