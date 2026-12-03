using Avalonia.Markup.Xaml;
using HecklerBootloaderUnlocker.Core.Localization;

namespace HecklerBootloaderUnlocker.Desktop.Extensions;

public sealed class LocalizeExtension(string key) : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) => Strings.Get(key);
}
