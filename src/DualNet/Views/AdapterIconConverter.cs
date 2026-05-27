using System.Globalization;
using System.Windows.Data;
using DualNet.Models;
using WpfBinding = System.Windows.Data.Binding;

namespace DualNet.Views;

public sealed class AdapterIconConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not NetworkAdapterInfo adapter)
        {
            return "⌁";
        }

        if (adapter.IsWireless)
        {
            return "◜≋◝";
        }

        var name = $"{adapter.Name} {adapter.Description}";
        return name.Contains("Ethernet", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("以太网", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("有线", StringComparison.OrdinalIgnoreCase)
            ? "⇄"
            : "◇";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        WpfBinding.DoNothing;
}
