using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace LauncherDoRafa;

/// <summary>A ordem arrastada dos ports da barra lateral (sem tela: testada em Tests).</summary>
public static class SidebarDrag
{
    /// <summary>
    /// A lista na ordem que a pessoa escolheu: os que estão em <paramref name="order"/> primeiro, nessa ordem; os outros
    /// (instalados depois) no fim, na ordem de <paramref name="ranked"/>.
    /// </summary>
    public static List<string> Apply(IReadOnlyList<string> ranked, IReadOnlyList<string> order)
    {
        if (order.Count == 0) return [.. ranked];
        var pos = new Dictionary<string, int>();
        for (var i = 0; i < order.Count; i++) pos.TryAdd(order[i], i);
        return [.. ranked.Select((p, i) => (p, i)).OrderBy(x => pos.TryGetValue(x.p, out var k) ? k : order.Count + x.i).Select(x => x.p)];
    }

    /// <summary>Para onde vai o port arrastado: o índice entre os outros, pelo meio de cada um (y = o ponteiro).</summary>
    public static int Target(IReadOnlyList<double> centers, double y)
    {
        var i = 0;
        while (i < centers.Count && y > centers[i]) i++;
        return i;
    }
}

/// <summary>
/// Arrastar os ports de INSTALADOS na barra lateral para mudar a ordem (pedido do usuário, 14/12): segurar e mover uns
/// pixels começa o arrasto; os outros abrem espaço na hora; soltar guarda a ordem (Settings.SidebarOrder). O Donnie
/// (fixo no topo) e os ARQUIVADOS não arrastam. Um arrasto não vira clique. Perto da borda, a lista rola sozinha.
/// E o degradê em cima e embaixo da lista quando tem mais port para rolar.
/// </summary>
public partial class MainWindow
{
    private const double DragStart = 6;
    private Button? _dragBtn;
    private string? _dragPort;
    private Point _dragFrom;
    private bool _dragging;

    private void InitSidebarDrag()
    {
        SidebarList.AddHandler(PointerPressedEvent, OnSidebarPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        SidebarList.AddHandler(PointerMovedEvent, OnSidebarMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
        SidebarList.AddHandler(PointerReleasedEvent, OnSidebarReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        SidebarList.AddHandler(PointerCaptureLostEvent, (_, _) => EndSidebarDrag(save: _dragging), RoutingStrategies.Bubble, handledEventsToo: true);
        SidebarScroll.ScrollChanged += (_, _) => UpdateSidebarFades();
        SidebarScroll.SizeChanged += (_, _) => UpdateSidebarFades();
        SidebarList.SizeChanged += (_, _) => UpdateSidebarFades();
    }

    /// <summary>O degradê de cima aparece depois de rolar um pouco; o de baixo, enquanto tem mais lista embaixo.</summary>
    private void UpdateSidebarFades()
    {
        var max = SidebarScroll.Extent.Height - SidebarScroll.Viewport.Height;
        SidebarFadeTop.Opacity = max > 1 ? Math.Clamp(SidebarScroll.Offset.Y / 30, 0, 1) : 0;
        SidebarFadeBottom.Opacity = max > 1 ? Math.Clamp((max - SidebarScroll.Offset.Y) / 30, 0, 1) : 0;
    }

    /// <summary>Os ports de INSTALADOS que estão na lista agora (os que dá para arrastar), na ordem da tela.</summary>
    private List<(string Port, Button Btn)> DraggablePorts() =>
        SidebarList.Children.OfType<Button>()
            .Select(b => (Port: _cards.FirstOrDefault(c => ReferenceEquals(c.Value.Button, b)).Key, Btn: b))
            .Where(x => x.Port is not null && !IsTopKey(x.Port) && !IsArchived(x.Port))
            .ToList()!;

    private void OnSidebarPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(SidebarList).Properties.IsLeftButtonPressed) return;
        var btn = (e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true);
        var hit = DraggablePorts().FirstOrDefault(x => ReferenceEquals(x.Btn, btn));
        if (hit.Port is null) return;
        _dragBtn = hit.Btn;
        _dragPort = hit.Port;
        _dragFrom = e.GetPosition(SidebarList);
        _dragging = false;
    }

    private void OnSidebarMoved(object? sender, PointerEventArgs e)
    {
        if (_dragBtn is null) return;
        var at = e.GetPosition(SidebarList);
        if (!_dragging)
        {
            if (Math.Abs(at.Y - _dragFrom.Y) < DragStart) return;
            if (DraggablePorts().Count < 2) { _dragBtn = null; return; }
            _dragging = true;
            _dragBtn.Opacity = 0.75;
            _dragBtn.ZIndex = 5;
            ToolTip.SetIsOpen(_dragBtn, false);
        }
        e.Handled = true;
        // os outros abrem espaço: o arrastado vai para antes do primeiro cujo meio está abaixo do ponteiro
        var others = DraggablePorts().Where(x => !ReferenceEquals(x.Btn, _dragBtn)).ToList();
        var centers = others.Select(x => x.Btn.Bounds.Y + x.Btn.Bounds.Height / 2).ToList();
        var target = SidebarDrag.Target(centers, at.Y);
        var anchor = target < others.Count ? others[target].Btn : null;
        var from = SidebarList.Children.IndexOf(_dragBtn);
        var to = anchor is not null ? SidebarList.Children.IndexOf(anchor) : SidebarList.Children.IndexOf(others[^1].Btn) + 1;
        if (to > from) to--; // tirar o arrastado da lista puxa os de baixo uma casa para cima
        if (to != from && to >= 0)
        {
            SidebarList.Children.RemoveAt(from);
            SidebarList.Children.Insert(Math.Min(to, SidebarList.Children.Count), _dragBtn);
        }
        // perto da borda, a lista rola
        var inView = e.GetPosition(SidebarScroll).Y;
        var max = Math.Max(0, SidebarScroll.Extent.Height - SidebarScroll.Viewport.Height);
        var step = inView < 28 ? -10 : inView > SidebarScroll.Bounds.Height - 28 ? 10 : 0;
        if (step != 0) SidebarScroll.Offset = new Vector(0, Math.Clamp(SidebarScroll.Offset.Y + step, 0, max));
    }

    private void OnSidebarReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_dragBtn is null) return;
        if (_dragging)
        {
            e.Handled = true; // soltar depois de arrastar não abre o port
            e.Pointer.Capture(null); // o botão perde o "apertado"
        }
        EndSidebarDrag(save: _dragging);
    }

    private void EndSidebarDrag(bool save)
    {
        if (_dragBtn is null) return;
        _dragBtn.Opacity = 1;
        _dragBtn.ZIndex = 0;
        _dragBtn = null;
        _dragPort = null;
        var was = _dragging;
        _dragging = false;
        if (!save || !was) return;
        // a ordem de todos os de INSTALADOS (os escondidos pelo filtro também), como estão na lista agora
        _settings.SidebarOrder = DraggablePorts().Select(x => x.Port).ToList();
        _settings.Save();
        if (LibraryShown) BuildLibrary();
    }

    /// <summary>Prévia: arrasta o primeiro port de INSTALADOS para o fim (como se a pessoa tivesse arrastado).</summary>
    internal void DemoSidebarDrag()
    {
        var ports = DraggablePorts().Select(x => x.Port).ToList();
        if (ports.Count < 2) return;
        _settings.SidebarOrder = [.. ports.Skip(1), ports[0]];
        SortSidebarPorts();
    }
}
