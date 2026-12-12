using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace LauncherDoRafa;

/// <summary>O disco de uma pasta: a raiz (D:\), o tipo (fixo, rede, removível), o formato (NTFS) e o espaço livre.</summary>
public sealed record DiskFacts(string Root, DriveType Type, string Format, long Free);

/// <summary>
/// O que só o Windows faz (a junção) e o que pode falhar com arquivo em uso (copiar, renomear a pasta), atrás de uma
/// interface: os testes trocam por um falso (um link simbólico no Linux, falhas de propósito).
/// </summary>
public interface ICacheDisk
{
    /// <summary>null = o disco não responde.</summary>
    DiskFacts? Disk(string path);
    /// <summary>Para onde a junção aponta; null = pasta normal ou que não existe.</summary>
    string? LinkTarget(string dir);
    /// <summary>Cria a junção <paramref name="link"/> (que não pode existir) apontando para <paramref name="target"/>.</summary>
    void Link(string link, string target);
    /// <summary>Tira só a junção (nunca o que está do outro lado).</summary>
    void Unlink(string link);
    void CopyFile(string from, string to);
    void MoveDir(string from, string to);
}

/// <summary>Uma pasta de cache do Windows ou do driver e para onde ela vai no outro disco.</summary>
/// <param name="LinkedTo">Já é uma junção: para onde aponta.</param>
public sealed record CacheSpot(string Source, string Target, bool Exists, string? LinkedTo);

/// <summary>Como foi: as pastas que mudaram, as que ficaram porque algum arquivo estava em uso e as que deram outro erro.</summary>
public sealed class CacheMoveResult
{
    public List<string> Done { get; } = [];
    public List<string> InUse { get; } = [];
    public List<(string Dir, string Error)> Failed { get; } = [];
    /// <summary>Cópias antigas que não deu para apagar no fim (já estão no outro lugar: só ocupam espaço).</summary>
    public List<string> Leftovers { get; } = [];
}

/// <summary>
/// MOVER PARA OUTRO DISCO, para os caches de shaders do Windows e do driver (SystemCaches): o pessoal com o C: pequeno
/// (Discord, 12/12/2026: os shaders do Sherex enchendo o C:). A pasta do port já dá para mudar (PASTAS → MUDAR); estas
/// ficam no AppData e o driver só grava ali. Então cada pasta vai para o disco escolhido (D:\…\D3DSCache,
/// D:\…\AMD\DxcCache) e no lugar dela fica uma junção do NTFS, que o driver segue sem perceber. VOLTAR desfaz.
/// Regra de ouro: nada é apagado antes de estar copiado e conferido; se algo der errado no meio, volta como estava.
/// </summary>
public static class SystemCacheMove
{
    /// <summary>Folga de espaço além do tamanho a mover.</summary>
    public const long Margin = 256L << 20;
    /// <summary>A pasta que o launcher cria quando escolhem a raiz de um disco (para não espalhar pastas em D:\).</summary>
    public const string RootFolder = "Cache de shaders";
    private const string MovingSuffix = ".ldr-movendo", BackSuffix = ".ldr-voltando";

    private static string Norm(string p) => Path.GetFullPath(p).TrimEnd('\\', '/');

