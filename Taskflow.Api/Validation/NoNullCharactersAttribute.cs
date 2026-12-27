using System.ComponentModel.DataAnnotations;

namespace Taskflow.Api.Validation;

// PostgreSQL can't store the null character in text columns
public class NoNullCharactersAttribute : ValidationAttribute
{
    public NoNullCharactersAttribute()
        : base("{0} cannot contain null characters.")
    {
    }

    // A missing value is valid here, because checking for that is the job of [Required]
    public override bool IsValid(object? value) => value is not string text || !text.Contains('\0');
}
