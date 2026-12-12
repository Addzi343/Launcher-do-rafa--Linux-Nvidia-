using LauncherDoRafa;

/// <summary>MOVER PARA OUTRO DISCO (os caches do Windows e do driver): para onde vai cada pasta, o que é recusado, mover, voltar e desfazer no meio.</summary>
static class CacheDiscoTests
{
    /// <summary>O disco de mentira: um link simbólico no lugar da junção, discos inventados e falhas de propósito.</summary>
    sealed class FakeDisk : ICacheDisk
    {
        public Dictionary<string, DiskFacts> Disks = new(StringComparer.Ordinal);
        public Func<string, bool> FailCopy = _ => false;
        public Func<string, bool> FailMove = _ => false;
        public Func<string, bool> FailLink = _ => false;
        public Action<string>? AfterRename;
        public DiskFacts? Disk(string path) =>
            Disks.Where(d => Path.GetFullPath(path).StartsWith(d.Key, StringComparison.Ordinal)).OrderByDescending(d => d.Key.Length).Select(d => d.Value).FirstOrDefault();
        public string? LinkTarget(string dir) => SystemCaches.LinkTarget(dir);
        public void Link(string link, string target)
        {
            if (FailLink(link)) throw new UnauthorizedAccessException("link recusado");
            if (Directory.Exists(link) || File.Exists(link)) throw new IOException("já existe");
            Directory.CreateSymbolicLink(link, target);
        }
        public void Unlink(string link)
        {
            // como o WindowsCacheDisk: no Windows, link de pasta sai com Directory.Delete (File.Delete falha); no Linux, com File.Delete
            if (OperatingSystem.IsWindows()) Directory.Delete(link); else File.Delete(link);
        }
        public void CopyFile(string from, string to)
        {
            if (FailCopy(from)) throw new IOException("em uso: " + from);
            File.Copy(from, to, overwrite: true);
        }
        public void MoveDir(string from, string to)
        {
            if (FailMove(from)) throw new IOException("em uso: " + from);
            Directory.Move(from, to);
            AfterRename?.Invoke(from);
        }
    }

    sealed class SyncProgress(Action<(long, long)> report) : IProgress<(long, long)> { public void Report((long, long) v) => report(v); }

