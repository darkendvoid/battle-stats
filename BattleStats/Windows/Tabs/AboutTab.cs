using BattleStats.UI;
using Dalamud.Bindings.ImGui;

namespace BattleStats.Windows.Tabs;

/// <summary>About: what the plugin does, how it counts, its commands.</summary>
public sealed class AboutTab : ITab
{
    private readonly Plugin plugin;

    public AboutTab(Plugin plugin) => this.plugin = plugin;

    public string Title => "About";

    public void Draw()
    {
        Widgets.SectionHeader($"Battle Stats {plugin.Version}");
        Wrapped("Tracks your party from the battle log in real time: damage per second, total damage done, total healed and total damage " +
                "taken for each member, and healing per second for healers. By darkendvoid, AGPL-3.0-or-later.");

        ImGui.Spacing();
        Widgets.SectionHeader("Requirements");
        Wrapped("None.");

        ImGui.Spacing();
        Widgets.SectionHeader("How it counts");
        Wrapped("It reads the game's battle log results directly, not the chat text, so it works in any client language and whatever your chat " +
                "filters hide. Damage, blocked and parried damage count as damage; heals (overheal included) as healing; damage-over-time and " +
                "heal-over-time ticks count too. Pets and summons (fairy, carbuncle, Bahamut, turrets, ...) count toward their owner.");
        ImGui.Spacing();
        Wrapped("A fight starts on the first damage dealt or taken by the party, or when anyone in the party enters combat, and ends 3 seconds " +
                "after nobody is in combat. DPS and HPS are divided by the fight's length. Everyone in the party list is tracked, Trust and Duty " +
                "Support NPCs included; alliance members aren't.");

        ImGui.Spacing();
        Widgets.SectionHeader("Windows");
        Wrapped("The title bar's minimize button swaps this window for a small meter that stays on screen during fights. Its restore button, " +
                "/bstats or the plugin installer bring the full window back.");

        ImGui.Spacing();
        Widgets.SectionHeader("Commands");
        Command("/bstats", "open or close this window");
        Command("/bstats reset", "clear the numbers");
        Command("/bstats config", "open the Settings tab");
        Command("/bstats help", "list the commands in chat");
    }

    private static void Wrapped(string text)
    {
        ImGui.PushTextWrapPos(0);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
    }

    /// <summary>The command in the accent colour, what it does dimmed beside it.</summary>
    private static void Command(string command, string what)
    {
        ImGui.TextColored(Theme.Accent, command);
        ImGui.SameLine();
        ImGui.TextDisabled(what);
    }
}
