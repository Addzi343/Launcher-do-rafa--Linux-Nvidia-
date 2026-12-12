using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace LauncherDoRafa;

/// <summary>De quem é o PC, para tirar dos textos: a pasta do usuário, o nome dele e o do PC.</summary>
public sealed record IaRedactContext(string? UserProfile, string? UserName, string? MachineName)
{
    public static IaRedactContext Current => new(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.UserName, Environment.MachineName);
}

/// <summary>
/// Assistente de IA: o que sai do PC passa por aqui antes. Tira o nome do usuário (nos caminhos e solto no texto), o
/// nome do PC, e-mails, IPs, chaves de produto do Windows e qualquer coisa com cara de token ou chave de API (as do
/// próprio assistente, guardadas no PC, inclusive). O que fica: caminhos sem o nome, versões, endereços de queda.
/// </summary>
public static class IaPrivacy
{
    /// <summary>As chaves de API guardadas no PC (os provedores do assistente): nunca saem em texto nenhum.</summary>
    private static readonly HashSet<string> Secrets = new(StringComparer.Ordinal);

    public static void RegisterSecret(string? secret)
    {
        if (string.IsNullOrWhiteSpace(secret) || secret.Trim().Length < 8) return;
        lock (Secrets) Secrets.Add(secret.Trim());
    }

    public static void ForgetSecret(string? secret)
    {
        if (secret is null) return;
        lock (Secrets) Secrets.Remove(secret.Trim());
    }

    /// <summary>Tira só as chaves guardadas (e as que têm cara de chave). Os relatórios de erro também passam por aqui.</summary>
    public static string StripSecrets(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        string[] known;
        lock (Secrets) known = Secrets.OrderByDescending(s => s.Length).ToArray();
        foreach (var s in known) text = text.Replace(s, "<chave>", StringComparison.Ordinal);
        foreach (var (re, replace) in TokenRules) text = re.Replace(text, replace);
        return text;
    }

    // tokens e chaves de API dos serviços mais comuns, e "senha=...", "token: ..." (fica o nome, sai o valor)
    private static readonly (Regex Re, string Replace)[] TokenRules =
    [
        (new Regex(@"\bsk-or-v1-[A-Za-z0-9]{20,}", RegexOptions.Compiled), "<chave>"),
        (new Regex(@"\bsk-(?:proj-|ant-)?[A-Za-z0-9_\-]{16,}", RegexOptions.Compiled), "<chave>"),
        (new Regex(@"\bgsk_[A-Za-z0-9]{20,}", RegexOptions.Compiled), "<chave>"),
        (new Regex(@"\bAIza[0-9A-Za-z_\-]{30,}", RegexOptions.Compiled), "<chave>"),
        (new Regex(@"\bgh[pousr]_[A-Za-z0-9]{30,}", RegexOptions.Compiled), "<chave>"),
        (new Regex(@"\bgithub_pat_[A-Za-z0-9_]{30,}", RegexOptions.Compiled), "<chave>"),
        (new Regex(@"\bxox[abprs]-[A-Za-z0-9\-]{10,}", RegexOptions.Compiled), "<chave>"),
        (new Regex(@"\beyJ[A-Za-z0-9_\-]{8,}\.[A-Za-z0-9_\-]{8,}\.[A-Za-z0-9_\-]{8,}", RegexOptions.Compiled), "<token>"),
        (new Regex(@"https?://(?:ptb\.|canary\.)?discord(?:app)?\.com/api/webhooks/\S+", RegexOptions.Compiled | RegexOptions.IgnoreCase), "<webhook>"),
        (new Regex(@"\b(Bearer|Basic)\s+[A-Za-z0-9._~+/=\-]{12,}", RegexOptions.Compiled), "$1 <token>"),
        (new Regex(@"(?i)\b(api[_\-]?key|apikey|access[_\-]?token|auth[_\-]?token|token|secret|password|passwd|senha)(\s*[=:]\s*)(""?)[^\s""',;]{6,}", RegexOptions.Compiled), "$1$2$3<oculto>"),
    ];

