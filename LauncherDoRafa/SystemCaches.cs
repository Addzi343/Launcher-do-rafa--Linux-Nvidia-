namespace LauncherDoRafa;

/// <summary>
/// Os caches de shaders que ficam FORA do launcher, no perfil do Windows: o do DirectX (D3DSCache) e os do driver da
/// placa de vídeo (NVIDIA, AMD, Intel). É para onde o pessoal olha quando o disco enche (pedido do Discord, 11/12/2026:
/// "aonde limpa o cache": um D3DSCache de 13,9 GB e um NVIDIA de 2 GB em AppData\Local). São de todos os jogos do PC, não
/// só deste: apagar é seguro (é o que a Limpeza de Disco do Windows faz em "Cache de sombreador DirectX"), mas cada jogo
/// monta os shaders dele de novo na próxima vez. Só pastas de cache conhecidas: nada de Temp, nem a pasta inteira do driver.
/// </summary>
public static class SystemCaches
{
    /// <summary>As pastas de cache (existam ou não), a partir de AppData\Local e AppData\LocalLow.</summary>
    public static List<string> Candidates(string local, string? localLow)
    {
        var list = new List<string>();
        if (local is { Length: > 0 })
        {
            list.Add(Path.Combine(local, "D3DSCache"));
            foreach (var d in new[] { "DXCache", "GLCache" }) list.Add(Path.Combine(local, "NVIDIA", d));
            list.Add(Path.Combine(local, "NVIDIA Corporation", "NV_Cache"));
            foreach (var d in new[] { "DxCache", "DxcCache", "Dx9Cache", "VkCache", "GLCache", "OglCache" }) list.Add(Path.Combine(local, "AMD", d));
            list.Add(Path.Combine(local, "Intel", "ShaderCache"));
        }
        if (localLow is { Length: > 0 })
        {
            list.Add(Path.Combine(localLow, "NVIDIA", "PerDriverVersion", "DXCache"));
            list.Add(Path.Combine(localLow, "Intel", "ShaderCache"));
        }
        return list;
    }

    /// <summary>AppData\Local e AppData\LocalLow deste usuário.</summary>
    public static (string Local, string? LocalLow) Roots()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var low = local is { Length: > 0 } && Path.GetDirectoryName(local.TrimEnd('\\', '/')) is { } appData ? Path.Combine(appData, "LocalLow") : null;
        return (local, low);
    }

    /// <summary>
    /// As que existem neste PC. Uma que foi para outro disco (SystemCacheMove: no lugar dela ficou uma junção) entra
    /// enquanto o outro disco está lá; com ele desconectado, fica de fora (não há o que medir nem apagar).
    /// </summary>
    public static List<string> Dirs()
    {
        try
        {
            var (local, low) = Roots();
            return Candidates(local, low).Where(Usable).ToList();
        }
        catch { return []; }
    }

    /// <summary>A pasta existe e, se for uma junção, o outro lado também.</summary>
    public static bool Usable(string dir) => Directory.Exists(dir) && (LinkTarget(dir) is not { } t || Directory.Exists(t));

    /// <summary>Para onde aponta a junção (ou o link) no lugar da pasta; null = pasta normal ou que não existe.</summary>
    public static string? LinkTarget(string dir)
    {
        try
        {
            var info = new DirectoryInfo(dir);
            var attrs = info.Attributes;
            if ((int)attrs == -1 || !attrs.HasFlag(FileAttributes.ReparsePoint) || info.LinkTarget is not { Length: > 0 } t) return null;
            if (t.StartsWith(@"\??\", StringComparison.Ordinal) || t.StartsWith(@"\\?\", StringComparison.Ordinal)) t = t[4..]; // a junção guarda \??\D:\...
            return Path.GetFullPath(t, Path.GetDirectoryName(Path.GetFullPath(dir))!);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }
}
