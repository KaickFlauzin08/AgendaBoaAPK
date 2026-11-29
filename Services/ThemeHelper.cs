namespace AgendaBoaAPK.Services;

public static class ThemeHelper
{
    private const string ThemePrefKey = "app_theme";
    private static bool _subscribed;

    public static string CurrentPreference => Preferences.Default.Get(ThemePrefKey, "system");

    public static void Initialize()
    {
        if (Application.Current is null)
            return;

        if (!_subscribed)
        {
            Application.Current.RequestedThemeChanged += (_, _) => ApplyColors();
            _subscribed = true;
        }

        SetTheme(CurrentPreference, persist: false);
    }

    public static void SetTheme(string mode, bool persist = true)
    {
        if (Application.Current is null)
            return;

        if (persist)
            Preferences.Default.Set(ThemePrefKey, mode);

        Application.Current.UserAppTheme = mode switch
        {
            "light" => AppTheme.Light,
            "dark" => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };

        ApplyColors();
    }

    public static void ApplyColors()
    {
        if (Application.Current is null)
            return;

        bool isDark = Application.Current.UserAppTheme switch
        {
            AppTheme.Dark => true,
            AppTheme.Light => false,
            _ => Application.Current.RequestedTheme == AppTheme.Dark
        };

        var res = Application.Current.Resources;
        res["CorPrimaria"] = Color.FromArgb(isDark ? "#8C85FF" : "#3F3A96");
        res["CorPrimariaClara"] = Color.FromArgb(isDark ? "#2A2744" : "#EEEDFB");
        res["CorBotaoPrincipal"] = Color.FromArgb(isDark ? "#5B54C4" : "#3F3A96");
        res["CorFundo"] = Color.FromArgb(isDark ? "#121218" : "#F5F5F8");
        res["CorFundoPagina"] = Color.FromArgb(isDark ? "#16161E" : "#FFFFFF");
        res["CorCartao"] = Color.FromArgb(isDark ? "#22222D" : "#F5F5F8");
        res["CorCartaoBranco"] = Color.FromArgb(isDark ? "#1E1E28" : "#FFFFFF");
        res["CorBorda"] = Color.FromArgb(isDark ? "#323242" : "#E4E4EC");
        res["CorDivisor"] = Color.FromArgb(isDark ? "#2D2D3A" : "#E8E8EE");
        res["CorTexto"] = Color.FromArgb(isDark ? "#F2F2F7" : "#2B2B2F");
        res["CorCinza"] = Color.FromArgb(isDark ? "#A8A8B6" : "#6B6B76");
        res["CorCirculoVazio"] = Color.FromArgb(isDark ? "#262633" : "#F1F1F5");
        res["CorCampoBorda"] = Color.FromArgb(isDark ? "#4A4A5C" : "#9A9AA5");
        res["CorBadgeFundo"] = Color.FromArgb(isDark ? "#2B2B39" : "#EEEEF3");
        res["CorVerde"] = Color.FromArgb("#63B561");
    }
}
