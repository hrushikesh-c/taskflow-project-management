using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace Taskflow.Api.Validation;

// Applies [NoNullCharacters] to every string the API receives, so a new DTO can't forget it
public class NullCharacterValidationProvider : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        if (context.Key.ModelType == typeof(string))
        {
            context.ValidationMetadata.ValidatorMetadata.Add(new NoNullCharactersAttribute());
        }
    }
}