    private static bool Inside(string path, string dir)
    {
        var p = Norm(path) + Path.DirectorySeparatorChar;
        var d = Norm(dir) + Path.DirectorySeparatorChar;
        return p.StartsWith(d, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A pasta que vai receber os caches: a escolhida, ou uma "Cache de shaders" dentro dela se for a raiz do disco.</summary>
    public static string TargetFor(string chosen)
    {
        var full = Path.GetFullPath(chosen);
        var root = Path.GetPathRoot(full);
        return root is { Length: > 0 } && Norm(full).Equals(Norm(root), StringComparison.OrdinalIgnoreCase)
            ? Path.Combine(root, RootFolder) : Norm(full);
    }

    /// <summary>Onde uma pasta de cache fica no destino: a mesma estrutura de AppData\Local (as do LocalLow numa pasta LocalLow).</summary>
    public static string? TargetOf(string source, string destRoot, string local, string? localLow)
    {
        if (Inside(source, local) && !Norm(source).Equals(Norm(local), StringComparison.OrdinalIgnoreCase))
            return Path.Combine(destRoot, Path.GetRelativePath(Norm(local), Norm(source)));
        if (localLow is { Length: > 0 } && Inside(source, localLow) && !Norm(source).Equals(Norm(localLow), StringComparison.OrdinalIgnoreCase))
            return Path.Combine(destRoot, "LocalLow", Path.GetRelativePath(Norm(localLow), Norm(source)));
        return null;
    }

    /// <summary>A pasta escolhida, a partir de uma junção e de para onde ela aponta (o contrário do TargetOf).</summary>
    public static string? RootOf(string source, string target, string local, string? localLow)
    {
        var rel = localLow is { Length: > 0 } && Inside(source, localLow) ? Path.Combine("LocalLow", Path.GetRelativePath(Norm(localLow), Norm(source)))
                : Inside(source, local) ? Path.GetRelativePath(Norm(local), Norm(source)) : null;
        var t = Norm(target);
        if (rel is null || !t.EndsWith(Path.DirectorySeparatorChar + rel, StringComparison.OrdinalIgnoreCase)) return null;
        return t[..^(rel.Length + 1)];
    }

    /// <summary>
    /// As pastas que entram: as que existem, as que já são junção e as que ainda não existem mas cuja pasta de cima existe
    /// (a do fabricante: AMD, NVIDIA, Intel; a do D3DSCache é o próprio Local). Assim a NVIDIA não ganha pastas num PC AMD,
    /// mas um cache que o driver ainda vai criar já nasce no outro disco.
    /// </summary>
    public static List<CacheSpot> Plan(string local, string? localLow, string destRoot, ICacheDisk disk)
    {
        var list = new List<CacheSpot>();
        foreach (var src in SystemCaches.Candidates(local, localLow))
        {
            if (TargetOf(src, destRoot, local, localLow) is not { } target) continue;
            var linked = disk.LinkTarget(src);
            var exists = linked is null && Directory.Exists(src);
            if (linked is null && !exists && Path.GetDirectoryName(src) is { } parent && !Directory.Exists(parent)) continue;
            list.Add(new(src, target, exists, linked));
        }
        return list;
    }

    /// <summary>As pastas que hoje são junção, com para onde apontam.</summary>
    public static List<(string Source, string Target)> Linked(string local, string? localLow, ICacheDisk disk) =>
        SystemCaches.Candidates(local, localLow).Select(s => (s, disk.LinkTarget(s))).Where(x => x.Item2 is not null)
            .Select(x => (x.s, x.Item2!)).ToList();

    /// <summary>Tamanho dos arquivos de uma pasta (0 se não existe).</summary>
    public static long SizeOf(string dir)
    {
        try
        {
            return Directory.Exists(dir) ? new DirectoryInfo(dir).EnumerateFiles("*", Files).Sum(f => f.Length) : 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return 0; }
    }

    /// <summary>Todos os arquivos, inclusive os ocultos e de sistema; sem entrar em junções (como o Windows também não entra).</summary>
    private static readonly EnumerationOptions Files = new() { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = 0 };
    /// <summary>O mesmo para copiar e conferir, mas uma pasta sem acesso é erro (pular seria perder o que tem nela).</summary>
    private static readonly EnumerationOptions Strict = new() { RecurseSubdirectories = true, IgnoreInaccessible = false, AttributesToSkip = 0 };

    /// <summary>
    /// Por que não dá para usar essa pasta como destino; null = pode. Recusa: o mesmo disco das pastas de cache, dentro do
    /// AppData, disco de rede, removível ou de CD, formato que não é NTFS (a junção só aponta para NTFS local) e sem espaço.
    /// </summary>
    public static string? WhyNot(string destRoot, string local, string? localLow, long size, ICacheDisk disk)
    {
        if (string.IsNullOrWhiteSpace(destRoot) || !Path.IsPathFullyQualified(destRoot)) return Tr.T("Escolha uma pasta de um disco do PC.");
        if (destRoot.StartsWith(@"\\", StringComparison.Ordinal)) return Tr.T("Essa pasta é da rede. Escolha uma pasta de um disco deste PC.");
        var appData = Path.GetDirectoryName(Norm(local)) ?? local;
        if (Inside(destRoot, appData) || Inside(destRoot, local) || localLow is { Length: > 0 } && Inside(destRoot, localLow))
            return Tr.T("Essa pasta fica dentro do AppData. Escolha uma pasta em outro disco, como D:\\.");
        if (disk.Disk(destRoot) is not { } to) return Tr.T("Esse disco não respondeu. Confira se ele está conectado e tente de novo.");
        if (disk.Disk(local) is { } from && from.Root.Equals(to.Root, StringComparison.OrdinalIgnoreCase))
            return Tr.F("Essa pasta fica no mesmo disco ({0}). Escolha uma pasta em outro disco, como D:\\.", from.Root.TrimEnd('\\', '/'));
        if (to.Type == DriveType.Network) return Tr.T("Essa pasta é da rede. Escolha uma pasta de um disco deste PC.");
        if (to.Type is DriveType.Removable or DriveType.CDRom)
            return Tr.T("Esse disco é removível (pen drive, cartão ou disco externo). Escolha um disco que fica sempre no PC.");
        if (to.Type is not DriveType.Fixed) return Tr.T("Esse disco não serve. Escolha um disco que fica sempre no PC.");
        if (!to.Format.Equals("NTFS", StringComparison.OrdinalIgnoreCase))
            return Tr.F("Esse disco está formatado em {0}. Para isso, o disco precisa ser NTFS.", to.Format is { Length: > 0 } f ? f : "?");
        if (to.Free < size + Margin)
            return Tr.F("Não cabe: precisa de {0} GB livres nesse disco.", ((size + Margin) / 1073741824.0).ToString("0.0", Tr.Culture));
        return null;
    }

    /// <summary>Para o VOLTAR: cabe tudo de volta no disco do Windows?</summary>
    public static string? WhyNotBack(string local, long size, ICacheDisk disk) =>
        disk.Disk(local) is { } c && c.Free < size + Margin
            ? Tr.F("Não cabe de volta: precisa de {0} GB livres no {1}.", ((size + Margin) / 1073741824.0).ToString("0.0", Tr.Culture), c.Root.TrimEnd('\\', '/'))
            : null;

    /// <summary>Leva cada pasta para o destino e deixa a junção no lugar. Uma pasta com arquivo em uso fica inteira onde estava.</summary>
    public static CacheMoveResult MoveOut(IReadOnlyList<CacheSpot> spots, ICacheDisk disk, IProgress<(long Done, long Total)>? progress = null, CancellationToken ct = default)
    {
        var result = new CacheMoveResult();
        var total = spots.Where(s => s.LinkedTo is null).Sum(s => SizeOf(s.Source));
        long done = 0;
        foreach (var spot in spots)
        {
            ct.ThrowIfCancellationRequested();
            if (spot.LinkedTo is not null || disk.LinkTarget(spot.Source) is not null) continue; // já está no outro disco
            try
            {
                if (MoveOne(spot.Source, spot.Target, disk, result, b => progress?.Report((done += b, total)), ct)) result.Done.Add(spot.Source);
                else result.InUse.Add(spot.Source);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e) { result.Failed.Add((spot.Source, e.Message)); }
        }
        return result;
    }

    /// <summary>VOLTAR: tira a junção e traz os arquivos de volta para o lugar de sempre; apaga a cópia do outro disco por último.</summary>
    /// <param name="destRoot">A pasta escolhida (as pastas vazias até ela saem junto; ela nunca).</param>
    public static CacheMoveResult MoveBack(IEnumerable<string> sources, ICacheDisk disk, string? destRoot, IProgress<(long Done, long Total)>? progress = null, CancellationToken ct = default)
    {
        var result = new CacheMoveResult();
        var linked = sources.Select(s => (Source: s, Target: disk.LinkTarget(s))).Where(x => x.Target is not null).ToList();
        var total = linked.Sum(x => SizeOf(x.Target!));
        long done = 0;
        foreach (var (src, target) in linked)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (BackOne(src, target!, disk, destRoot, result, b => progress?.Report((done += b, total)), ct)) result.Done.Add(src);
                else result.InUse.Add(src);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e) { result.Failed.Add((src, e.Message)); }
        }
        return result;
    }

