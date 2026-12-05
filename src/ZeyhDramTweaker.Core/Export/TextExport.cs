using System.Globalization;
using System.Text;
using ZeyhDramTweaker.Core.Localization;
using ZeyhDramTweaker.Core.Model;

namespace ZeyhDramTweaker.Core.Export;

/// <summary>Plain-text dump of a result, column-aligned, for pasting into Discord/WhatsApp/notes.</summary>
public static class TextExport
{
    public static string Build(CalcResult r)
    {
        var L = Loc.Instance;
        var i = r.Input;
        var plat = Catalog.Get(i.Platform);
        var ic = Catalog.Ic(i.IcId);
        var sb = new StringBuilder();
        sb.AppendLine($"{L["app.title"]} — {L["ui.preset." + i.Preset]}");
        sb.AppendLine($"{L[plat.NameKey]} | {(ic.Name.StartsWith("ic.") ? L[ic.Name] : ic.Name)} | {L.Profile(i.Profile)} | {i.MTs} MT/s | {i.Ranks}R × {i.Dimms}");
        sb.AppendLine();
        bool anyCurrent = r.Sections.Any(s => s.Rows.Any(x => x.Current != null));
        foreach (var s in r.Sections)
        {
            sb.AppendLine($"[{L[s.TitleKey]}]  ({L["prov." + s.Provenance]})");
            var cols = s.ColumnKeys.Select(k => L[k]).ToList();
            bool cur = anyCurrent && s.Rows.Any(x => x.Current != null);
            if (cur) cols.Add(L["col.current"]);
            int nameW = Math.Max(10, s.Rows.Max(x => Columns(x.Name))) + 2;
            var cells = s.Rows.Select(x => x.Values.Select(v => L.Value(v)).Concat(cur ? new[] { x.Current is { } c ? L.Value(c) : "" } : Array.Empty<string>()).ToArray()).ToList();
            var widths = cols.Select((c, ci) => Math.Max(Columns(c), cells.Max(row => Columns(row.ElementAtOrDefault(ci) ?? ""))) + 2).ToArray();
            if (cols.Count > 1)
                sb.AppendLine(new string(' ', nameW) + string.Concat(cols.Select((c, ci) => Pad(c, widths[ci]))));
            for (int ri = 0; ri < s.Rows.Count; ri++)
                sb.AppendLine(Pad(s.Rows[ri].Name, nameW) + string.Concat(cells[ri].Select((c, ci) => Pad(c, widths[ci]))).TrimEnd());
            sb.AppendLine();
        }
        if (r.Notices.Count > 0)
        {
            sb.AppendLine($"[{L["ui.notices"]}]");
            foreach (var n in r.Notices) sb.AppendLine($"- {L.Notice(n)}");
        }
        return sb.ToString().TrimEnd() + Environment.NewLine;
    }

    static string Pad(string value, int width) => value + new string(' ', width - Columns(value));

    // Plain-text alignment for monospaced clients: count ideographs, kana and fullwidth forms as two columns.
    static int Columns(string value)
    {
        int width = 0;
        foreach (var rune in value.EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark) continue;
            width += rune.Value is >= 0x3000 and <= 0x9FFF or >= 0xF900 and <= 0xFAFF
                or >= 0xFF01 and <= 0xFF60 or >= 0xFFE0 and <= 0xFFE6 or >= 0x20000 and <= 0x3FFFF ? 2 : 1;
        }
        return width;
    }
}
