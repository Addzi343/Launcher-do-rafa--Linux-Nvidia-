using System.Security.Cryptography;

namespace LauncherDoRafa;

/// <summary>
/// DLSS MAIS NOVO (opcional, desligado por padrão): troca o nvngx_dlss.dll (DLSS) e o nvngx_dlssg.dll (geração de
/// quadros) que o port usa pela versão mais nova da NVIDIA, para todos os ports NVIDIA de uma vez.
///
/// De onde vem: o repositório oficial do DLSS SDK da NVIDIA (github.com/NVIDIA/DLSS, lib\Windows_x86_64\rel), preso
/// num commit e conferido pelo SHA-256, como o Streamline: a licença da NVIDIA não deixa o launcher distribuir, então
/// ele baixa da NVIDIA a pedido da pessoa (uma vez, ~66 MB) e guarda em %APPDATA%\LauncherDoRafa\dlss\&lt;versão&gt;.
///
/// Como troca: antes do JOGAR, procura os dois arquivos nas pastas do port escolhido; o que for mais velho que o nosso
/// vira "&lt;nome&gt;.ldr-original" (o do port, guardado) e o nosso entra no lugar. Nunca troca por um mais velho (um port
/// que já traz um mais novo fica com o dele). Desligou a opção: o JOGAR põe o original de volta. Um port que se
/// atualizou e trouxe o arquivo dele de novo: o novo vira o original guardado e a troca é refeita.
///
/// O DLSS 5 (neural rendering) não entra aqui: não é um arquivo que se troca, precisa ser integrado no motor de cada
/// port, e a NVIDIA ainda não publicou o SDK dele (12/12/2026).
/// </summary>
public static class DlssUpdate
{
    /// <summary>A versão que o launcher põe (a do commit abaixo). Vai junto da partida para o painel (LDR_DLSS).</summary>
    public const string Version = "310.9.16";
    private const string Commit = "9981c6350dc58c0ce21f024fd65e31e851c31689";
    public const string LicenseUrl = "https://github.com/NVIDIA/DLSS/blob/main/LICENSE.txt";
    public const string BackupSuffix = ".ldr-original";

    public sealed record Dll(string Name, string Sha256, long Size);

    public static readonly Dll[] Files =
    [
        new("nvngx_dlss.dll", "d00b5b0ab29c3ca101b70c3a5ecb3a01b7ef33766a3383a28a18623083e6123e", 58_956_912),
        new("nvngx_dlssg.dll", "8d59d49b36410dd6b62fef2503a5871d347415bd85d943fa0848563a95dd50c7", 7_506_544),
    ];

    public static long TotalSize => Files.Sum(f => f.Size);

    private static string Url(string file) => $"https://raw.githubusercontent.com/NVIDIA/DLSS/{Commit}/{(file == "LICENSE.txt" ? "" : "lib/Windows_x86_64/rel/")}{file}";

    /// <summary>Onde o launcher guarda a versão baixada (uma vez para todos os ports).</summary>
    public static string CacheDir => Path.Combine(Settings.Dir, "dlss", Version);

    public static bool Downloaded(string? cacheDir = null)
    {
        var dir = cacheDir ?? CacheDir;
        return Files.All(f => new FileInfo(Path.Combine(dir, f.Name)) is { Exists: true } fi && fi.Length == f.Size);
    }

    /// <summary>Baixa da NVIDIA os dois arquivos (e a licença) e confere o SHA-256 de cada um.</summary>
    public static async Task DownloadAsync(IProgress<(long done, long total)>? progress, CancellationToken ct, string? cacheDir = null)
    {
        var dir = cacheDir ?? CacheDir;
        Directory.CreateDirectory(dir);
        long before = 0;
        foreach (var f in Files)
        {
            var dest = Path.Combine(dir, f.Name);
            if (new FileInfo(dest) is { Exists: true } have && have.Length == f.Size) { before += f.Size; progress?.Report((before, TotalSize)); continue; }
            var tmp = dest + ".download";
            var start = before;
            try
            {
                using (var resp = await GitHub.Http.GetAsync(Url(f.Name), HttpCompletionOption.ResponseHeadersRead, ct))
                {
                    resp.EnsureSuccessStatusCode();
                    await using var src = await resp.Content.ReadAsStreamAsync(ct);
                    await using var dst = File.Create(tmp);
                    var buf = new byte[1 << 20];
                    long done = 0;
                    int n;
                    while ((n = await src.ReadAsync(buf, ct)) > 0)
                    {
                        await dst.WriteAsync(buf.AsMemory(0, n), ct);
                        done += n;
                        progress?.Report((start + Math.Min(done, f.Size), TotalSize));
                    }
                }
                if (!Sha256Of(tmp).Equals(f.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"O {f.Name} baixado não confere com o da NVIDIA (SHA-256).");
                File.Move(tmp, dest, overwrite: true);
            }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { /* fica para a próxima */ } }
            before += f.Size;
        }
        try
        {
            var lic = Path.Combine(dir, "LICENSE.txt");
            if (!File.Exists(lic)) await File.WriteAllTextAsync(lic, await GitHub.Http.GetStringAsync(Url("LICENSE.txt"), ct), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch { /* a licença é só para ler: sem ela, segue */ }
    }

    public static string Sha256Of(string path)
    {
        using var fs = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(fs)).ToLowerInvariant();
    }

    /// <summary>
    /// A versão do arquivo (a FileVersion do VS_FIXEDFILEINFO dentro do .dll), sem a API do Windows: assim funciona
    /// igual nos testes do Linux. null = não achou (arquivo estranho: não mexe).
    /// </summary>
    public static Version? FileVersion(string path)
    {
        try
        {
            // a assinatura 0xFEEF04BD (com a versão 1.0 da estrutura) fica nos recursos, perto do fim; lê aos pedaços, com sobra para não cortar no meio
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16);
            var buf = new byte[1 << 20];
            const int Keep = 20;
            var carry = 0;
            while (true)
            {
                var n = fs.Read(buf, carry, buf.Length - carry);
                if (n <= 0) return null;
                var len = carry + n;
                for (var i = 0; i + 16 <= len; i++)
                {
                    if (buf[i] != 0xBD || buf[i + 1] != 0x04 || buf[i + 2] != 0xEF || buf[i + 3] != 0xFE) continue;
                    // os mesmos 4 bytes aparecem soltos no código do DLSS: só vale com a versão da estrutura (1.0) logo depois
                    if (BitConverter.ToUInt32(buf, i + 4) != 0x00010000) continue;
                    var ms = BitConverter.ToUInt32(buf, i + 8);
                    var ls = BitConverter.ToUInt32(buf, i + 12);
                    return new Version((int)(ms >> 16), (int)(ms & 0xFFFF), (int)(ls >> 16), (int)(ls & 0xFFFF));
                }
                Array.Copy(buf, len - Keep, buf, 0, Keep);
                carry = Keep;
            }
        }
        catch { return null; }
    }