    private static bool InUseError(Exception e) => e is IOException or UnauthorizedAccessException;

    /// <summary>Um nome livre ao lado da pasta (D3DSCache.ldr-movendo, .ldr-movendo2...).</summary>
    private static string Free(string path, string suffix)
    {
        var p = path + suffix;
        for (var i = 2; Directory.Exists(p) || File.Exists(p); i++) p = path + suffix + i;
        return p;
    }

    /// <summary>Copia o que falta (ou mudou) de <paramref name="from"/> para <paramref name="to"/>; guarda os arquivos e pastas que criou.</summary>
    private static void CopyTree(string from, string to, ICacheDisk disk, List<string> created, Action<long> copied, bool onlyChanged, CancellationToken ct)
    {
        if (!Directory.Exists(to)) { Directory.CreateDirectory(to); created.Add(to); }
        foreach (var dir in Directory.EnumerateDirectories(from, "*", Strict))
        {
            var d = Path.Combine(to, Path.GetRelativePath(from, dir));
            if (!Directory.Exists(d)) { Directory.CreateDirectory(d); created.Add(d); }
        }
        foreach (var f in new DirectoryInfo(from).EnumerateFiles("*", Strict))
        {
            ct.ThrowIfCancellationRequested();
            var dest = Path.Combine(to, Path.GetRelativePath(from, f.FullName));
            var there = new FileInfo(dest);
            if (onlyChanged && there.Exists && there.Length == f.Length && there.LastWriteTimeUtc >= f.LastWriteTimeUtc) continue;
            if (!there.Exists) created.Add(dest);
            disk.CopyFile(f.FullName, dest);
            copied(f.Length);
        }
    }

