using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace LauncherDoRafa;

/// <summary>
/// LIBERAR ESPAÇO, no topo do ESPAÇO USADO (Configurações): o pessoal não achava onde limpar o cache (Discord, 11/12/2026).
/// Um botão que apaga de uma vez o cache de shaders de todos os ports e o do Windows e do driver da placa de vídeo
/// (SystemCaches: o D3DSCache e as pastas da NVIDIA, AMD e Intel em AppData, que é onde o disco enche sem ninguém ver),
/// e uma linha só para o do Windows e do driver. Nunca saves nem configurações. O ⋯ de cada port na Biblioteca também
/// leva para cá ("Limpar o cache…"), já com o cache dele esperando o CONFIRMAR.
/// </summary>
public partial class MainWindow
{
    /// <summary>As marcas do "clique de novo para confirmar" (o mesmo _clearArmed das linhas de cada port).</summary>
    private const string ArmAll = "<todos os caches>", ArmSystem = "<cache do windows>";

    /// <summary>O bloco LIBERAR ESPAÇO: quanto dá para liberar e o botão que limpa tudo.</summary>
    private Control SpaceCleanupHeader(List<SpacePart> parts, CancellationToken ct)
    {
        var caches = parts.SelectMany(CachesOf).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var system = PreviewMode ? [] : SystemCaches.Dirs();
        var title = new TextBlock { Text = T("Disco cheio? Limpe os caches"), FontSize = 13, FontWeight = FontWeight.Bold, Foreground = Brushes.White };
        var note = new TextBlock
        {
            Text = T("Apaga o cache de shaders de todos os ports e o do Windows e da placa de vídeo. Saves e configurações ficam. O jogo monta os shaders de novo (engasga no começo; pré-compilar resolve)."),
            FontSize = 11.5, Foreground = new SolidColorBrush(Color.Parse("#B8B2C6")), TextWrapping = TextWrapping.Wrap,
        };
        var btn = new Button { Content = _clearArmed == ArmAll ? T("CONFIRMAR") : T("LIMPAR TODOS OS CACHES"), Padding = new Thickness(14, 8), FontSize = 11, VerticalAlignment = VerticalAlignment.Center,
                               IsEnabled = caches.Count + system.Count > 0 || PreviewMode };
        btn.Classes.Add(_clearArmed == ArmAll ? "primary" : "ghost");
        ToolTip.SetTip(btn, T("Apaga o cache de shaders de todos os ports e o do Windows e da placa de vídeo (o jogo monta de novo)"));
        btn.Click += async (_, _) => await ClearAllCachesAsync();
        var texts = new StackPanel { Spacing = 2, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, Children = { title, note } };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { texts, btn } };
        Grid.SetColumn(btn, 1);
        _ = Task.Run(() => caches.Concat(system).Sum(d => FolderSize(d, ct)), ct).ContinueWith(t =>
        {
            if (!t.IsCompletedSuccessfully || ct.IsCancellationRequested) return;
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                title.Text = t.Result > 0 ? F("Disco cheio? Dá para liberar {0}", Size(t.Result)) : T("Os caches já estão vazios"));
        }, TaskScheduler.Default);
        return new Border
        {
            CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 10), Margin = new Thickness(0, 2, 0, 4),
            Background = new SolidColorBrush(Color.Parse("#14FF7AA2")), BorderBrush = new SolidColorBrush(Color.Parse("#40FF7AA2")), BorderThickness = new Thickness(1),
            Child = grid,
        };
    }

    /// <summary>A linha do cache do Windows e do driver (fora do launcher: não entra no total), com o LIMPAR dela. null = não há.</summary>
    private Control? SystemCacheRow(CancellationToken ct)
    {
        var dirs = PreviewMode ? [] : SystemCaches.Dirs();
        var move = SystemCacheMoveLine();
        if (dirs.Count == 0 && move is null && !PreviewMode) return null;
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"), Margin = new Thickness(0, 2, 0, 0) };
        row.Children.Add(new Avalonia.Controls.Shapes.Ellipse { Width = 9, Height = 9, Stroke = new SolidColorBrush(Color.Parse("#CCFFFFFF")), StrokeThickness = 1.5,
                                                               VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        var name = new TextBlock { Text = T("Cache do Windows e da placa de vídeo"), FontSize = 12.5, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White,
                                   VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        ToolTip.SetTip(name, T("Fora do launcher, no AppData do Windows: o cache de shaders do DirectX (D3DSCache) e o do driver (NVIDIA, AMD, Intel). É de todos os jogos do PC.")
                             + (dirs.Count > 0 ? "\n" + string.Join("\n", dirs) : ""));
        Grid.SetColumn(name, 1);
        row.Children.Add(name);
        var size = new TextBlock { Text = PreviewMode ? "15,9 GB" : "…", FontSize = 12, Foreground = new SolidColorBrush(Color.Parse("#CCFFFFFF")), VerticalAlignment = VerticalAlignment.Center,
                                   Margin = new Thickness(10, 0), MinWidth = 70, TextAlignment = TextAlignment.Right };
        Grid.SetColumn(size, 2);
        row.Children.Add(size);
        var clear = new Button { Content = _clearArmed == ArmSystem ? T("CONFIRMAR") : T("LIMPAR CACHE"), Padding = new Thickness(10, 5), FontSize = 10 };
        clear.Classes.Add("ghost");
        ToolTip.SetTip(clear, T("Apaga o cache de shaders do Windows e do driver (todos os jogos montam de novo)"));
        clear.Click += async (_, _) => await ClearAllCachesAsync(systemOnly: true);
        Grid.SetColumn(clear, 3);
        row.Children.Add(clear);
        if (!PreviewMode)
            _ = Task.Run(() => dirs.Sum(d => FolderSize(d, ct)), ct).ContinueWith(t =>
            {
                if (!t.IsCompletedSuccessfully || ct.IsCancellationRequested) return;
                Avalonia.Threading.Dispatcher.UIThread.Post(() => size.Text = Size(t.Result));
            }, TaskScheduler.Default);
        if (dirs.Count == 0 && !PreviewMode) clear.IsEnabled = false;
        Control result = move is null ? row : new StackPanel { Spacing = 2, Children = { row, move } };
        if (_focusCacheRow || _clearArmed == ArmCacheBack) // depois de mover (ou com o CONFIRMAR armado): a linha à vista
        {
            _focusCacheRow = false;
            result.AttachedToVisualTree += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(() => result.BringIntoView(), Avalonia.Threading.DispatcherPriority.Background);
        }
        return result;
    }

    // ---- MOVER PARA OUTRO DISCO (o cache do Windows e do driver): SystemCacheMove

    /// <summary>A marca do "clique de novo" do VOLTAR.</summary>
    private const string ArmCacheBack = "<cache do windows de volta>";
    /// <summary>Prévia: mostra o cache como já movido.</summary>
    private bool _demoCacheMoved;
    /// <summary>O próximo OpenFolders rola até a linha do cache do Windows (o resultado do MOVER/VOLTAR aparece perto dela).</summary>
    private bool _focusCacheRow;

    /// <summary>O de verdade só no Windows (a junção); nos outros sistemas a opção nem aparece.</summary>
    private static ICacheDisk? CacheDisk() => OperatingSystem.IsWindows() ? new WindowsCacheDisk() : null;

    /// <summary>"C:" (o disco do AppData).</summary>
    private static string SystemDrive(string local) => (System.IO.Path.GetPathRoot(local) is { Length: > 0 } r ? r : "C:\\").TrimEnd('\\', '/');

    /// <summary>
    /// A linha embaixo do cache do Windows: onde ele fica e o MOVER PARA OUTRO DISCO, ou para onde foi e o VOLTAR PARA O C:
    /// (mais o MOVER OS NOVOS, quando o driver criou uma pasta nova depois). null = fora do Windows.
    /// </summary>
    private Control? SystemCacheMoveLine()
    {
        string drive, text;
        var buttons = new List<(string Text, string Tip, bool Primary, Func<Task> Run)>();
        var dim = new SolidColorBrush(Color.Parse("#B8B2C6"));
        IBrush color = dim;
        if (PreviewMode)
        {
            drive = "C:";
            text = _demoCacheMoved ? F("Agora fica em {0}. No {1} ficou só um atalho para lá.", @"D:\Cache de shaders", drive)
                                   : F("Está no {0}, no AppData. Se esse disco estiver cheio, dá para levar para outro.", drive);
            if (_demoCacheMoved) buttons.Add((_clearArmed == ArmCacheBack ? T("CONFIRMAR") : F("VOLTAR PARA O {0}", drive), F("Traz o cache de volta para o {0}", drive), false, () => Task.CompletedTask));
            else buttons.Add((T("MOVER PARA OUTRO DISCO"), T("Leva o cache para uma pasta em outro disco. No lugar fica um atalho, e os jogos continuam achando o cache."), false, () => Task.CompletedTask));
        }
        else
        {
            if (CacheDisk() is not { } disk) return null;
            var (local, low) = SystemCaches.Roots();
            if (local is not { Length: > 0 }) return null;
            drive = SystemDrive(local);
            var linked = SystemCacheMove.Linked(local, low, disk);
            var saved = _settings.SystemCacheDest is { Length: > 0 } sd ? sd : null;
            var where = saved ?? (linked is [var first, ..] ? SystemCacheMove.RootOf(first.Source, first.Target, local, low) ?? System.IO.Path.GetDirectoryName(first.Target) : null);
            var missing = linked.Any(l => !Directory.Exists(l.Target));
            var notMoved = SystemCaches.Candidates(local, low).Count(c => Directory.Exists(c) && disk.LinkTarget(c) is null);
            if (linked.Count == 0)
            {
                text = F("Está no {0}, no AppData. Se esse disco estiver cheio, dá para levar para outro.", drive);
                buttons.Add((T("MOVER PARA OUTRO DISCO"), T("Leva o cache para uma pasta em outro disco. No lugar fica um atalho, e os jogos continuam achando o cache."), false, () => MoveSystemCachesAsync(null)));
            }
            else
            {
                text = missing ? F("Fica em {0}, mas esse disco não está conectado. Os jogos não guardam shaders até ele voltar.", where)
                     : notMoved > 0 ? F("Fica em {0}. Apareceram pastas novas no {1}: dá para mover elas também.", where, drive)
                     : F("Agora fica em {0}. No {1} ficou só um atalho para lá.", where, drive);
                if (missing) color = Yellow;
                if (notMoved > 0 && !missing && where is not null)
                    buttons.Add((T("MOVER AS NOVAS"), T("Leva as pastas novas para o mesmo lugar"), false, () => MoveSystemCachesAsync(where)));
                buttons.Add((_clearArmed == ArmCacheBack ? T("CONFIRMAR") : F("VOLTAR PARA O {0}", drive), F("Traz o cache de volta para o {0}", drive), _clearArmed == ArmCacheBack,
                             () => MoveSystemCachesBackAsync()));
            }
        }
        var line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(17, 0, 0, 0) };
        line.Children.Add(new TextBlock { Text = text, FontSize = 11, Foreground = color, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        foreach (var (label, tip, primary, run) in buttons)
        {
            var b = new Button { Content = label, Padding = new Thickness(10, 5), FontSize = 10 };
            b.Classes.Add(primary ? "primary" : "ghost");
            ToolTip.SetTip(b, tip);
            b.Click += async (_, _) => await run();
            panel.Children.Add(b);
        }
        Grid.SetColumn(panel, 1);
        line.Children.Add(panel);
        return line;
    }

    /// <summary>O nome curto de uma pasta de cache para as mensagens: D3DSCache, AMD\DxcCache.</summary>
    private static string CacheName(string dir, string local, string? low) =>
        System.IO.Path.GetRelativePath(low is { Length: > 0 } && dir.StartsWith(low, StringComparison.OrdinalIgnoreCase) ? low : local, dir);

    /// <summary>A mensagem do fim (mover ou voltar): o que deu, o que estava em uso e o que falhou.</summary>
    private void ShowCacheMoveResult(CacheMoveResult r, string done, string local, string? low)
    {
        var lines = new List<string>();
        if (r.InUse.Count > 0)
            lines.Add(F("Em uso, ficaram como estavam: {0}. Feche os jogos e programas com sobreposição (Steam, Discord, NVIDIA App, AMD Adrenalin) e tente de novo.",
                        string.Join(", ", r.InUse.Select(d => CacheName(d, local, low)))));
        foreach (var (dir, error) in r.Failed) lines.Add(F("Não deu para mover {0}: {1}", CacheName(dir, local, low), error));
        if (r.Leftovers.Count > 0) lines.Add(F("Sobrou uma cópia antiga (já copiada, pode apagar): {0}", string.Join(", ", r.Leftovers)));
        FoldersNote.Foreground = r.Failed.Count > 0 ? Red : lines.Count > 0 ? Yellow : Green;
        FoldersNote.Text = string.Join("\n", (r.Done.Count > 0 || lines.Count == 0 ? [done] : new List<string>()).Concat(lines));
    }

    /// <summary>MOVER PARA OUTRO DISCO (ou MOVER AS NOVAS, com <paramref name="dest"/> já escolhido).</summary>
    private async Task MoveSystemCachesAsync(string? dest)
    {
        if (_foldersBusy || CacheDisk() is not { } disk) return;
        if (FoldersBlockedReason() is { } why) { FoldersNote.Foreground = Yellow; FoldersNote.Text = why; return; }
        _clearArmed = null;
        if (dest is null)
        {
            var picked = await PickFoldersAsync(new FolderPickerOpenOptions
            {
                Title = T("Escolha uma pasta em outro disco para o cache de shaders do Windows e da placa de vídeo"),
                AllowMultiple = false,
            });
            if (picked.FirstOrDefault()?.TryGetLocalPath() is not { Length: > 0 } path) return;
            dest = SystemCacheMove.TargetFor(path);
        }
        var (local, low) = SystemCaches.Roots();
        _foldersBusy = true;
        FoldersList.IsEnabled = FoldersSummary.IsEnabled = false;
        FoldersNote.Foreground = Yellow;
        FoldersNote.Text = T("Conferindo o espaço...");
        try
        {
            var target = dest;
            var (plan, size) = await Task.Run(() =>
            {
                var p = SystemCacheMove.Plan(local, low, target, disk);
                return (p, p.Where(s => s.Exists).Sum(s => SystemCacheMove.SizeOf(s.Source)));
            });
            if (SystemCacheMove.WhyNot(dest, local, low, size, disk) is { } no)
            {
                FoldersNote.Foreground = Red;
                FoldersNote.Text = no;
                return;
            }
            FoldersNote.Text = T("Movendo... não feche o launcher.");
            var progress = Throttle(new Progress<(long Done, long Total)>(p =>
                FoldersNote.Text = F("Movendo... {0} de {1}. Não feche o launcher.", Size(p.Done), Size(p.Total))));
            var result = await Task.Run(() => SystemCacheMove.MoveOut(plan, disk, progress, _cts.Token));
            if (result.Done.Count > 0 || SystemCacheMove.Linked(local, low, disk).Count > 0)
            {
                _settings.SystemCacheDest = dest;
                _settings.Save();
            }
            _focusCacheRow = true;
            OpenFolders();
            ShowCacheMoveResult(result, F("✓ Pronto. O cache do Windows e da placa de vídeo agora fica em {0}.", dest), local, low);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            FoldersNote.Foreground = Red;
            FoldersNote.Text = F("Não deu para mover: {0}", ex.Message);
        }
        finally
        {
            _foldersBusy = false;
            FoldersList.IsEnabled = FoldersSummary.IsEnabled = true;
        }
    }

    /// <summary>VOLTAR PARA O C: (dois cliques): traz os arquivos de volta e tira as junções.</summary>
    private async Task MoveSystemCachesBackAsync()
    {
        if (_foldersBusy || CacheDisk() is not { } disk) return;
        if (FoldersBlockedReason() is { } why) { FoldersNote.Foreground = Yellow; FoldersNote.Text = why; return; }
        var (local, low) = SystemCaches.Roots();
        var drive = SystemDrive(local);
        if (_clearArmed != ArmCacheBack)
        {
            _clearArmed = ArmCacheBack;
            _focusCacheRow = true;
            OpenFolders();
            FoldersNote.Foreground = Yellow;
            FoldersNote.Text = F("Clique em CONFIRMAR para trazer o cache de volta para o {0}. Ele vai ocupar espaço no {0} de novo.", drive);
            return;
        }
        _clearArmed = null;
        _foldersBusy = true;
        FoldersList.IsEnabled = FoldersSummary.IsEnabled = false;
        FoldersNote.Foreground = Yellow;
        FoldersNote.Text = T("Conferindo o espaço...");
        try
        {
            var linked = SystemCacheMove.Linked(local, low, disk);
            var size = await Task.Run(() => linked.Sum(l => SystemCacheMove.SizeOf(l.Target)));
            if (SystemCacheMove.WhyNotBack(local, size, disk) is { } no)
            {
                FoldersNote.Foreground = Red;
                FoldersNote.Text = no;
                return;
            }
            FoldersNote.Text = T("Movendo... não feche o launcher.");
            var progress = Throttle(new Progress<(long Done, long Total)>(p =>
                FoldersNote.Text = F("Movendo... {0} de {1}. Não feche o launcher.", Size(p.Done), Size(p.Total))));
            var dest = _settings.SystemCacheDest is { Length: > 0 } d ? d : null;
            var result = await Task.Run(() => SystemCacheMove.MoveBack(linked.Select(l => l.Source).ToList(), disk, dest, progress, _cts.Token));
            if (SystemCacheMove.Linked(local, low, disk).Count == 0)
            {
                _settings.SystemCacheDest = "";
                _settings.Save();
            }
            _focusCacheRow = true;
            OpenFolders();
            ShowCacheMoveResult(result, F("✓ O cache voltou para o {0}.", drive), local, low);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            FoldersNote.Foreground = Red;
            FoldersNote.Text = F("Não deu para mover: {0}", ex.Message);
        }
        finally
        {
            _foldersBusy = false;
            FoldersList.IsEnabled = FoldersSummary.IsEnabled = true;
        }
    }

    /// <summary>Prévias: cachedisco (no C:, com o MOVER) e cachemovido (já no D:, com o VOLTAR).</summary>
    internal void DemoCacheDisk(string state)
    {
        SetStatus(T("Tudo certo! Você já está na versão mais recente."), Green);
        Progress.IsVisible = false;
        SetPrimary(T("JOGAR"), PlayIcon, null);
        _demoCacheMoved = state == "cachemovido";
        _foldersTab = "space";
        _focusCacheRow = true;
        OpenFolders();
        if (_demoCacheMoved)
        {
            FoldersNote.Foreground = Green;
            FoldersNote.Text = F("✓ Pronto. O cache do Windows e da placa de vídeo agora fica em {0}.", @"D:\Cache de shaders");
        }
    }


    /// <summary>
    /// Apaga os caches de shaders: os de todos os ports e os do Windows e do driver (ou só estes). Dois cliques (o segundo
    /// confirma). O que estiver em uso por outro programa fica. Com o cache dos ports apagado, a pré-compilação feita não
    /// vale mais.
    /// </summary>
    private async Task ClearAllCachesAsync(bool systemOnly = false)
    {
        if (_foldersBusy) return;
        if (FoldersBlockedReason() is { } why) { FoldersNote.Foreground = Yellow; FoldersNote.Text = why; return; }
        var arm = systemOnly ? ArmSystem : ArmAll;
        if (_clearArmed != arm)
        {
            _clearArmed = arm;
            OpenFolders();
            FoldersNote.Foreground = Yellow;
            FoldersNote.Text = systemOnly
                ? T("Clique em CONFIRMAR para apagar o cache de shaders do Windows e da placa de vídeo. É de todos os jogos do PC: cada um monta o dele de novo.")
                : T("Clique em CONFIRMAR para apagar o cache de shaders de todos os ports e o do Windows e da placa de vídeo. Os saves ficam. O jogo vai montar tudo de novo.");
            return;
        }
        _clearArmed = null;
        _foldersBusy = true;
        FoldersList.IsEnabled = FoldersSummary.IsEnabled = false;
        FoldersNote.Foreground = Yellow;
        FoldersNote.Text = T("Apagando...");
        try
        {
            var dirs = SystemCaches.Dirs();
            if (!systemOnly)
                dirs.AddRange(SpaceParts().SelectMany(CachesOf).Distinct(StringComparer.OrdinalIgnoreCase)); // o Darner: o cache-next e o cache antigo
            long freed = 0;
            foreach (var dir in dirs) freed += await PortData.ClearAsync(dir);
            if (!systemOnly)
            {
                _settings.Preloads.Clear(); // sem cache, nenhuma pré-compilação feita vale mais
                _settings.Save();
                RefreshPreloadStatus();
            }
            OpenFolders();
            FoldersNote.Foreground = Green;
            FoldersNote.Text = F("✓ {0} liberados.", Size(freed));
        }
        catch (Exception ex)
        {
            FoldersNote.Foreground = Red;
            FoldersNote.Text = F("Não deu para apagar: {0}", ex.Message);
        }
        finally
        {
            _foldersBusy = false;
            FoldersList.IsEnabled = FoldersSummary.IsEnabled = true;
        }
    }

    /// <summary>"Limpar o cache…" no ⋯ do port: abre o ESPAÇO USADO com o cache dele já esperando o CONFIRMAR.</summary>
    private void OpenClearCacheOf(string port)
    {
        if (SpaceParts().FirstOrDefault(p => p.Port == port) is not { } part || CachesOf(part) is not [var cache, ..]) { OpenFolders(); return; }
        _clearArmed = cache;
        OpenFolders();
        FoldersNote.Foreground = Yellow;
        FoldersNote.Text = F("Clique em CONFIRMAR, na linha do {0}, para apagar o cache de shaders dele. O jogo vai montar tudo de novo.", InfoOf(port).Name);
    }
}
