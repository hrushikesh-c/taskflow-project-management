using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;

namespace Taskflow.Api.ModelBinding;

// Accepts only a single enum name in query strings and routes. The built-in binder also accepts
// numbers ("1") and combined names ("Planning,Active").
public class EnumNameModelBinder : EnumTypeModelBinder
{
    private readonly Type _enumType;

    // modelType can be nullable, such as ProjectStatus?, while enumType is always the enum itself
    public EnumNameModelBinder(Type enumType, Type modelType, ILoggerFactory loggerFactory)
        : base(suppressBindingUndefinedValueToEnumType: true, modelType, loggerFactory)
    {
        _enumType = enumType;
    }

    protected override void CheckModel(ModelBindingContext bindingContext, ValueProviderResult valueProviderResult, object? model)
    {
        // The model is null when the value is blank, which the base class handles
        if (model is not null && !IsEnumName(valueProviderResult.FirstValue))
        {
            string message = bindingContext.ModelMetadata.ModelBindingMessageProvider.AttemptedValueIsInvalidAccessor(
                valueProviderResult.ToString(),
                bindingContext.ModelMetadata.GetDisplayName());

            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, message);

            return;
        }

        base.CheckModel(bindingContext, valueProviderResult, model);
    }

    private bool IsEnumName(string? value) =>
        Enum.GetNames(_enumType).Contains(value?.Trim(), StringComparer.OrdinalIgnoreCase);
}
