using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace LauncherDoRafa;

/// <summary>
/// RANKING > JOGADORES (PlayersRank.cs): quem mais jogou, em horas, por 7 dias, 30 dias ou sempre. Só aparece com nome
/// quem escolhe um apelido e marca "Aparecer no ranking"; o cartão do apelido já funciona antes do lançamento, para a
/// lista começar cheia.
///
/// Chega junto com o assistente de IA, os SERVIDORES e o DLSS mais novo (IaLaunch): até lá, a lista aparece desfocada,
/// com o selo EM BREVE por cima (sem ninguém ainda, uma lista de exemplo desfocada).
/// </summary>
public partial class MainWindow
{
    private string _rankMode = "ports";
    private int _playersDays = 7;
    private PlayerRankBoard? _playersBoard;
    private bool _playersFailed;
    private int _playersLoad;
    private string? _playersNameDraft;
    private bool? _playersShowDraft;
    private string _playersNote = "";
    private IBrush _playersNoteBrush = Brushes.White;

    /// <summary>Liberado? O mesmo lançamento da IA, dos SERVIDORES e do DLSS mais novo.</summary>
    private bool PlayersRankUnlocked => _iaLaunch.Launched || IaOverrideOn;

    /// <summary>O lançamento mudou: a página aberta refeita (some o desfoque).</summary>
    private void ApplyPlayersRankGate()
    {
        if (!RankingOverlay.IsVisible) return;
        BuildRankingFilters();
        RenderRanking();
    }

