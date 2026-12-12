namespace LauncherDoRafa;

/// <summary>
/// DLSS MAIS NOVO no JOGAR (DlssUpdate.cs): com a opção ligada numa placa NVIDIA RTX, baixa uma vez o DLSS mais novo
/// da NVIDIA e troca o do port escolhido; com ela desligada, põe o original do port de volta. Nunca impede o jogo de
/// abrir: deu errado, segue com o DLSS do port.
/// </summary>
public partial class MainWindow
{
    /// <summary>Esta partida está com o nosso DLSS (vai para o painel como LDR_DLSS).</summary>
    private bool _dlssNovoActive;

    /// <summary>
    /// Onde o port escolhido guarda o DLSS: a pasta dele no jogo e, para os que baixam o DLSS/Streamline numa pasta de
    /// dados, essa pasta. Só pastas do próprio port: nunca a pasta do jogo inteira.
    /// </summary>
    private List<string?> DlssNovoFolders()
    {
        var port = PortKey;
        var list = new List<string?> { PortProgramDir(port) };
        try
        {
            switch (port)
            {
                case "nvidia": list.Add(VictorySettings.Home); break; // o Victory NVIDIA fica solto na pasta do jogo: só a pasta de dados dele
                case "sixmoon": list.Add(Sixmoon.Home); break;
                case Donnie.Key: list.Add(Donnie.Home); break;
                case Darner.Key: list.Add(Darner.StreamlineDir); break;
                case Leila.Key: list.Add(Leila.StreamlineDir); break;
                case SandBar.Key: list.Add(SandBar.StreamlineDir); break;
                case MiniVi.Key: list.Add(MiniVi.StreamlineDir); break;
                case Turing.Key: list.Add(Turing.StreamlineDir); break;
                case Whiplash.NvidiaKey: list.Add(Whiplash.StreamlineDir); list.Add(WhiplashV2.StreamlineDir); break;
            }
        }
        catch { /* uma pasta que não deu para saber: fica com as outras */ }
        return list;
    }

    private async Task ApplyDlssNovoAsync()
    {
        _dlssNovoActive = false;
        try
        {
            if (!_settings.DlssNovoOn)
            {
                if (!_settings.DlssNovoTouched) return;
                var folders = DlssNovoFolders();
                var back = await Task.Run(() => DlssUpdate.Restore(folders));
                if (back.Restored > 0) SetBusy(T("Abrindo o jogo... (o DLSS do port voltou, como era antes)"), true);
                return;
            }
            if (FrameGenCard.RtxSeries(GpuInfo.Current) < 20) return; // DLSS só nas RTX
            if (!DlssUpdate.Downloaded())
            {
                SetBusy(T("Baixando o DLSS mais novo da NVIDIA (só desta vez)..."), indeterminate: false);
                var progress = Throttle(new Progress<(long done, long total)>(p =>
                {
                    if (p.total <= 0) return;
                    Progress.IsIndeterminate = false;
                    Progress.Value = 100.0 * p.done / p.total;
                    StatusText.Text = F("Baixando o DLSS mais novo da NVIDIA  ·  {0} de {1} MB", Mb(p.done), Mb(p.total));
                }));
                await DlssUpdate.DownloadAsync(progress, _cts.Token);
                SetBusy(T("Abrindo o jogo..."), true);
            }
            var where = DlssNovoFolders(); // aqui, na linha da tela; a busca e a cópia vão para fora dela
            var r = await Task.Run(() => DlssUpdate.Apply(where));
            if (r.Swapped > 0)
            {
                if (!_settings.DlssNovoTouched) { _settings.DlssNovoTouched = true; _settings.Save(); }
                SetBusy(F("Abrindo o jogo... (DLSS {0} da NVIDIA no lugar do que veio com o port)", DlssUpdate.Version), true);
            }
            _dlssNovoActive = r.Active;
        }
        catch { /* sem internet, arquivo em uso, download cancelado...: o jogo abre com o DLSS do port */ }
    }
}
