using System;
using BattleStats.UI;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace BattleStats.Windows.Tabs;

/// <summary>Party: every member's rates and totals in one table, with Reset.</summary>
public sealed class PartyTab : ITab
{
    private readonly Plugin plugin;

    public PartyTab(Plugin plugin) => this.plugin = plugin;

    public string Title => "Party";

    public void Draw()
    {
        Layout.Panes("##party", new Pane("Party", DrawTable, 420f, "Reset##partyReset", () => plugin.Tracker.Reset()));
    }

    private void DrawTable()
    {
        var t = plugin.Tracker;
        var members = t.GetView();
        if (members.Count == 0)
        {
            ImGui.TextDisabled("No party.");
            return;
        }
        var seconds = Math.Max(t.Duration.TotalSeconds, 1);
        ulong partyDamage = 0;
        foreach (var (_, s) in members) partyDamage += s.Damage;

        // The table ends before the note below; drawn while it is still open, the note would land in its last column.
        using (var table = ImRaii.Table("##partyTable", 8,
            ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.PadOuterX))
        {
            if (table) DrawRows(members, seconds, partyDamage);
        }

        ImGui.Spacing();
        ImGui.PushTextWrapPos(0);
        ImGui.TextDisabled("HPS is shown for healers. Share is each member's part of the party's damage. Pets and summons count toward their owner.");
        ImGui.PopTextWrapPos();
    }

    private static void DrawRows(System.Collections.Generic.List<MemberView> members, double seconds, ulong partyDamage)
    {
        ImGui.TableSetupColumn("Job", ImGuiTableColumnFlags.WidthFixed);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch, 2.2f);
        foreach (var name in new[] { "DPS", "HPS", "Damage", "Share", "Healed", "Taken" })
            ImGui.TableSetupColumn(name, ImGuiTableColumnFlags.WidthStretch, 1f);
        ImGui.TableHeadersRow();

        foreach (var (m, s) in members)
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            StatsKit.JobTag(m);
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(m.Name);
            Number(StatsKit.Format(s.Damage / seconds));
            if (m.IsHealer) Number(StatsKit.Format(s.Healing / seconds));
            else Number("", dim: true);
            Number(StatsKit.Format(s.Damage));
            Number(partyDamage == 0 ? "" : $"{100.0 * s.Damage / partyDamage:0.0}%", dim: true);
            Number(StatsKit.Format(s.Healing));
            Number(StatsKit.Format(s.DamageTaken));
        }
    }

    private static void Number(string text, bool dim = false)
    {
        ImGui.TableNextColumn();
        if (dim) ImGui.TextDisabled(text);
        else ImGui.TextUnformatted(text);
    }
}
