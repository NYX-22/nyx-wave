// NYX Wave Installer - GNU GPL v2 o successiva.
using System.Globalization;

namespace NYXWave.Engine;

/// <summary>Le due lingue del programma. I testi stanno in coppia nel punto in cui si usano.</summary>
public static class L
{
    public static bool Italian { get; set; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "it";
    public static string T(string italian, string english) => Italian ? italian : english;
}
