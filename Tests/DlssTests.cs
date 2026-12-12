using LauncherDoRafa;

/// <summary>DLSS MAIS NOVO: troca só os mais velhos, guarda o original, devolve, e refaz depois de o port se atualizar.</summary>
static class DlssTests
{
    /// <summary>Um "dll" de mentira só com o VS_FIXEDFILEINFO (a assinatura 0xFEEF04BD e a FileVersion).</summary>
    static byte[] FakeDll(int a, int b, int c, int d, string tag, int pad = 0)
    {
        var bytes = new List<byte>();
        bytes.AddRange(new byte[pad]);
        // os 4 bytes da assinatura soltos no código, sem a estrutura: não contam (no nvngx_dlss.dll de verdade é assim)
        bytes.AddRange(BitConverter.GetBytes(0xFEEF04BDu));
        bytes.AddRange(BitConverter.GetBytes(0x12345678u));
        bytes.AddRange(System.Text.Encoding.ASCII.GetBytes("MZ" + tag));
        bytes.AddRange(BitConverter.GetBytes(0xFEEF04BDu));
        bytes.AddRange(BitConverter.GetBytes(0x00010000u));
        bytes.AddRange(BitConverter.GetBytes((uint)(a << 16 | b)));
        bytes.AddRange(BitConverter.GetBytes((uint)(c << 16 | d)));
        bytes.AddRange(new byte[32]);
        return bytes.ToArray();
    }

    /// <summary>LDR_DLSS_NET=1: baixa de verdade da NVIDIA (66 MB) e confere. Fora disso, não usa a internet.</summary>
    public static async Task RunNetAsync(string root, Action<bool, string> check)
    {
        if (Environment.GetEnvironmentVariable("LDR_DLSS_NET") != "1") return;
        var dir = Path.Combine(root, "net");
        await DlssUpdate.DownloadAsync(null, CancellationToken.None, dir);
        check(DlssUpdate.Downloaded(dir) && File.Exists(Path.Combine(dir, "LICENSE.txt")), "dlss: real download from NVIDIA, hashes checked");
    }