    /// <summary>PORTS | JOGADORES, antes dos filtros de cada um.</summary>
    private void AddRankModeButtons()
    {
        foreach (var (key, label) in new[] { ("ports", T("Ports")), ("jogadores", T("Jogadores")) })
        {
            var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            content.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeight.Bold });
            if (key == "jogadores" && !PlayersRankUnlocked)
                content.Children.Add(new Border
                {
                    Background = new SolidColorBrush(Color.Parse("#26FF2A6D")), CornerRadius = new CornerRadius(6), Padding = new Thickness(5, 0),
                    Child = new TextBlock { Text = T("EM BREVE"), FontSize = 8, FontWeight = FontWeight.Black, Foreground = new SolidColorBrush(Color.Parse("#FF8AAE")), VerticalAlignment = VerticalAlignment.Center },
                });
            if (key == "jogadores" && ShowDot(NewRankPlayers) && _rankMode != "jogadores") content.Children.Add(NewDot(true));
            var b = new Button { Classes = { "libfilter" }, Content = content, Margin = new Thickness(0, 0, 6, 0), FontSize = 11.5, Padding = new Thickness(13, 5) };
            b.Classes.Set("selected", key == _rankMode);
            b.Click += (_, _) =>
            {
                if (_rankMode == key) return;
                _rankMode = key;
                BuildRankingFilters();
                RenderRanking();
                if (key == "jogadores") { MarkSeen(NewRankPlayers); _ = LoadPlayersAsync(force: false); }
                else _ = LoadRankingAsync(force: false);
            };
            RankingFilters.Children.Add(b);
        }
        RankingFilters.Children.Add(new Border { Width = 1, Height = 18, Background = new SolidColorBrush(Color.Parse("#33FFFFFF")), Margin = new Thickness(4, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center });
    }

    private void AddPlayersFilters()
    {
        foreach (var (days, label) in new[] { (7, T("7 dias")), (30, T("30 dias")), (0, T("Todo o tempo")) })
        {
            var b = new Button { Classes = { "libfilter" }, Content = label, Margin = new Thickness(0, 0, 6, 0), FontSize = 11.5, Padding = new Thickness(13, 5) };
            b.Classes.Set("selected", days == _playersDays);
            b.Click += (_, _) => { _playersDays = days; BuildRankingFilters(); _ = LoadPlayersAsync(force: true); };
            RankingFilters.Children.Add(b);
        }
    }

    private async Task LoadPlayersAsync(bool force)
    {
        if (PreviewMode) { RenderRanking(); return; }
        if (!force && _playersBoard is { } have && have.Days == _playersDays) { RenderRanking(); return; }
        var load = ++_playersLoad;
        RankingNote.Text = T("Carregando…");
        RankingRefreshBtn.IsEnabled = false;
        try
        {
            var board = await PlayersRank.LoadAsync(_cfg, _playersDays, _settings.InstallId, _cts.Token);
            if (load != _playersLoad) return;
            _playersFailed = board is null;
            if (board is not null) _playersBoard = board;
            if (_rankMode == "jogadores") RenderRanking();
        }
        catch (OperationCanceledException) { }
        finally { if (load == _playersLoad) RankingRefreshBtn.IsEnabled = true; }
    }

    private void RenderPlayersRank()
    {
        RankingList.Children.Clear();
        var on = PlayersRankUnlocked;
        var board = _playersBoard is { } pb && pb.Days == _playersDays ? pb : null;
        var me = board?.Me;
        var period = _playersDays switch { 7 => T("nos últimos 7 dias"), 30 => T("nos últimos 30 dias"), _ => T("desde o começo") };

        RankingPcText.Text = me is { Hours: > 0 }
            ? F("Você: {0} {1}", PlayersRank.Hours(me.Hours), period) + (me.PlaceAll is { } pa && board is not null ? " · " + F("#{0} de {1}", pa, board.Players.ToString("N0", Tr.Culture)) : "")
            : board is null ? "" : F("Você ainda não tem partida {0}", period);

        RankingList.Children.Add(PlayersMeCard(me));

        // a lista: de verdade se liberado; antes do lançamento, desfocada (a de verdade, ou uma de exemplo se ninguém entrou)
        var rows = board?.Top ?? [];
        if (!on && rows.Count < 6) rows = SamplePlayers();
        var list = new StackPanel { Spacing = 6 };
        if (rows.Count == 0)
            list.Children.Add(Line(board is null
                ? (_playersFailed ? T("Não deu para carregar o ranking agora. Confira a internet e clique em RECARREGAR.") : T("Carregando…"))
                : T("Ninguém escolheu aparecer ainda. Escolha o seu apelido acima e seja o primeiro!"), 12, _playersFailed ? "#FFD166" : "#B3FFFFFF"));
        foreach (var r in rows) list.Children.Add(PlayerRow(r));

        if (on) { RankingList.Children.Add(list); }
        else
        {
            list.Effect = new BlurEffect { Radius = 9 };
            list.IsHitTestVisible = false;
            list.Opacity = 0.75;
            var soon = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 34, 0, 0), MaxWidth = 460,
                Background = new SolidColorBrush(Color.Parse("#E60E0A14")), BorderBrush = new SolidColorBrush(Color.Parse("#73FF6A95")), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(16), Padding = new Thickness(22, 16), BoxShadow = BoxShadows.Parse("0 10 40 0 #80000000"),
                Child = new StackPanel
                {
                    Spacing = 6, HorizontalAlignment = HorizontalAlignment.Center,
                    Children =
                    {
                        new Border { HorizontalAlignment = HorizontalAlignment.Center, Child = SoonPill() },
                        new TextBlock { Text = T("Ranking de jogadores"), FontFamily = new FontFamily("avares://LauncherDoRafa/Assets/Fonts#Bebas Neue"), FontSize = 34, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, -6) },
                        new TextBlock
                        {
                            Text = T("Quem mais joga, em horas, nos últimos 7 dias, 30 dias e desde o começo. Chega junto com o assistente de IA: escolha o seu apelido aqui em cima e você já entra na lista quando abrir."),
                            FontSize = 12, Foreground = IaText2, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, LineHeight = 18,
                        },
                    },
                },
            };
            RankingList.Children.Add(new Grid { MinHeight = 260, Children = { list, soon } });
        }

        RankingNote.Text = _playersFailed && board is not null ? T("Sem internet: mostrando a última lista guardada.")
            : T("As horas das partidas abertas pelo launcher, de todos os ports (cada partida conta até 12 h). Só aparece com nome quem escolhe.");
        RankingNote.Foreground = _playersFailed ? Yellow : new SolidColorBrush(Color.Parse("#B8B2C6"));
    }

    /// <summary>O cartão da pessoa: o apelido, o "aparecer no ranking" e SALVAR (funciona antes do lançamento).</summary>
    private Control PlayersMeCard(PlayerRankMe? me)
    {
        var name = new TextBox
        {
            Text = _playersNameDraft ?? me?.Name ?? "", Watermark = T("Seu apelido"), MaxLength = PlayersRank.MaxName, Width = 200, FontSize = 12.5,
            Padding = new Thickness(10, 6), VerticalAlignment = VerticalAlignment.Center,
        };
        name.TextChanged += (_, _) => _playersNameDraft = name.Text;
        var show = new CheckBox { Content = T("Aparecer no ranking"), IsChecked = _playersShowDraft ?? me?.Shown ?? true, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        show.IsCheckedChanged += (_, _) => _playersShowDraft = show.IsChecked == true;
        var save = new Button { Classes = { "ghost" }, Content = T("SALVAR"), Height = 32, Padding = new Thickness(16, 0), FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        var note = new TextBlock { Text = _playersNote, FontSize = 11, Foreground = _playersNoteBrush, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0), IsVisible = _playersNote.Length > 0 };
        save.Click += async (_, _) =>
        {
            var wanted = show.IsChecked == true;
            if (wanted && PlayersRank.Clean(name.Text).Length < 2) { SetPlayersNote(T("Use de 2 a 20 letras, sem links."), Yellow); return; }
            save.IsEnabled = false;
            var (ok, error) = PreviewMode ? (true, "") : await PlayersRank.SaveAsync(_cfg, _settings.InstallId, name.Text ?? "", wanted, _cts.Token);
            save.IsEnabled = true;
            if (!ok) { SetPlayersNote(error, Yellow); return; }
            _playersNameDraft = null;
            _playersShowDraft = null;
            _playersNote = wanted ? T("Salvo! Seu apelido aparece no ranking.") : T("Salvo! Você não aparece no ranking.");
            _playersNoteBrush = Green;
            await LoadPlayersAsync(force: true);
        };

        void SetPlayersNote(string text, IBrush brush)
        {
            _playersNote = text;
            _playersNoteBrush = brush;
            note.Text = text;
            note.Foreground = brush;
            note.IsVisible = text.Length > 0;
        }

        var row = new StackPanel { Orientation = Orientation.Horizontal, Children = { name, show, save } };
        var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        head.Children.Add(new TextBlock { Text = T("SEU APELIDO NO RANKING"), FontSize = 10, FontWeight = FontWeight.ExtraBold, LetterSpacing = 1.2, Foreground = IaMuted, VerticalAlignment = VerticalAlignment.Center });
        if (me is { Hidden: true }) head.Children.Add(VersionPill(T("TIRADO PELA MODERAÇÃO"), "#FF9AA5"));
        else if (me?.Place is { } p && PlayersRankUnlocked) head.Children.Add(VersionPill(F("VOCÊ É O #{0}", p), "#3DDC97"));
        return new Border
        {
            Background = new SolidColorBrush(Color.Parse("#0FFFFFFF")), BorderBrush = new SolidColorBrush(Color.Parse("#337C5CFF")), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10), Margin = new Thickness(0, 0, 0, 4),
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    head,
                    new TextBlock { Text = T("Só aparece quem escolhe. O nome é público: nada de links ou ofensas (a moderação tira)."), FontSize = 11, Foreground = new SolidColorBrush(Color.Parse("#B8B2C6")), TextWrapping = TextWrapping.Wrap },
                    row, note,
                },
            },
        };
    }

    private Control PlayerRow(PlayerRankRow r)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        grid.Children.Add(new TextBlock
        {
            Text = "#" + r.Place, Width = 44, FontFamily = new FontFamily("avares://LauncherDoRafa/Assets/Fonts#Bebas Neue"), FontSize = 24, VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush(Color.Parse(r.Place switch { 1 => "#FFD166", 2 => "#D7D0E3", 3 => "#E0A36B", _ => "#80FFFFFF" })),
        });
        var info = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        var head = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        head.Children.Add(new TextBlock { Text = r.Name, FontSize = 13.5, FontWeight = FontWeight.Bold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
        if (r.Me) head.Children.Add(VersionPill(T("VOCÊ"), "#FF6A95"));
        info.Children.Add(head);
        if (r.PortName.Length > 0)
            info.Children.Add(new TextBlock { Text = F("Mais jogado: {0}", r.PortName), FontSize = 11, Foreground = new SolidColorBrush(Color.Parse("#B8B2C6")) });
        Grid.SetColumn(info, 1);
        grid.Children.Add(info);
        var hours = new TextBlock { Text = PlayersRank.Hours(r.Hours), FontSize = 20, FontWeight = FontWeight.Black, Foreground = new SolidColorBrush(Color.Parse(r.Place <= 3 ? "#3DDC97" : "#E6FFFFFF")), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 4, 0) };
        Grid.SetColumn(hours, 2);
        grid.Children.Add(hours);
        return new Border
        {
            Background = new SolidColorBrush(Color.Parse(r.Me ? "#1AFF6A95" : "#0AFFFFFF")), BorderBrush = new SolidColorBrush(Color.Parse(r.Me ? "#73FF6A95" : "#1FFFFFFF")),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 8), Child = grid,
        };
    }

    /// <summary>A lista de exemplo do "em breve" (fica desfocada: só para dar a ideia).</summary>
    private static List<PlayerRankRow> SamplePlayers() =>
    [
        new(1, "NightRider", 41.5, "VODKA", false), new(2, "Lucia_BR", 37.2, "larp", false), new(3, "Jason77", 33.0, "Donnie", false),
        new(4, "ViceKing", 28.4, "larp AMD", false), new(5, "Rafa", 25.9, "VODKA", false), new(6, "Morena RP", 22.1, "Darner", false),
        new(7, "Turbo", 19.6, "larp", false), new(8, "Cal Hampton", 17.3, "Donnie AMD", false),
    ];

    /// <summary>Para as prévias: "rankingjogadores" (liberado) e "rankingjogadoresembreve" (o em breve desfocado).</summary>
    internal void DemoPlayersRank(bool unlocked)
    {
        if (unlocked) _iaLaunch.Set(new IaProxyStatus(true, [], 20, 60, Lancado: true), DateTime.UtcNow);
        _playersBoard = PlayersRank.Parse("""
            {"dias":7,"jogadores":1873,"top":[
             {"posicao":1,"apelido":"NightRider","horas":41.5,"port_nome":"VODKA"},
             {"posicao":2,"apelido":"Lucia_BR","horas":37.2,"port_nome":"larp"},
             {"posicao":3,"apelido":"Jason77","horas":33.0,"port_nome":"Donnie"},
             {"posicao":4,"apelido":"ViceKing","horas":28.4,"port_nome":"larp AMD"},
             {"posicao":5,"apelido":"Rafa","horas":25.9,"port_nome":"VODKA","eu":true},
             {"posicao":6,"apelido":"Morena RP","horas":22.1,"port_nome":"Darner"},
             {"posicao":7,"apelido":"Turbo","horas":0.7,"port_nome":"larp"}],
             "eu":{"horas":25.9,"posicao_geral":12,"posicao":5,"port_nome":"VODKA","apelido":"Rafa","mostrar":true,"oculto":false}}
            """);
        if (!unlocked) _playersBoard = _playersBoard! with { Top = [] };
        _rankMode = "jogadores";
        RankingOverlay.IsVisible = true;
        BuildRankingFilters();
        RenderRanking();
    }
}