    /// <summary>Cada arquivo de <paramref name="from"/> tem o mesmo tamanho em <paramref name="to"/>?</summary>
    private static bool Same(string from, string to) =>
        new DirectoryInfo(from).EnumerateFiles("*", Strict).All(f => new FileInfo(Path.Combine(to, Path.GetRelativePath(from, f.FullName))) is { Exists: true } t && t.Length == f.Length);

    /// <summary>Apaga só o que esta cópia criou (arquivos, depois as pastas que ficarem vazias).</summary>
    private static void Undo(List<string> created)
    {
        foreach (var f in created.Where(File.Exists)) try { File.Delete(f); } catch (Exception e) when (InUseError(e)) { }
        foreach (var d in created.Where(Directory.Exists).OrderByDescending(d => d.Length))
            try { if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch (Exception e) when (InUseError(e)) { }
    }

    /// <summary>Põe a pasta renomeada de volta no nome original (o que o driver tiver criado nesse meio tempo entra junto).</summary>
    private static void Restore(string renamed, string original, ICacheDisk disk)
    {
        if (Directory.Exists(original))
        {
            foreach (var f in new DirectoryInfo(original).EnumerateFiles("*", Strict))
            {
                var to = Path.Combine(renamed, Path.GetRelativePath(original, f.FullName));
                if (File.Exists(to)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Move(f.FullName, to);
            }
            Directory.Delete(original, recursive: true);
        }
        disk.MoveDir(renamed, original);
    }

    /// <summary>
    /// Uma pasta: (1) copia tudo para o destino com ela no lugar; (2) renomeia a original (falha se algo está em uso: aí
    /// apaga a cópia e pronto); (3) cria a junção no nome original; (4) copia o que mudou entre (1) e (2) e confere;
    /// (5) só então apaga a original renomeada. false = em uso (ficou como estava).
    /// </summary>
    private static bool MoveOne(string src, string target, ICacheDisk disk, CacheMoveResult result, Action<long> copied, CancellationToken ct)
    {
        if (!Directory.Exists(src))
        {
            var made = !Directory.Exists(target);
            Directory.CreateDirectory(target);
            try { disk.Link(src, target); }
            catch { if (made) try { Directory.Delete(target); } catch (Exception e) when (InUseError(e)) { } throw; }
            return true;
        }
        var created = new List<string>();
        try { CopyTree(src, target, disk, created, copied, onlyChanged: false, ct); }
        catch (Exception e) when (InUseError(e)) { Undo(created); return false; }
        catch { Undo(created); throw; }

        var old = Free(src, MovingSuffix);
        try { disk.MoveDir(src, old); }
        catch (Exception e) when (InUseError(e)) { Undo(created); return false; }
        catch { Undo(created); throw; }

        try
        {
            if (Directory.Exists(src) && !Directory.EnumerateFileSystemEntries(src).Any()) Directory.Delete(src); // o driver recriou vazia
            disk.Link(src, target);
        }
        catch (Exception e)
        {
            Restore(old, src, disk);
            Undo(created);
            if (InUseError(e)) return false;
            throw;
        }

        try
        {
            CopyTree(old, target, disk, created, copied, onlyChanged: true, ct);
            if (!Same(old, target)) throw new IOException(Tr.T("A cópia não conferiu."));
        }
        catch (Exception e)
        {
            disk.Unlink(src);
            Restore(old, src, disk);
            Undo(created);
            if (InUseError(e)) return false;
            throw;
        }

        try { Directory.Delete(old, recursive: true); }
        catch (Exception e) when (InUseError(e)) { result.Leftovers.Add(old); } // já está copiada: só ocupa espaço
        return true;
    }

    /// <summary>
    /// VOLTAR de uma pasta: (1) copia do outro disco para uma pasta nova ao lado da junção; (2) tira a junção; (3) copia o
    /// que mudou e confere; (4) põe a pasta nova no nome original; (5) só então apaga a do outro disco. Se der errado no
    /// meio, a junção volta e a cópia nova sai. Outro disco desconectado: só tira a junção (os arquivos ficam lá).
    /// </summary>
    private static bool BackOne(string src, string target, ICacheDisk disk, string? destRoot, CacheMoveResult result, Action<long> copied, CancellationToken ct)
    {
        if (!Directory.Exists(target))
        {
            disk.Unlink(src);
            Directory.CreateDirectory(src);
            return true;
        }
        var back = Free(src, BackSuffix);
        var created = new List<string>();
        void Drop() { try { if (Directory.Exists(back)) Directory.Delete(back, recursive: true); } catch (Exception e) when (InUseError(e)) { } }
        try { CopyTree(target, back, disk, created, copied, onlyChanged: false, ct); }
        catch (Exception e) when (InUseError(e)) { Drop(); return false; }
        catch { Drop(); throw; }

        try { disk.Unlink(src); }
        catch (Exception e) { Drop(); if (InUseError(e)) return false; throw; }

        try
        {
            CopyTree(target, back, disk, created, copied, onlyChanged: true, ct);
            if (!Same(target, back)) throw new IOException(Tr.T("A cópia não conferiu."));
            if (Directory.Exists(src) && !Directory.EnumerateFileSystemEntries(src).Any()) Directory.Delete(src); // o driver recriou vazia
            disk.MoveDir(back, src);
        }
        catch (Exception e)
        {
            if (!Directory.Exists(src)) { disk.Link(src, target); Drop(); }
            else result.Leftovers.Add(back); // o driver criou a pasta com arquivos nesse meio tempo: a cópia fica, nada se perde
            if (InUseError(e)) return false;
            throw;
        }

        try
        {
            Directory.Delete(target, recursive: true);
            // as pastas que ficaram vazias até a escolhida (AMD, LocalLow\NVIDIA...); a escolhida e a raiz do disco, nunca
            for (var up = Path.GetDirectoryName(target); destRoot is { Length: > 0 } && up is not null && Inside(up, destRoot)
                 && !Norm(up).Equals(Norm(destRoot), StringComparison.OrdinalIgnoreCase) && !Directory.EnumerateFileSystemEntries(up).Any(); up = Path.GetDirectoryName(up))
                Directory.Delete(up);
        }
        catch (Exception e) when (InUseError(e)) { result.Leftovers.Add(target); }
        return true;
    }
}

/// <summary>O de verdade, no Windows: a junção pelo FSCTL_SET_REPARSE_POINT (o mesmo que o mklink /J faz, sem precisar de admin).</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsCacheDisk : ICacheDisk
{
    public DiskFacts? Disk(string path)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(path));
            if (root is not { Length: > 0 }) return null;
            if (root.StartsWith(@"\\", StringComparison.Ordinal)) return new(root, DriveType.Network, "", 0);
            var d = new DriveInfo(root);
            if (!d.IsReady) return null;
            return new(d.Name, d.DriveType, d.DriveFormat, d.AvailableFreeSpace);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }

