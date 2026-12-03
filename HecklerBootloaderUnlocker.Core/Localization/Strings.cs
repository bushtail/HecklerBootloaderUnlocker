using System.Globalization;
using System.Resources;

namespace HecklerBootloaderUnlocker.Core.Localization;

public static class Strings
{
    private static readonly ResourceManager Resources = new("HecklerBootloaderUnlocker.Core.Resources.Strings", typeof(Strings).Assembly);
    public static CultureInfo? Culture { get; set; }
    
    public static string Get(string key) => Resources.GetString(key, Culture ?? CultureInfo.CurrentUICulture) ?? throw new MissingManifestResourceException($"Missing localized string: {key}");
    
    public static string Format(string key, params object?[] arguments) => string.Format(Culture ?? CultureInfo.CurrentUICulture, Get(key), arguments);
}