    private static readonly Regex Email = new(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.Compiled);
    // chave de produto do Windows (XXXXX-XXXXX-XXXXX-XXXXX-XXXXX)
    private static readonly Regex ProductKey = new(@"\b[A-Z0-9]{5}(?:-[A-Z0-9]{5}){4}\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    // IPv4: 4 números de 0 a 255. Não pega versões (v1.0.2.1, 2026.11.30.02, 1.2.3.4.5)
    private static readonly Regex Ipv4 = new(@"(?<![\w.\-])(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d)(?![\w]|\.\d)", RegexOptions.Compiled);
    private static readonly Regex Ipv6 = new(@"(?<![\w:])(?:[0-9a-fA-F]{1,4}:){4,7}[0-9a-fA-F]{1,4}(?![\w:])", RegexOptions.Compiled);
    // a pasta de qualquer usuário (C:\Users\fulano\..., /home/fulano/...): o nome some, o resto do caminho fica
    private static readonly Regex AnyUserDir = new(@"(?i)\b([A-Z]:[\\/]{1,2}(?:Users|Usuários|Documents and Settings)[\\/]{1,2})(?!%|<)[^\\/:*?""<>|\r\n]+", RegexOptions.Compiled);
    private static readonly Regex HomeDir = new(@"(/home/|/Users/)(?!<)[^/\s:]+", RegexOptions.Compiled);

    /// <summary>
    /// O texto pronto para sair do PC. Os nomes do usuário e do PC são trocados por &lt;oculto&gt;, a pasta do usuário
    /// por %USERPROFILE%, e-mails por &lt;email&gt;, IPs por &lt;ip&gt;, chaves e tokens por &lt;chave&gt;.
    /// </summary>
    public static string Redact(string? text, IaRedactContext? ctx = null)
    {
        if (string.IsNullOrEmpty(text)) return text ?? "";
        ctx ??= IaRedactContext.Current;
        text = StripSecrets(text);
        if (ctx.UserProfile is { Length: > 3 } profile)
            foreach (var form in new[] { profile.Replace("\\", "\\\\"), profile, profile.Replace('\\', '/') }.Distinct())
                text = text.Replace(form, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
        text = AnyUserDir.Replace(text, "$1<usuario>");
        text = HomeDir.Replace(text, "$1<usuario>");
        text = Email.Replace(text, "<email>");
        text = ProductKey.Replace(text, "<chave>");
        text = Ipv4.Replace(text, m => m.Value is "127.0.0.1" or "0.0.0.0" ? m.Value : "<ip>");
        text = Ipv6.Replace(text, "<ip>");
        // os nomes mais compridos primeiro: um nome que contém o outro não sobra pela metade
        foreach (var name in new[] { ctx.UserName, ctx.MachineName }.OfType<string>().Where(n => n.Length >= 3).OrderByDescending(n => n.Length))
            text = Regex.Replace(text, $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(name)}(?![\p{{L}}\p{{N}}])", "<oculto>", RegexOptions.IgnoreCase);
        return text;
    }
}

/// <summary>Guarda um segredo (a chave de API de um provedor) no arquivo de configurações sem deixar legível.</summary>
public interface ISecretProtector
{
    string Protect(string plain);
    /// <summary>null = não deu para abrir (outro usuário do Windows, arquivo copiado de outro PC).</summary>
    string? Unprotect(string stored);
}

/// <summary>
/// DPAPI do Windows no escopo do usuário (o mesmo do ProtectedData.Protect com DataProtectionScope.CurrentUser, direto
/// no crypt32.dll, sem pacote a mais): só este usuário, neste PC, abre de novo.
/// </summary>
public sealed class DpapiProtector : ISecretProtector
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("LauncherDoRafa.IA.v1");
    private const string Prefix = "dpapi:";

    public string Protect(string plain)
    {
        var data = Encoding.UTF8.GetBytes(plain);
        return Prefix + Convert.ToBase64String(Crypt(data, protect: true) ?? throw new InvalidOperationException("DPAPI"));
    }

    public string? Unprotect(string stored)
    {
        if (!stored.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        try { return Crypt(Convert.FromBase64String(stored[Prefix.Length..]), protect: false) is { } b ? Encoding.UTF8.GetString(b) : null; }
        catch { return null; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Blob { public int Size; public IntPtr Data; }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref Blob dataIn, string? description, ref Blob entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob dataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(ref Blob dataIn, IntPtr description, ref Blob entropy, IntPtr reserved, IntPtr prompt, int flags, out Blob dataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr mem);

    private const int UiForbidden = 0x1;

    private static byte[]? Crypt(byte[] data, bool protect)
    {
        var inH = GCHandle.Alloc(data, GCHandleType.Pinned);
        var enH = GCHandle.Alloc(Entropy, GCHandleType.Pinned);
        try
        {
            var dataIn = new Blob { Size = data.Length, Data = inH.AddrOfPinnedObject() };
            var entropy = new Blob { Size = Entropy.Length, Data = enH.AddrOfPinnedObject() };
            var ok = protect
                ? CryptProtectData(ref dataIn, "LauncherDoRafa", ref entropy, IntPtr.Zero, IntPtr.Zero, UiForbidden, out var outBlob)
                : CryptUnprotectData(ref dataIn, IntPtr.Zero, ref entropy, IntPtr.Zero, IntPtr.Zero, UiForbidden, out outBlob);
            if (!ok) return null;
            try
            {
                var result = new byte[outBlob.Size];
                Marshal.Copy(outBlob.Data, result, 0, outBlob.Size);
                return result;
            }
            finally { LocalFree(outBlob.Data); }
        }
        finally { inH.Free(); enH.Free(); }
    }
}

/// <summary>Fora do Windows (a prévia e os testes): sem cofre, o segredo vai só codificado. Não é proteção.</summary>
public sealed class PlainProtector : ISecretProtector
{
    private const string Prefix = "plain:";
    public string Protect(string plain) => Prefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(plain));

    public string? Unprotect(string stored)
    {
        if (!stored.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        try { return Encoding.UTF8.GetString(Convert.FromBase64String(stored[Prefix.Length..])); }
        catch { return null; }
    }
}

/// <summary>As chaves de API dos provedores do assistente, cifradas no settings.json (Settings.IaKeys).</summary>
public sealed class IaKeyStore(Dictionary<string, string> stored, ISecretProtector protector)
{
    public static ISecretProtector DefaultProtector => OperatingSystem.IsWindows() ? new DpapiProtector() : new PlainProtector();

    public string? Get(string provider)
    {
        if (!stored.TryGetValue(provider, out var s) || s.Length == 0) return null;
        var key = protector.Unprotect(s);
        IaPrivacy.RegisterSecret(key);
        return key;
    }

    public void Set(string provider, string? key)
    {
        if (stored.TryGetValue(provider, out var old)) IaPrivacy.ForgetSecret(protector.Unprotect(old));
        if (string.IsNullOrWhiteSpace(key)) { stored.Remove(provider); return; }
        key = key.Trim();
        stored[provider] = protector.Protect(key);
        IaPrivacy.RegisterSecret(key);
    }

    public bool Has(string provider) => stored.TryGetValue(provider, out var s) && s.Length > 0;

    /// <summary>Para tirar as chaves de qualquer texto que sai do PC (os relatórios de erro também).</summary>
    public void RegisterAll()
    {
        foreach (var p in stored.Keys.ToList()) Get(p);
    }
}
