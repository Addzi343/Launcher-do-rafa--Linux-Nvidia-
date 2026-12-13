using LauncherDoRafa;

/// <summary>
/// ReVIve (VictoryX-dev/Revive): o game_exe que o launcher põe no launcher.toml deles (só se ainda não tem, e no começo,
/// antes das tabelas), o revive.exe com "--play" e a pasta do jogo, e a fonte das versões (só os backups daqui).
/// </summary>
static class ReviveTests
{
    public static void Run(string root, Action<bool, string> check)
    {
        Directory.CreateDirectory(root);
        var game = Path.Combine(root, "jogo");

        // sem o launcher.toml: cria só com o game_exe
        var toml = Path.Combine(root, "a", "launcher.toml");
        Revive.EnsureGameExe(game, toml);
        var text = File.ReadAllText(toml);
        check(text == $"game_exe = '{Path.Combine(game, "game_scarlett_master.exe")}'\n", "ReVIve: launcher.toml novo só com o game_exe");

        // com outras chaves e tabelas, sem game_exe: entra no começo e o resto fica igual
        var toml2 = Path.Combine(root, "b", "launcher.toml");
        Directory.CreateDirectory(Path.GetDirectoryName(toml2)!);
        const string before = "console = \"Auto\"\nframe_rate = 60\n\n[fixes]\ngame_exe_note = \"x\"\n";
        File.WriteAllText(toml2, before);
        Revive.EnsureGameExe(game, toml2);
        var after = File.ReadAllText(toml2);
        check(after.StartsWith("game_exe = '", StringComparison.Ordinal) && after.EndsWith(before, StringComparison.Ordinal), "ReVIve: game_exe no começo, o resto igual");

        // já tem game_exe (o que a pessoa escolheu na janela deles): não mexe
        var toml3 = Path.Combine(root, "c", "launcher.toml");
        Directory.CreateDirectory(Path.GetDirectoryName(toml3)!);
        const string mine = "game_exe = 'D:\\\\Outro\\\\game_scarlett_master.exe'\nconsole = \"SeriesS\"\n";
        File.WriteAllText(toml3, mine);
        Revive.EnsureGameExe(game, toml3);
        check(File.ReadAllText(toml3) == mine, "ReVIve: game_exe da pessoa fica");

        // um "game_exe" dentro de uma tabela não conta como o do jogo
        var toml4 = Path.Combine(root, "d", "launcher.toml");
        Directory.CreateDirectory(Path.GetDirectoryName(toml4)!);
        File.WriteAllText(toml4, "[extra_env]\ngame_exe = \"x\"\n");
        Revive.EnsureGameExe(game, toml4);
        check(File.ReadAllText(toml4).StartsWith("game_exe = '", StringComparison.Ordinal), "ReVIve: game_exe de uma tabela não conta");

        // uma pasta com aspas simples não cabe numa string literal do TOML: não escreve (fica a VICTORYX_GAME_DIR)
        var toml5 = Path.Combine(root, "e", "launcher.toml");
        Revive.EnsureGameExe(Path.Combine(root, "jogo d'água"), toml5);
        check(!File.Exists(toml5), "ReVIve: pasta com aspas simples não vai para o launcher.toml");

        // JOGAR: o revive.exe com --play e a pasta do jogo; nada das variáveis dos outros ports
        Environment.SetEnvironmentVariable("VICTORY_HOME", "x");
        Environment.SetEnvironmentVariable("VICTORYX_TRAINER", "1");
        var exe = Path.Combine(game, Revive.Folder, Revive.LauncherExe);
        var psi = Revive.StartInfo(exe, game + "\\", "--play");
        check(psi.ArgumentList.Count == 1 && psi.ArgumentList[0] == "--play", "ReVIve: JOGAR é revive.exe --play");
        check(psi.Environment["VICTORYX_GAME_DIR"] == game, "ReVIve: VICTORYX_GAME_DIR é a pasta do jogo");
        check(!psi.Environment.ContainsKey("VICTORY_HOME") && !psi.Environment.ContainsKey("VICTORYX_TRAINER"), "ReVIve: sem as variáveis de fora");
        check(Revive.StartInfo(exe, game, "").ArgumentList.Count == 0, "ReVIve: CONFIGURAR abre a janela dele (sem argumento)");
        Environment.SetEnvironmentVariable("VICTORY_HOME", null);
        Environment.SetEnvironmentVariable("VICTORYX_TRAINER", null);

        // o revive.exe instalado: o guardado, ou procurado na pasta revive
        Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        File.WriteAllText(exe, "");
        check(Revive.Exe(game, null) == exe, "ReVIve: acha o revive.exe na pasta revive");

        // mod menu: o carregador (d3dcompiler_47.dll) e o zrox.toml ao lado do revive-runtime.exe
        var bin = Path.Combine(game, Revive.Folder);
        File.WriteAllText(Path.Combine(bin, Revive.RuntimeExe), "");
        check(ModMenu.Supported(Revive.Key), "ReVIve: tem mod menu");
        check(ModMenu.PortDir(Revive.Key, game) == bin, "ReVIve: mod menu ao lado do revive-runtime.exe");
        var keys = ModMenu.TakenKeys(Revive.Key, []).Select(k => k.Key).ToList();
        check(new[] { "F5", "F6", "F7", "F8", "F9", "F10" }.All(keys.Contains), "ReVIve: teclas do port (F5 a F10) não vão para o LDR Menu");
        check(ModMenu.PortName(Revive.Key) == "ReVIve", "ReVIve: nome na tela de teclas");

        // página MODS: a pasta mods ao lado do revive-runtime.exe; só os mods de .dll/.asi soltos
        check(ExtraMods.Supported(Revive.Key) && ExtraMods.VictoryLike(Revive.Key), "ReVIve: página MODS com a receita do VIctory");
        var folders = ExtraMods.FoldersOf(Revive.Key, game);
        check(folders is not null && folders.Bin == bin && folders.Mods == Path.Combine(bin, "mods") && folders.Root == bin, "ReVIve: pastas dos mods");
        bool On(string id) => ExtraMods.All.First(m => m.Id == id).On(Revive.Key);
        check(On("vimenu") && On("vicecam") && On("vicemon") && On("fp-drivecam") && On("protagonist-swap") && On("vise") && On("menyoo"), "ReVIve: mods que carregam");
        check(!On("kerosene") && !On("larpfpv") && !On(Sixm.ModId) && !On("spotify-radio"), "ReVIve: sem os que não carregam (Kerosene, LarpFPV, sixm)");

        check(TrueKeys.Supported(Revive.Key, false), "ReVIve: truekeys (mouse e teclado) vale");

        // as versões: só os backups daqui, revive-<versão>, revive-windows.zip na pasta revive
        var src = PortSource.Revive(new Config());
        check(src.MirrorOnly && src.MirrorPrefix == "revive-" && src.AssetName == "revive-windows.zip" && src.SubDir == "revive" && src.ExeName == "revive.exe",
            "ReVIve: fonte das versões (backups revive-*, pasta revive)");
    }
}
