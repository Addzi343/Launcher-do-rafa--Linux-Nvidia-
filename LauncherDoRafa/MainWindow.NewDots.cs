namespace LauncherDoRafa;

/// <summary>
/// As bolinhas rosa de novidade (pedido do usuário, 14/12): levam a pessoa até o que chegou e somem quando ela abre.
///   "rank-jogadores": Comunidade (menu) → aba RANKING → botão JOGADORES; some ao abrir o ranking de jogadores.
///   "dlss-novo": Configurações (menu) → aba Geral → o selo NOVO no DLSS mais novo; some ao abrir a aba Geral.
/// Cada uma só aparece com a novidade liberada (o lançamento da IA, IaLaunch): antes disso é "em breve".
/// </summary>
public partial class MainWindow
{
    public const string NewRankPlayers = "rank-jogadores", NewDlss = "dlss-novo";

    private bool IsNew(string key) => !_settings.SeenNew.Contains(key) && key switch
    {
        NewRankPlayers => PlayersRankUnlocked,
        NewDlss => DlssNovoUnlocked,
        _ => false,
    };

    private void MarkSeen(string key)
    {
        if (_settings.SeenNew.Contains(key)) return;
        _settings.SeenNew.Add(key);
        _settings.Save();
        ApplyNewDots();
    }

    /// <summary>O DLSS mais novo foi visto nesta visita às Configurações: o selo NOVO fica até a pessoa sair da tela.</summary>
    private bool _dlssSeenThisVisit;
    private readonly List<Avalonia.Controls.Control> _commRankDots = [];

    private void InitNewDots()
    {
        FoldersOverlay.PropertyChanged += (_, e) =>
        {
            if (e.Property != IsVisibleProperty) return;
            if (!FoldersOverlay.IsVisible) { _dlssSeenThisVisit = false; ApplyNewDots(); }
            else SeenDlssIfShown();
        };
        FoldersTabGeral.Click += (_, _) => SeenDlssIfShown();
        RankingOverlay.PropertyChanged += (_, e) => { if (e.Property == IsVisibleProperty) SeenRankIfShown(); };
        ApplyNewDots();
    }

    /// <summary>A pessoa viu o DLSS mais novo: as Configurações abertas na aba Geral.</summary>
    private void SeenDlssIfShown()
    {
        if (!FoldersOverlay.IsVisible || _foldersTab != "geral" || !IsNew(NewDlss)) return;
        _dlssSeenThisVisit = true;
        MarkSeen(NewDlss);
    }

    /// <summary>A pessoa viu o ranking de jogadores: a página do ranking no modo JOGADORES.</summary>
    private void SeenRankIfShown()
    {
        if (RankingOverlay.IsVisible && _rankMode == "jogadores") MarkSeen(NewRankPlayers);
        else ApplyNewDots();
    }

    /// <summary>Acende ou apaga as bolinhas (no lançamento, ao abrir as telas e ao marcar como vista).</summary>
    private void ApplyNewDots()
    {
        var rank = IsNew(NewRankPlayers);
        var dlss = IsNew(NewDlss);
        CommNewDot.IsVisible = rank;
        FoldersNewDot.IsVisible = FoldersGeralNewDot.IsVisible = dlss;
        DlssNewBadge.IsVisible = DlssNovoUnlocked && (dlss || _dlssSeenThisVisit);
        foreach (var d in _commRankDots) d.IsVisible = rank;
    }

    /// <summary>A bolinha ao lado de um texto (a aba RANKING, o botão JOGADORES).</summary>
    private static Avalonia.Controls.Shapes.Ellipse NewDot(bool visible) => new()
    {
        Width = 7, Height = 7, Fill = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#FF6A95")),
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Margin = new Avalonia.Thickness(6, 0, 0, 0), IsVisible = visible,
    };

    /// <summary>
    /// Prévias da barra lateral: "menulongo" (muitos ports, rolada até o meio: os dois degradês), "menuarrastado" (o
    /// primeiro de INSTALADOS arrastado para o fim), "menunovidades" (a barra aberta com as bolinhas da Comunidade e das
    /// Configurações) e "confignovo" (Configurações > Geral com o NOVO do DLSS).
    /// </summary>
    internal void DemoSidebarExtras(string state)
    {
        _settings.IaPreviewUnlocked = true; // as novidades liberadas (como depois do lançamento)
        _settings.SeenNew.Clear();
        _settings.WantedPorts = [.. AllPorts.Where(p => !IsTopKey(p)).Take(12)];
        _settings.SidebarUnpinned.Clear();
        ApplyIaGate();
        DemoLibrary(collapsed: state is "menulongo" or "menuarrastado");
        if (state == "menuarrastado") DemoSidebarDrag();
        if (state == "menulongo")
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                SidebarScroll.Offset = new Avalonia.Vector(0, Math.Max(0, (SidebarScroll.Extent.Height - SidebarScroll.Viewport.Height) / 2));
                UpdateSidebarFades();
            }, Avalonia.Threading.DispatcherPriority.Background);
        if (state == "confignovo") { _foldersTab = "geral"; OpenPage(FoldersOverlay, OpenFolders); ApplyFoldersNav(); }
        if (state == "menunovidades") OpenCommunity(MuralAvailable ? MuralOverlay : RankingOverlay);
        ApplyNewDots();
    }
}
