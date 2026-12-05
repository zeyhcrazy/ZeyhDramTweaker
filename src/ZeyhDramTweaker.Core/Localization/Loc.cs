using System.ComponentModel;
using System.Globalization;
using ZeyhDramTweaker.Core.Model;

namespace ZeyhDramTweaker.Core.Localization;

/// <summary>Localized strings. WPF binds to the indexer (<c>{Binding [key], Source={x:Static loc:Loc.Instance}}</c>);
/// switching <see cref="Language"/> raises "Item[]" so every bound label refreshes live.</summary>
public sealed partial class Loc : INotifyPropertyChanged
{
    public static IReadOnlyList<(string Code, string Name)> Languages { get; } = Array.AsReadOnly(new[]
    {
        ("pt", "Português"), ("en", "English"), ("it", "Italiano"),
        ("ru", "Русский"), ("zh-Hans", "简体中文"), ("ja", "日本語"),
    });

    public static Loc Instance { get; } = new();
    public event PropertyChangedEventHandler? PropertyChanged;

    string _lang = ResolveLanguage(CultureInfo.CurrentUICulture.Name);

    static string ResolveLanguage(string tag)
    {
        var parts = tag.Split('-');
        if (parts[0].Equals("zh", StringComparison.OrdinalIgnoreCase))
        {
            if (parts.Length == 1 || parts[1].ToLowerInvariant() is "hans" or "cn" or "sg")
                return "zh-Hans";
            return "en";
        }
        foreach (var (code, _) in Languages)
            if (parts[0].Equals(code, StringComparison.OrdinalIgnoreCase)) return code;
        return "en";
    }
    public string Language
    {
        get => _lang;
        set
        {
            var resolved = ResolveLanguage(value);
            if (resolved == _lang) return;
            _lang = resolved;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
        }
    }

    public string this[string key] =>
        Tables[_lang].TryGetValue(key, out var s) ? s : Tables["en"].TryGetValue(key, out var e) ? e : key;

    public string Format(string key, params object[] args)
    {
        var resolved = args.Select(a => a is string s && Tables["en"].ContainsKey(s) ? this[s] : a).ToArray();
        try { return string.Format(CultureInfo.InvariantCulture, this[key], resolved); }
        catch (FormatException) { return this[key]; }
    }

    public string Notice(Notice n) => Format(n.Key, n.Args);

    /// <summary>Translates BIOS option words the engines emit (Enabled, Disabled, Auto...).</summary>
    public string Value(string? v)
    {
        if (v == null) return "—";
        var value = Display(v);
        if (value.StartsWith("Auto (", StringComparison.Ordinal)) return this["val.Auto"] + value[4..];
        var key = "val." + value;
        return Tables["en"].ContainsKey(key) ? this[key] : value;
    }

    /// <summary>One spelling for termination values: the 1.7.3 tables and the BIOS read-back say "(48)RZQ/5" / "OFF",
    /// the DDR5 engine "RZQ/5 (48)" / "Off". Shown everywhere as "RZQ/5 (48)" and "Off".</summary>
    public static string Display(string v)
    {
        if (v == "OFF") return "Off";
        // voltages: "1.150" -> "1.15", keep real third decimals ("1.125")
        if (v.Length == 5 && v[1] == '.' && v[4] == '0' && char.IsDigit(v[0]) && char.IsDigit(v[2]) && char.IsDigit(v[3])) return v[..4];
        var m = System.Text.RegularExpressions.Regex.Match(v, @"^\((\d+(?:\.\d+)?)\)\s*RZQ/(\d)$");
        return m.Success ? $"RZQ/{m.Groups[2].Value} ({m.Groups[1].Value})" : v;
    }

    public string Profile(Profile p) => this["prof." + p];

    static readonly Dictionary<string, Dictionary<string, string>> Tables = new()
    {
        ["pt"] = Pt(),
        ["en"] = En(),
        ["it"] = It(),
        ["ru"] = Ru(),
        ["zh-Hans"] = ZhHans(),
        ["ja"] = Ja(),
    };
}
