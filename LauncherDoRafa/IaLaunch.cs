namespace LauncherDoRafa;

/// <summary>
/// O lançamento do assistente de IA (AJUDA). Quem decide é o servidor: o GET /api/ia/status diz "lancado" (IA_LANCADO=1
/// no Easypanel), e assim o assistente liga para todo mundo sem launcher novo. Até lá, a AJUDA mostra o "em breve" (o que
/// ele vai fazer), com o selo EM BREVE no menu, e somem a aba do assistente nas Configurações e os "Perguntar à IA".
/// Sem internet (ou sem resposta) conta como não lançado.
///
/// Para testar antes: IaPreviewUnlocked true no settings.json ou no launcher.json, ou LAUNCHERDORAFA_IA=1 no ambiente.
/// </summary>
public static class IaLaunch
{
    public const string EnvVar = "LAUNCHERDORAFA_IA";

    /// <summary>
    /// Lançado de vez (v4.5.0, 13/12/2026): o assistente, o DLSS mais novo, o ranking de jogadores e os SERVIDORES ficam
    /// ligados para todo mundo, sem perguntar ao servidor e sem "em breve" (nem sem internet). false volta ao portão do
    /// servidor (IA_LANCADO), para o próximo lançamento grande.
    /// </summary>
    public const bool Released = true;

    /// <summary>
    /// A chave própria (OpenRouter, Groq, Gemini) e a IA no PC (Ollama, LM Studio, personalizado) também esperam o
    /// lançamento: tudo chega junto. false = quem escolher um provedor próprio usa o assistente antes do lançamento
    /// (a aba do assistente nas Configurações fica sempre visível para isso).
    /// </summary>
    public const bool OwnProvidersWaitForLaunch = true;

    /// <summary>Quanto tempo vale a resposta do servidor (e quanto vale um "sem resposta", menos: a internet volta).</summary>
    public static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(5), OfflineCacheFor = TimeSpan.FromMinutes(1);

    /// <summary>A liberação local para testar (o settings.json, o launcher.json ou LAUNCHERDORAFA_IA=1).</summary>
    public static bool Override(bool settings, bool config, string? env) =>
        settings || config || env?.Trim() is "1" or "true" or "sim";

    /// <summary>A AJUDA mostra o assistente (e não o "em breve")?</summary>
    /// <param name="ownProvider">o provedor escolhido é a chave da pessoa ou a IA no PC (não o grátis do launcher)</param>
    public static bool Unlocked(bool serverLaunched, bool overrideOn, bool ownProvider = false) =>
        serverLaunched || overrideOn || (!OwnProvidersWaitForLaunch && ownProvider);

    /// <summary>A aba do assistente nas Configurações aparece?</summary>
    public static bool ConfigTabVisible(bool serverLaunched, bool overrideOn) =>
        serverLaunched || overrideOn || !OwnProvidersWaitForLaunch;
}

/// <summary>A última resposta do servidor sobre o lançamento, com o tempo que ela vale.</summary>
public sealed class IaLaunchState
{
    private bool? _launched;
    private DateTime _at;
    private bool _offline;

    /// <summary>O que vale agora (nunca perguntado ou sem resposta = não lançado).</summary>
    public bool Launched => _launched == true;

    /// <summary>Precisa perguntar de novo ao servidor?</summary>
    public bool Stale(DateTime now) => _launched is null || now - _at >= (_offline ? IaLaunch.OfflineCacheFor : IaLaunch.CacheFor);

    /// <summary>Guarda a resposta do status (null = sem internet ou o servidor não respondeu: não lançado).</summary>
    public void Set(IaProxyStatus? status, DateTime now)
    {
        _launched = status?.Lancado == true;
        _offline = status is null;
        _at = now;
    }

    /// <summary>O servidor respondeu em_breve a uma pergunta: o que estava guardado ficou velho.</summary>
    public void MarkNotLaunched(DateTime now) => Set(new IaProxyStatus(false, [], 0, 0), now);
}
