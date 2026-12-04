using System.ComponentModel.DataAnnotations;

namespace SitraLand_Api.Models.BasketModels;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class IranianNationalCodeAttribute : ValidationAttribute
{
    public IranianNationalCodeAttribute()
        : base("National code is not valid.")
    {
    }

    public override bool IsValid(object? value)
    {
        // National code is optional at checkout; validate its format only when provided.
        if (value is null || value is string optionalCode && string.IsNullOrWhiteSpace(optionalCode))
        {
            return true;
        }

        if (value is not string code || code.Length != 10 ||
            code.Any(character => character < '0' || character > '9'))
        {
            return false;
        }

        if (code.All(character => character == code[0]))
        {
            return false;
        }

        var sum = 0;
        for (var index = 0; index < 9; index++)
        {
            sum += (code[index] - '0') * (10 - index);
        }

        var remainder = sum % 11;
        var checkDigit = code[9] - '0';
        var expected = remainder < 2 ? remainder : 11 - remainder;
        return checkDigit == expected;
    }
}
