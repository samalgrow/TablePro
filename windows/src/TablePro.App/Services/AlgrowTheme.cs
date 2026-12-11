using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace TablePro.App.Services;

// Algrow's colours. WinUI's controls take brushes that XamlControlsResources resolves while it loads, so App.xaml's
// Dark and Light colours are written into those brushes once, before a window opens; a later override would miss them.
internal static class AlgrowTheme
{
    public static void Apply(ResourceDictionary resources)
    {
        ArgumentNullException.ThrowIfNull(resources);
        Apply(resources, "Dark", dark: true);
        Apply(resources, "Light", dark: false);
    }

    private static void Apply(ResourceDictionary resources, string source, bool dark)
    {
        if (!resources.ThemeDictionaries.TryGetValue(source, out var found) || found is not ResourceDictionary palette)
        {
            return;
        }

        var targets = new List<ResourceDictionary>();
        foreach (var merged in resources.MergedDictionaries)
        {
            Collect(merged, dark, targets);
        }

        foreach (var (key, value) in palette)
        {
            if (key is not string name)
            {
                continue;
            }

            foreach (var target in targets)
            {
                switch (value)
                {
                    case Color color:
                        if (target.ContainsKey(name))
                        {
                            target[name] = color;
                        }

                        if (target.TryGetValue(name + "Brush", out var brush))
                        {
                            Recolor(brush, color);
                        }

                        break;
                    case SolidColorBrush own when OwnBrush(name):
                        if (target.ContainsKey(name))
                        {
                            target[name] = new SolidColorBrush(own.Color);
                        }

                        break;
                    case SolidColorBrush own:
                        if (target.TryGetValue(name, out var existing))
                        {
                            Recolor(existing, own.Color);
                        }

                        break;
                }
            }
        }
    }

    // WinUI names another brush under these keys, which other controls share; each gets a brush of its own instead.
    private static bool OwnBrush(string key) =>
        key is "ContentDialogBackground" or "MenuFlyoutPresenterBackground" or "TabViewItemHeaderBackgroundSelected";

    private static void Collect(ResourceDictionary dictionary, bool dark, List<ResourceDictionary> targets)
    {
        foreach (var (key, value) in dictionary.ThemeDictionaries)
        {
            var matches = dark ? key is "Default" or "Dark" : key is "Light";
            if (matches && value is ResourceDictionary themed)
            {
                targets.Add(themed);
            }
        }

        foreach (var merged in dictionary.MergedDictionaries)
        {
            Collect(merged, dark, targets);
        }
    }

    private static void Recolor(object brush, Color color)
    {
        switch (brush)
        {
            case SolidColorBrush solid:
                solid.Color = color;
                break;
            // Algrow's surfaces are flat: acrylic shows one solid colour.
            case AcrylicBrush acrylic:
                acrylic.TintColor = color;
                acrylic.FallbackColor = color;
                acrylic.TintOpacity = 1;
                acrylic.AlwaysUseFallback = true;
                break;
            // And control edges are one hairline, not Fluent's gradient.
            case GradientBrush gradient:
                foreach (var stop in gradient.GradientStops)
                {
                    stop.Color = color;
                }

                break;
        }
    }
}
