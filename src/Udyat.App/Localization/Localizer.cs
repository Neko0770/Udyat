using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace Udyat.App.Localization;

/// <summary>
/// Los textos de la interfaz en el idioma de Windows: español, catalán o, si es otro, inglés.
/// Están en <c>Strings.resx</c> (inglés), <c>Strings.es.resx</c> y <c>Strings.ca.resx</c>.
/// </summary>
public sealed class Localizer
{
    private static readonly ResourceManager Resources = new("Udyat.App.Localization.Strings", typeof(Localizer).Assembly);

    private readonly CultureInfo _culture;

    /// <param name="system">Idioma de Windows.</param>
    public Localizer(CultureInfo system) =>
        // En un idioma que Udyat no tiene, las fechas también van en inglés: si no, saldrían dos idiomas mezclados
        _culture = system.TwoLetterISOLanguageName is "es" or "ca" or "en" ? system : CultureInfo.GetCultureInfo("en-GB");

    public string Refresh => Get();

    public string Reading => Get();

    public string NoTools => Get();

    public string NotRespondingFormat => Get();

    public string WindowFiveHours => Get();

    public string WindowWeek => Get();

    public string RemainingFormat => Get();

    public string ResetsFormat => Get();

    public string ResetUnknown => Get();

    public string LimitUnknown => Get();

    public string SpentFormat => Get();

    public string QualityOfficial => Get();

    public string QualityEstimated => Get();

    public string QualityOld => Get();

    public string QualityUnknown => Get();

    public string TabLimits => Get();

    public string TabSessions => Get();

    public string TabLocalAgents => Get();

    public string UpdateFormat => Get();

    public string NoSessions => Get();

    public string SessionsFailedFormat => Get();

    public string SessionUntitled => Get();

    public string SessionActiveFormat => Get();

    public string SessionNeedsYou => Get();

    public string SessionWorking => Get();

    public string SessionFailed => Get();

    public string SessionOpen => Get();

    public string SessionIdle => Get();

    public string SessionFinished => Get();

    public string SessionStopped => Get();

    public string LocalHelp => Get();

    public string LocalName => Get();

    public string LocalTarget => Get();

    public string LocalAdd => Get();

    public string LocalRemove => Get();

    public string LocalRunning => Get();

    public string LocalStopped => Get();

    public string AgyConnect => Get();

    public string AgyOn => Get();

    public string AgyOff => Get();

    public string AgyDisconnected => Get();

    public string AgyConnected => Get();

    public string AgyOtherStatusLine => Get();

    public string AgyUnsupportedPath => Get();

    public string AgySettingsFailed => Get();

    public string AdviceTitle => Get();

    public string AdviceUseFormat => Get();

    public string AdviceSpareFormat => Get();

    public string AdviceTryFormat => Get();

    public string AdviceWaitFormat => Get();

    public string PaceRunsOutFormat => Get();

    public string PaceLeftFormat => Get();

    public string ResetDoneFormat => Get();

    public string TabStatistics => Get();

    public string StatsHelp => Get();

    public string StatsEmpty => Get();

    public string StatsToday => Get();

    public string StatsNoData => Get();

    public string StatsSpentFormat => Get();

    public string StatsSinceFormat => Get();

    public string StatsLeftoverFormat => Get();

    public string StatsLeftoverUnknown => Get();

    public string Alerts => Get();

    public string AlertsHelp => Get();

    public string AlertsOn => Get();

    public string AlertsOff => Get();

    public string AlertNeedsYouTitleFormat => Get();

    public string AlertNeedsYouFormat => Get();

    public string AlertNeedsYou => Get();

    public string AlertLowTitleFormat => Get();

    public string AlertBackTitleFormat => Get();

    /// <summary>Cómo se llama una ventana según lo que dura.</summary>
    public string WindowName(TimeSpan length) => length == TimeSpan.FromDays(7) ? WindowWeek : WindowFiveHours;

    /// <summary>Rellena un texto con huecos usando el formato de fechas y números del idioma.</summary>
    public string Format(string text, params object[] values) => string.Format(_culture, text, values);

    // Sin nombre, usa el de la propiedad que lo llama: así no se puede escribir mal
    private string Get([CallerMemberName] string name = "") => Resources.GetString(name, _culture) ?? name;
}
