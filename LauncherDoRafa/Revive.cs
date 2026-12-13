using System.Diagnostics;

namespace LauncherDoRafa;

/// <summary>
/// Project ReVIve (github.com/VictoryX-dev/Revive, antes VictoryX): runtime de compatibilidade em Rust da família do
/// VIctory, feito e medido numa Radeon RX 9070 XT (FSR 4, geração de quadros do FSR, ray tracing). GPL-3.0. O pacote
/// deles traz o revive.exe (o launcher deles, eframe/egui) e o revive-runtime.exe (o jogo), com fidelityfx, D3D12 e
/// SDL3 ao lado. Eles publicam uma pré-release "dev-AAAA.MM.DD-N-commit" a cada merge no main (ReVIve-AMD-&lt;versão&gt;.zip,
/// tudo numa pasta de cima); o backup-revive.yml guarda aqui cada uma como "revive-&lt;versão&gt;", revive-windows.zip, sem a
/// pasta de cima. Fica em &lt;pasta do jogo&gt;\revive.
///
/// As opções (perfil do console, FSR/DLSS, geração de quadros, orçamento de memória, teclas...) mudam a cada versão e
/// moram no launcher deles: como no foxhound, o Launcher do Rafa não abre o revive-runtime.exe direto, e sim o
/// revive.exe:
///   revive.exe --play     abre o jogo na hora, com as opções salvas no launcher deles (main.rs play: sem janela)
///   revive.exe            a janela deles (CONFIGURAR)
/// O revive.exe acha o runtime ao lado dele, e o jogo pelo game_exe do launcher.toml deles ou pela VICTORYX_GAME_DIR. O
/// launcher passa a VICTORYX_GAME_DIR e, se o launcher.toml ainda não diz qual é o jogo, escreve o game_exe nele (a
/// mesma chave que a janela deles grava ao escolher o executável).
///
/// Saves, cache e logs ficam em %LOCALAPPDATA%\VictoryX (o nome de antes ficou: settings.rs app_dir). A primeira partida
/// compila todos os pipelines antes de jogar (6 a 15 minutos, com um contador na janela do jogo).
/// </summary>
public static class Revive
{
    public const string Key = "revive";
    public const string Folder = "revive";
    public const string LauncherExe = "revive.exe";
    public const string RuntimeExe = "revive-runtime.exe";

    /// <summary>%LOCALAPPDATA%\VictoryX: o launcher.toml e os logs do launcher deles.</summary>
    public static string Home => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VictoryX");
    /// <summary>O jogo deles: saves e configurações (data) e os pipelines (cache).</summary>
    public static string DataDir => Path.Combine(Home, "game", "data");
    public static string CacheDir => Path.Combine(Home, "game", "cache");
    public static string LogDir => Path.Combine(Home, "logs");
    public static string SettingsFile => Path.Combine(Home, "launcher.toml");

    /// <summary>O revive.exe instalado (o que o launcher guardou ao instalar, ou procurado na pasta).</summary>
    public static string? Exe(string game, string? installedExe)
    {
        if (installedExe is { Length: > 0 } && File.Exists(Path.Combine(game, installedExe))) return Path.Combine(game, installedExe);
        var root = Path.Combine(game, Folder);
        try
        {
            if (!Directory.Exists(root)) return null;
            return Directory.EnumerateFiles(root, LauncherExe, new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 3 })
                .OrderBy(f => f.Length).FirstOrDefault();
        }
        catch { return null; }
    }

    /// <summary>
    /// Se o launcher.toml deles ainda não diz qual é o jogo, põe o game_exe no começo (uma chave solta do TOML tem que vir
    /// antes das tabelas). Um game_exe que já está lá fica: é o que a pessoa escolheu na janela deles.
    /// </summary>
    public static void EnsureGameExe(string game, string? file = null)
    {
        file ??= SettingsFile;
        var exe = Path.Combine(game.TrimEnd('\\', '/'), "game_scarlett_master.exe");
        if (exe.Contains('\'') || exe.Contains('\n')) return; // não cabe numa string literal do TOML: fica a VICTORYX_GAME_DIR
        try
        {
            var text = File.Exists(file) ? File.ReadAllText(file) : "";
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.StartsWith('[')) break; // as tabelas: daqui para baixo não é mais chave solta
                if (line.StartsWith("game_exe", StringComparison.Ordinal) && line[8..].TrimStart().StartsWith('=')) return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, $"game_exe = '{exe}'\n" + text);
        }
        catch { /* sem conseguir escrever, o revive.exe ainda acha o jogo pela VICTORYX_GAME_DIR */ }
    }

    /// <summary>O revive.exe com a pasta do jogo: "--play" abre o jogo, "" a janela deles.</summary>
    public static ProcessStartInfo StartInfo(string exe, string game, string mode)
    {
        var dir = Path.GetDirectoryName(exe)!;
        var psi = new ProcessStartInfo(exe) { WorkingDirectory = dir, UseShellExecute = false };
        if (mode.Length > 0) psi.ArgumentList.Add(mode);
        PortEnv.Clean(psi, Key); // nada dos outros ports (o revive.exe também tira as VICTORYX_* que herda, menos a da pasta)
        psi.Environment["VICTORYX_GAME_DIR"] = game.TrimEnd('\\', '/');
        return psi;
    }

    /// <summary>As opções principais do launcher.toml deles (para o painel ligar FPS e configuração).</summary>
    public static Dictionary<string, string> MainSettings()
    {
        var s = new Dictionary<string, string>();
        try
        {
            if (!File.Exists(SettingsFile)) return s;
            foreach (var raw in File.ReadLines(SettingsFile))
            {
                var line = raw.Trim();
                if (line.StartsWith('[')) break;
                var eq = line.IndexOf('=');
                if (eq <= 0) continue;
                var key = line[..eq].Trim();
                if (key is not ("console" or "stream_budget" or "frame_rate" or "display_mode")) continue;
                var v = line[(eq + 1)..].Trim().Trim('"', '\'');
                if (v.Length is > 0 and <= 20) s["REVIVE_" + key.ToUpperInvariant()] = v;
            }
        }
        catch { /* sem o arquivo: nada */ }
        return s;
    }
}
