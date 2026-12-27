namespace Taskflow.Api.Extensions;

public static class LikePattern
{
    public const string EscapeCharacter = "\\";

    // Turns user text into a "contains" pattern in which %, _ and \ match only themselves.
    public static string Contains(string text)
    {
        // The backslash goes first, or it would also double the ones added for % and _
        string escaped = text.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");

        return $"%{escaped}%";
    }
}