    public string? LinkTarget(string dir) => SystemCaches.LinkTarget(dir);

    public void Link(string link, string target)
    {
        if (Directory.Exists(link) || File.Exists(link)) throw new IOException(Tr.F("A pasta {0} já existe.", link));
        var full = Path.GetFullPath(target).TrimEnd('\\');
        var substitute = @"\??\" + full;
        var subBytes = System.Text.Encoding.Unicode.GetBytes(substitute);
        var printBytes = System.Text.Encoding.Unicode.GetBytes(full);
        // REPARSE_DATA_BUFFER (MountPointReparseBuffer): tag, tamanho, reservado, 4 deslocamentos, os dois nomes com \0
        var pathLen = subBytes.Length + 2 + printBytes.Length + 2;
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms))
        {
            w.Write(0xA0000003u); // IO_REPARSE_TAG_MOUNT_POINT
            w.Write((ushort)(8 + pathLen));
            w.Write((ushort)0);
            w.Write((ushort)0);
            w.Write((ushort)subBytes.Length);
            w.Write((ushort)(subBytes.Length + 2));
            w.Write((ushort)printBytes.Length);
            w.Write(subBytes); w.Write((ushort)0);
            w.Write(printBytes); w.Write((ushort)0);
        }
        var buffer = ms.ToArray();
        Directory.CreateDirectory(link);
        try
        {
            using var h = CreateFileW(link, 0x40000000 /* GENERIC_WRITE */, 0, IntPtr.Zero, 3 /* OPEN_EXISTING */,
                0x02000000 | 0x00200000 /* BACKUP_SEMANTICS | OPEN_REPARSE_POINT */, IntPtr.Zero);
            if (h.IsInvalid) throw new IOException(new Win32Exception(Marshal.GetLastWin32Error()).Message);
            if (!DeviceIoControl(h, 0x000900A4 /* FSCTL_SET_REPARSE_POINT */, buffer, buffer.Length, IntPtr.Zero, 0, out _, IntPtr.Zero))
                throw new IOException(new Win32Exception(Marshal.GetLastWin32Error()).Message);
        }
        catch
        {
            try { Directory.Delete(link); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            throw;
        }
    }

    public void Unlink(string link)
    {
        if (LinkTarget(link) is null) throw new IOException(Tr.F("{0} não é uma junção.", link));
        Directory.Delete(link); // sem recursive: sai só a junção
    }

    public void CopyFile(string from, string to) => File.Copy(from, to, overwrite: true);
    public void MoveDir(string from, string to) => Directory.Move(from, to);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(SafeFileHandle h, uint code, byte[] inBuf, int inSize, IntPtr outBuf, int outSize, out int returned, IntPtr overlapped);
}