    public static void Run(string root, Action<bool, string> check)
    {
        var cache = Path.Combine(root, "cache");
        Directory.CreateDirectory(cache);
        File.WriteAllBytes(Path.Combine(cache, "nvngx_dlss.dll"), FakeDll(310, 9, 16, 0, "ours"));
        File.WriteAllBytes(Path.Combine(cache, "nvngx_dlssg.dll"), FakeDll(310, 9, 16, 0, "oursg"));
        // a assinatura cortada entre dois pedaços de 1 MB também é achada
        var far = Path.Combine(root, "far.dll");
        File.WriteAllBytes(far, FakeDll(1, 2, 3, 4, "far", pad: (1 << 20) - 9));
        check(DlssUpdate.FileVersion(far) == new Version(1, 2, 3, 4), "dlss: version found across a chunk boundary");
        check(DlssUpdate.FileVersion(Path.Combine(cache, "nvngx_dlss.dll")) == new Version(310, 9, 16, 0), "dlss: reads FileVersion");

        var port = Path.Combine(root, "port");
        var bin = Path.Combine(port, "bin", "dlss");
        var sl = Path.Combine(root, "home", "nvidia-sdk", "Streamline", "bin", "x64");
        Directory.CreateDirectory(bin); Directory.CreateDirectory(sl);
        var oldSr = Path.Combine(bin, "nvngx_dlss.dll");
        var newerFg = Path.Combine(bin, "nvngx_dlssg.dll");
        var slSr = Path.Combine(sl, "nvngx_dlss.dll");
        File.WriteAllBytes(oldSr, FakeDll(310, 2, 1, 0, "old"));
        File.WriteAllBytes(newerFg, FakeDll(311, 0, 0, 0, "newer")); // o port já traz um mais novo: fica o dele
        File.WriteAllBytes(slSr, FakeDll(3, 7, 20, 0, "ancient"));
        var folders = new[] { port, Path.Combine(root, "home"), null, Path.Combine(root, "missing") };

        var r = DlssUpdate.Apply(folders, cache);
        check(r.Swapped == 2 && r.Newer == 1 && r.Errors.Count == 0 && r.Active, "dlss: swaps the two older files, keeps the newer one");
        check(DlssUpdate.FileVersion(oldSr) == new Version(310, 9, 16, 0) && DlssUpdate.FileVersion(slSr) == new Version(310, 9, 16, 0), "dlss: ours in place");
        check(DlssUpdate.FileVersion(oldSr + DlssUpdate.BackupSuffix) == new Version(310, 2, 1, 0), "dlss: the port's file is kept");
        check(DlssUpdate.FileVersion(newerFg) == new Version(311, 0, 0, 0) && !File.Exists(newerFg + DlssUpdate.BackupSuffix), "dlss: newer file untouched");

        var again = DlssUpdate.Apply(folders, cache);
        check(again.Swapped == 0 && again.AlreadyNew == 2 && again.Active, "dlss: second launch changes nothing");
        check(DlssUpdate.FileVersion(oldSr + DlssUpdate.BackupSuffix) == new Version(310, 2, 1, 0), "dlss: second launch keeps the original backup");

        // o port se atualizou e trouxe o dele de novo (outro, mais velho que o nosso): vira o original e a troca é refeita
        File.WriteAllBytes(oldSr, FakeDll(310, 5, 0, 0, "update"));
        var afterUpdate = DlssUpdate.Apply(folders, cache);
        check(afterUpdate.Swapped == 1 && DlssUpdate.FileVersion(oldSr + DlssUpdate.BackupSuffix) == new Version(310, 5, 0, 0), "dlss: port update becomes the new original");

        var back = DlssUpdate.Restore(folders, cache);
        check(back.Restored == 2 && back.Errors.Count == 0, "dlss: restore puts both originals back");
        check(DlssUpdate.FileVersion(oldSr) == new Version(310, 5, 0, 0) && DlssUpdate.FileVersion(slSr) == new Version(3, 7, 20, 0), "dlss: originals restored");
        check(!File.Exists(oldSr + DlssUpdate.BackupSuffix) && !File.Exists(slSr + DlssUpdate.BackupSuffix), "dlss: no backups left");

        // guardado velho: o port trocou o arquivo depois da nossa troca; o restore não passa por cima do dele
        DlssUpdate.Apply(folders, cache);
        File.WriteAllBytes(slSr, FakeDll(312, 0, 0, 0, "portnew"));
        var stale = DlssUpdate.Restore(folders, cache);
        check(DlssUpdate.FileVersion(slSr) == new Version(312, 0, 0, 0) && !File.Exists(slSr + DlssUpdate.BackupSuffix), "dlss: stale backup dropped, port file kept");

        // um arquivo sem versão (estranho): não mexe
        var odd = Path.Combine(port, "odd");
        Directory.CreateDirectory(odd);
        File.WriteAllText(Path.Combine(odd, "nvngx_dlss.dll"), "not a dll");
        DlssUpdate.Apply([odd], cache);
        check(File.ReadAllText(Path.Combine(odd, "nvngx_dlss.dll")) == "not a dll", "dlss: unknown file left alone");
        // com os arquivos da NVIDIA baixados (LDR_DLSS_REAL=pasta): a versão e o SHA-256 de verdade
        if (Environment.GetEnvironmentVariable("LDR_DLSS_REAL") is { Length: > 0 } real)
            foreach (var f in DlssUpdate.Files)
            {
                var path = Path.Combine(real, f.Name);
                check(DlssUpdate.FileVersion(path) == new Version(DlssUpdate.Version + ".0"), $"dlss: real {f.Name} is {DlssUpdate.Version}");
                check(DlssUpdate.Sha256Of(path) == f.Sha256 && new FileInfo(path).Length == f.Size, $"dlss: real {f.Name} hash");
            }
        check(DlssUpdate.Files.Sum(f => f.Size) == DlssUpdate.TotalSize && DlssUpdate.Version == "310.9.16", "dlss: pinned files");
    }
}
