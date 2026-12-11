using System.Globalization;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace TablePro.App.Services;

// Algrow's colours. WinUI's controls take brushes that XamlControlsResources resolves while it loads, so App.xaml's
// Dark and Light colours are written into those brushes once, before a window opens; a later override would miss them.
// A colour WinUI refuses is skipped and written to algrow-theme.log: the app must open even when the theme cannot.
internal static class AlgrowTheme
{
    public static void Apply(ResourceDictionary resources)
    {
        ArgumentNullException.ThrowIfNull(resources);
        var log = new StringBuilder();
        try
        {
            Apply(resources, "Dark", dark: true, log);
            Apply(resources, "Light", dark: false, log);
        }
        catch (Exception exception)
        {
            log.AppendLine(CultureInfo.InvariantCulture, $"stopped: {exception}");
        }

        try
        {
            Directory.CreateDirectory(AppStorage.DataFolder);
            File.WriteAllText(Path.Combine(AppStorage.DataFolder, "algrow-theme.log"), log.ToString());
        }
        catch (Exception logged) when (logged is IOException or UnauthorizedAccessException)
        {
            // The theme is applied or not either way; only its note is lost.
        }
    }

    private static void Apply(ResourceDictionary resources, string source, bool dark, StringBuilder log)
    {
        if (!resources.ThemeDictionaries.TryGetValue(source, out var found) || found is not ResourceDictionary palette)
        {
            log.AppendLine(CultureInfo.InvariantCulture, $"{source}: no palette in App.xaml");
            return;
        }

        var targets = new List<ResourceDictionary>();
        foreach (var merged in resources.MergedDictionaries)
        {
            Collect(merged, dark, targets, log);
        }

        var entries = new List<KeyValuePair<object, object>>(palette);
        int recoloured = 0, replaced = 0, failed = 0;
        foreach (var (key, value) in entries)
        {
            if (key is not string name)
            {
                continue;
            }

            foreach (var target in targets)
            {
                try
                {
                    switch (value)
                    {
                        case Color color:
                            if (target.TryGetValue(name + "Brush", out var brush) && Recolor(brush, color))
                            {
                                recoloured++;
                            }

                            break;
                        case SolidColorBrush own when OwnBrush(name):
                            if (target.ContainsKey(name))
                            {
                                target[name] = new SolidColorBrush(own.Color);
                                replaced++;
                            }

                            break;
                        case SolidColorBrush own:
                            if (target.TryGetValue(name, out var existing) && Recolor(existing, own.Color))
                            {
                                recoloured++;
                            }

                            break;
                    }
                }
                catch (Exception exception)
                {
                    failed++;
                    log.AppendLine(CultureInfo.InvariantCulture, $"{source} {name}: {exception.GetType().Name} {exception.Message}");
                }
            }
        }

        log.AppendLine(CultureInfo.InvariantCulture,
            $"{source}: {targets.Count} WinUI dictionaries, {recoloured} brushes recoloured, {replaced} replaced, {failed} refused");
    }

    // WinUI names another brush under these keys, which other controls share; each gets a brush of its own instead.
    private static bool OwnBrush(string key) =>
        key is "ContentDialogBackground" or "MenuFlyoutPresenterBackground" or "TabViewItemHeaderBackgroundSelected";

    private static void Collect(ResourceDictionary dictionary, bool dark, List<ResourceDictionary> targets, StringBuilder log)
    {
        string[] themes = dark ? ["Default", "Dark"] : ["Light"];
        foreach (var theme in themes)
        {
            try
            {
                if (dictionary.ThemeDictionaries.TryGetValue(theme, out var value) && value is ResourceDictionary themed)
                {
                    targets.Add(themed);
                }
            }
            catch (Exception exception)
            {
                log.AppendLine(CultureInfo.InvariantCulture, $"{theme} dictionary: {exception.GetType().Name} {exception.Message}");
            }
        }

        foreach (var merged in dictionary.MergedDictionaries)
        {
            Collect(merged, dark, targets, log);
        }
    }

    private static bool Recolor(object brush, Color color)
    {
        switch (brush)
        {
            case SolidColorBrush solid:
                solid.Color = color;
                return true;
            // Algrow's surfaces are flat: acrylic shows one solid colour.
            case AcrylicBrush acrylic:
                acrylic.TintColor = color;
                acrylic.FallbackColor = color;
                acrylic.TintOpacity = 1;
                acrylic.AlwaysUseFallback = true;
                return true;
            // And control edges are one hairline, not Fluent's gradient.
            case GradientBrush gradient:
                foreach (var stop in gradient.GradientStops)
                {
                    stop.Color = color;
                }

                return true;
            default:
                return false;
        }
    }
}