    static void Put(string path, string text) { Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, text); }

    public static async Task Run(string root, Action<bool, string> check)
    {
        var local = Path.Combine(root, "c", "Users", "rafa", "AppData", "Local");
        var low = Path.Combine(root, "c", "Users", "rafa", "AppData", "LocalLow");
        var dest = Path.Combine(root, "d", "Caches");
        var disk = new FakeDisk();
        disk.Disks[Path.Combine(root, "c")] = new(@"C:\", DriveType.Fixed, "NTFS", 2L << 30);
        disk.Disks[Path.Combine(root, "d")] = new(@"D:\", DriveType.Fixed, "NTFS", 500L << 30);
        disk.Disks[Path.Combine(root, "e")] = new(@"E:\", DriveType.Fixed, "exFAT", 500L << 30);
        disk.Disks[Path.Combine(root, "f")] = new(@"F:\", DriveType.Removable, "NTFS", 500L << 30);
        disk.Disks[Path.Combine(root, "g")] = new(@"G:\", DriveType.Fixed, "NTFS", 100L << 20);
        disk.Disks[Path.Combine(root, "n")] = new(@"N:\", DriveType.Network, "NTFS", 500L << 30);

        // para onde vai cada pasta
        check(SystemCacheMove.TargetOf(Path.Combine(local, "D3DSCache"), dest, local, low) == Path.Combine(dest, "D3DSCache"), "cache disk: D3DSCache goes to <dest>\\D3DSCache");
        check(SystemCacheMove.TargetOf(Path.Combine(local, "AMD", "DxcCache"), dest, local, low) == Path.Combine(dest, "AMD", "DxcCache"), "cache disk: AMD\\DxcCache keeps its vendor folder");
        check(SystemCacheMove.TargetOf(Path.Combine(low, "Intel", "ShaderCache"), dest, local, low) == Path.Combine(dest, "LocalLow", "Intel", "ShaderCache")
              && SystemCacheMove.TargetOf(Path.Combine(local, "Intel", "ShaderCache"), dest, local, low) == Path.Combine(dest, "Intel", "ShaderCache"),
              "cache disk: LocalLow's Intel cache never mixes with Local's");
        check(SystemCacheMove.TargetOf(local, dest, local, low) is null && SystemCacheMove.TargetOf(Path.Combine(root, "x"), dest, local, low) is null, "cache disk: only folders under AppData are mapped");
        var drive = Path.GetPathRoot(root)!;
        check(SystemCacheMove.TargetFor(drive) == Path.Combine(drive, SystemCacheMove.RootFolder), "cache disk: a drive root gets its own subfolder");
        check(SystemCacheMove.TargetFor(dest + Path.DirectorySeparatorChar) == dest, "cache disk: a chosen folder is used as is");

        // o que é recusado
        check(SystemCacheMove.WhyNot(dest, local, low, 1L << 30, disk) is null, "cache disk: another NTFS fixed disk with space is fine");
        check(SystemCacheMove.WhyNot(Path.Combine(root, "c", "Jogos"), local, low, 0, disk)?.Contains("mesmo disco") == true, "cache disk: refuses the same volume");
        check(SystemCacheMove.WhyNot(Path.Combine(local, "x"), local, low, 0, disk)?.Contains("AppData") == true
              && SystemCacheMove.WhyNot(Path.Combine(low, "x"), local, low, 0, disk)?.Contains("AppData") == true
              && SystemCacheMove.WhyNot(Path.Combine(root, "c", "Users", "rafa", "AppData", "Roaming", "x"), local, low, 0, disk)?.Contains("AppData") == true,
              "cache disk: refuses anything inside AppData");
        check(SystemCacheMove.WhyNot(Path.Combine(root, "e", "x"), local, low, 0, disk)?.Contains("NTFS") == true, "cache disk: refuses exFAT/FAT32 (a junction needs local NTFS)");
        check(SystemCacheMove.WhyNot(Path.Combine(root, "f", "x"), local, low, 0, disk)?.Contains("removível") == true, "cache disk: refuses removable drives");
        check(SystemCacheMove.WhyNot(Path.Combine(root, "n", "x"), local, low, 0, disk)?.Contains("rede") == true
              && SystemCacheMove.WhyNot(@"\\servidor\pasta", local, low, 0, disk) is not null, "cache disk: refuses network drives and UNC paths");
        check(SystemCacheMove.WhyNot(Path.Combine(root, "g", "x"), local, low, 1L << 30, disk)?.Contains("Não cabe") == true, "cache disk: refuses when the size doesn't fit");
        check(SystemCacheMove.WhyNot(Path.Combine(root, "z", "x"), local, low, 0, disk)?.Contains("não respondeu") == true, "cache disk: refuses a drive that doesn't answer");
        check(SystemCacheMove.WhyNot("relativa", local, low, 0, disk) is not null, "cache disk: refuses a relative path");
        check(SystemCacheMove.WhyNotBack(local, 3L << 30, disk) is not null && SystemCacheMove.WhyNotBack(local, 1L << 20, disk) is null, "cache disk: going back checks C:'s free space");

        // o plano: as que existem, e as que ainda não existem só se a pasta do fabricante existe
        Put(Path.Combine(local, "D3DSCache", "abc", "shader.idx"), "dx-shaders");
        Put(Path.Combine(local, "D3DSCache", "top.bin"), "top");
        Put(Path.Combine(local, "AMD", "DxcCache", "p1.bin"), "amd1");
        Put(Path.Combine(local, "AMD", "DxcCache", "p2.bin"), "amd2");
        Directory.CreateDirectory(Path.Combine(local, "AMD", "VkCache")); // vazia
        var plan = SystemCacheMove.Plan(local, low, dest, disk);
        bool Has(string rel) => plan.Any(p => p.Source == Path.Combine(local, rel));
        check(Has("D3DSCache") && Has(Path.Combine("AMD", "DxcCache")) && Has(Path.Combine("AMD", "Dx9Cache")), "cache disk: plan has the existing ones and the AMD ones the driver may create");
        check(!Has(Path.Combine("NVIDIA", "DXCache")) && !plan.Any(p => p.Source.StartsWith(low)), "cache disk: no NVIDIA/Intel folders made up on an AMD PC");
        check(plan.First(p => p.Source.EndsWith("D3DSCache")).Exists && !plan.First(p => p.Source.EndsWith("Dx9Cache")).Exists, "cache disk: plan knows which exist");

        // em uso no meio da cópia: nada muda, a cópia pela metade sai
        var d3d = Path.Combine(local, "D3DSCache");
        disk.FailCopy = f => f.EndsWith("shader.idx");
        var r = SystemCacheMove.MoveOut(plan.Where(p => p.Source == d3d).ToList(), disk);
        check(r.InUse.SequenceEqual([d3d]) && r.Done.Count == 0, "cache disk: a file in use skips that folder");
        check(SystemCaches.LinkTarget(d3d) is null && File.ReadAllText(Path.Combine(d3d, "abc", "shader.idx")) == "dx-shaders" && File.Exists(Path.Combine(d3d, "top.bin")),
              "cache disk: in use = the original stays whole");
        check(!Directory.Exists(Path.Combine(dest, "D3DSCache")), "cache disk: the half copy is removed");
        // em uso na hora de renomear (o driver segura a pasta)
        disk.FailCopy = _ => false;
        disk.FailMove = f => f == d3d;
        r = SystemCacheMove.MoveOut(plan.Where(p => p.Source == d3d).ToList(), disk);
        check(r.InUse.Count == 1 && SystemCaches.LinkTarget(d3d) is null && File.Exists(Path.Combine(d3d, "top.bin")) && !Directory.Exists(Path.Combine(dest, "D3DSCache")),
              "cache disk: folder locked on rename = rolled back, nothing lost");
        // a junção recusada depois de renomear: volta o nome
        disk.FailMove = _ => false;
        disk.FailLink = l => l == d3d;
        r = SystemCacheMove.MoveOut(plan.Where(p => p.Source == d3d).ToList(), disk);
        check(r.InUse.Count == 1 && Directory.Exists(d3d) && SystemCaches.LinkTarget(d3d) is null && File.ReadAllText(Path.Combine(d3d, "abc", "shader.idx")) == "dx-shaders"
              && !Directory.EnumerateDirectories(Path.GetDirectoryName(d3d)!).Any(x => x.Contains(".ldr-")), "cache disk: link refused = original back under its name");
        disk.FailLink = _ => false;
        // o driver grava um arquivo novo enquanto copia: entra na conferência final
        disk.AfterRename = from => { if (from == d3d) Put(Path.Combine(from + ".ldr-movendo", "late.bin"), "late"); };

        // mover de verdade
        long lastDone = 0, lastTotal = 0;
        r = SystemCacheMove.MoveOut(plan, disk, new SyncProgress(p => (lastDone, lastTotal) = p));
        disk.AfterRename = null;
        check(r.Done.Count == plan.Count && r.InUse.Count == 0 && r.Failed.Count == 0, "cache disk: all planned folders moved");
        check(lastTotal > 0 && lastDone >= lastTotal, "cache disk: progress reaches the total");
        check(SystemCaches.LinkTarget(d3d) == Path.Combine(dest, "D3DSCache"), "cache disk: a link stays at the original path");
        check(File.ReadAllText(Path.Combine(dest, "D3DSCache", "abc", "shader.idx")) == "dx-shaders" && File.ReadAllText(Path.Combine(d3d, "abc", "shader.idx")) == "dx-shaders",
              "cache disk: files are on the other disk and reachable through the link");
        check(File.ReadAllText(Path.Combine(dest, "D3DSCache", "late.bin")) == "late", "cache disk: files written during the move are not lost");
        check(Directory.Exists(Path.Combine(dest, "AMD", "Dx9Cache")) && SystemCaches.LinkTarget(Path.Combine(local, "AMD", "Dx9Cache")) is not null,
              "cache disk: a cache that didn't exist yet is created on the other disk, with the link");
        check(SystemCaches.LinkTarget(Path.Combine(local, "AMD", "VkCache")) is not null, "cache disk: an empty folder becomes a link too");
        check(!Directory.EnumerateFileSystemEntries(Path.Combine(local, "AMD")).Any(x => x.Contains(".ldr-")), "cache disk: no leftover renamed folders");
        check(SystemCacheMove.Linked(local, low, disk).Count == plan.Count, "cache disk: state detects every link");
        check(SystemCacheMove.Linked(local, low, disk).All(l => SystemCacheMove.RootOf(l.Source, l.Target, local, low) == dest), "cache disk: the chosen folder is found back from any link");
        check(SystemCacheMove.Plan(local, low, dest, disk).All(p => p.LinkedTo is not null), "cache disk: plan sees them all as already moved");
        check(SystemCacheMove.MoveOut(SystemCacheMove.Plan(local, low, dest, disk), disk).Done.Count == 0, "cache disk: moving again does nothing");

        // Limpar o cache pela junção: apaga o conteúdo, a junção e a pasta escolhida ficam
        var freed = await PortData.ClearAsync(d3d);
        check(freed > 0 && SystemCaches.LinkTarget(d3d) is not null && Directory.Exists(Path.Combine(dest, "D3DSCache")) && Directory.Exists(dest),
              "cache disk: clearing through the link keeps the link and the destination");
        check(!Directory.EnumerateFileSystemEntries(Path.Combine(dest, "D3DSCache")).Any(), "cache disk: clearing through the link empties the cache");
        Put(Path.Combine(dest, "D3DSCache", "again", "new.bin"), "novo");

        // VOLTAR com arquivo em uso: a junção fica, nada some
        var amd = Path.Combine(local, "AMD", "DxcCache");
        disk.FailCopy = f => f.EndsWith("p2.bin");
        r = SystemCacheMove.MoveBack([amd], disk, dest);
        check(r.InUse.Count == 1 && SystemCaches.LinkTarget(amd) is not null && File.Exists(Path.Combine(dest, "AMD", "DxcCache", "p2.bin"))
              && !Directory.EnumerateFileSystemEntries(Path.Combine(local, "AMD")).Any(x => x.Contains(".ldr-")), "cache disk: going back with a file in use keeps the link and the files");
        disk.FailCopy = _ => false;
        // VOLTAR de verdade
        r = SystemCacheMove.MoveBack(SystemCacheMove.Linked(local, low, disk).Select(x => x.Source), disk, dest);
        check(r.Done.Count == plan.Count && r.Failed.Count == 0, "cache disk: everything came back" + (r.Failed.Count + r.InUse.Count > 0 ? " — " + string.Join("; ", r.Failed.Select(f => f.Dir + ": " + f.Error).Concat(r.InUse)) : ""));
        check(SystemCaches.LinkTarget(d3d) is null && File.ReadAllText(Path.Combine(d3d, "again", "new.bin")) == "novo", "cache disk: back to a normal folder with its files");
        check(File.ReadAllText(Path.Combine(amd, "p1.bin")) == "amd1", "cache disk: AMD files back too");
        check(!Directory.Exists(Path.Combine(dest, "D3DSCache")) && !Directory.Exists(Path.Combine(dest, "AMD")) && Directory.Exists(dest),
              "cache disk: the copies on the other disk go, the chosen folder stays");
        // o outro disco desconectado: VOLTAR só tira a junção
        var gone = Path.Combine(root, "d", "sumiu");
        Directory.CreateDirectory(gone);
        var vk = Path.Combine(local, "AMD", "VkCache");
        Directory.Delete(vk);
        disk.Link(vk, gone);
        Directory.Delete(gone);
        check(!SystemCaches.Usable(vk) && SystemCaches.Usable(d3d), "cache disk: a link to a missing disk is left out of the cleanup list");
        r = SystemCacheMove.MoveBack([vk], disk, null);
        check(r.Done.Count == 1 && SystemCaches.LinkTarget(vk) is null && Directory.Exists(vk), "cache disk: missing disk = just the link goes");
        check(await PortData.ClearAsync(Path.Combine(root, "nada")) == 0, "cache disk: clearing a missing folder is harmless");
    
        // No Windows (o CI roda nele): a junção de verdade, pelo WindowsCacheDisk
        if (OperatingSystem.IsWindows())
        {
            var win = new WindowsCacheDisk();
            var tgt = Path.Combine(root, "win", "alvo");
            var lnk = Path.Combine(root, "win", "junção");
            Put(Path.Combine(tgt, "a.bin"), "dentro");
            win.Link(lnk, tgt);
            check(win.LinkTarget(lnk) is { } t && Path.GetFullPath(t).TrimEnd('\\').Equals(Path.GetFullPath(tgt).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase),
                  "cache disk (Windows): the real junction points to the target");
            check(File.ReadAllText(Path.Combine(lnk, "a.bin")) == "dentro", "cache disk (Windows): files read through the junction");
            File.WriteAllText(Path.Combine(lnk, "b.bin"), "novo");
            check(File.Exists(Path.Combine(tgt, "b.bin")), "cache disk (Windows): files written through the junction land on the target");
            check(SystemCaches.LinkTarget(lnk) is not null && win.LinkTarget(tgt) is null, "cache disk (Windows): junction detected, normal folder not");
            win.Unlink(lnk);
            check(!Directory.Exists(lnk) && File.Exists(Path.Combine(tgt, "a.bin")) && File.Exists(Path.Combine(tgt, "b.bin")),
                  "cache disk (Windows): removing the junction keeps the files on the other side");
            check(win.Disk(tgt) is { } facts && facts.Format.Length > 0, "cache disk (Windows): disk facts read");
        }
    }
}