    /// <summary>Os nvngx_dlss*.dll dessas pastas (até 5 níveis abaixo), sem repetir.</summary>
    public static List<string> Find(IEnumerable<string?> folders)
    {
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var opts = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 5, IgnoreInaccessible = true, MatchCasing = MatchCasing.CaseInsensitive };
        foreach (var dir in folders.Where(d => !string.IsNullOrWhiteSpace(d)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Files)
                    foreach (var p in Directory.EnumerateFiles(dir!, f.Name, opts)) found.Add(Path.GetFullPath(p));
            }
            catch { /* pasta que sumiu no meio: segue com as outras */ }
        }
        return found.OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public sealed record Result(int Swapped, int Restored, int AlreadyNew, int Newer, List<string> Errors)
    {
        /// <summary>Ficou com o nosso em pelo menos um arquivo (para o painel: LDR_DLSS).</summary>
        public bool Active => Swapped + AlreadyNew > 0;
    }

    /// <summary>Põe o nosso no lugar dos mais velhos dessas pastas (guardando o original).</summary>
    public static Result Apply(IEnumerable<string?> folders, string? cacheDir = null)
    {
        var dir = cacheDir ?? CacheDir;
        int swapped = 0, already = 0, newer = 0;
        var errors = new List<string>();
        var ours = Files.ToDictionary(f => f.Name, f => (Path: Path.Combine(dir, f.Name), Ver: FileVersion(Path.Combine(dir, f.Name))), StringComparer.OrdinalIgnoreCase);
        var same = new SameAs();
        foreach (var target in Find(folders))
        {
            var (src, ourVer) = ours[Path.GetFileName(target)];
            if (ourVer is null || !File.Exists(src)) continue;
            try
            {
                if (same.Check(target, src)) { already++; continue; }
                var theirs = FileVersion(target);
                if (theirs is null) continue; // não deu para ler a versão: não mexe
                if (theirs >= ourVer) { newer++; continue; }
                // o do port (o de antes, ou um novo que veio numa atualização dele) vira o original guardado
                File.Copy(target, target + BackupSuffix, overwrite: true);
                var tmp = target + ".ldr-new";
                File.Copy(src, tmp, overwrite: true);
                File.Move(tmp, target, overwrite: true);
                swapped++;
            }
            catch (Exception ex) { errors.Add($"{target}: {ex.Message}"); }
        }
        return new Result(swapped, 0, already, newer, errors);
    }

    /// <summary>Põe de volta os originais guardados dessas pastas (opção desligada).</summary>
    public static Result Restore(IEnumerable<string?> folders, string? cacheDir = null)
    {
        var dir = cacheDir ?? CacheDir;
        int restored = 0;
        var errors = new List<string>();
        var same = new SameAs();
        foreach (var target in Find(folders))
        {
            var backup = target + BackupSuffix;
            if (!File.Exists(backup)) continue;
            try
            {
                // só volta se o que está lá é o nosso (ou se o nosso já nem está guardado: na dúvida, volta o do port);
                // se o port se atualizou e trouxe o dele, o guardado ficou velho
                var src = Path.Combine(dir, Path.GetFileName(target));
                if (!File.Exists(src) || same.Check(target, src)) { File.Move(backup, target, overwrite: true); restored++; }
                else File.Delete(backup);
            }
            catch (Exception ex) { errors.Add($"{target}: {ex.Message}"); }
        }
        return new Result(0, restored, 0, 0, errors);
    }

    /// <summary>É o arquivo que o launcher pôs (mesmo tamanho e mesmo SHA-256 do guardado)? O SHA do guardado é lido uma vez.</summary>
    private sealed class SameAs
    {
        private readonly Dictionary<string, string> _hash = new(StringComparer.OrdinalIgnoreCase);
        public bool Check(string path, string ours) =>
            new FileInfo(path).Length == new FileInfo(ours).Length
            && Sha256Of(path) == (_hash.TryGetValue(ours, out var h) ? h : _hash[ours] = Sha256Of(ours));
    }
}
