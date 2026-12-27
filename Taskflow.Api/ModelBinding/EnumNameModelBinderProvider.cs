using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Taskflow.Api.ModelBinding;

public class EnumNameModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        // Null lets MVC try the next provider
        if (!context.Metadata.IsEnum)
            return null;

        return new EnumNameModelBinder(
            context.Metadata.UnderlyingOrModelType,
            context.Metadata.ModelType,
            context.Services.GetRequiredService<ILoggerFactory>());
    }
}
