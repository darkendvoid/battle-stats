# Battle Stats

Dalamud plugin (API 15) that tracks your party in real time from the battle log. For each party member it shows:

| Stat | Who |
| --- | --- |
| DPS (damage per second) | everyone |
| HPS (healing per second) | healers only (CNJ, WHM, SCH, AST, SGE) |
| Dmg (total damage done) | everyone |
| Share (part of the party's damage) | everyone, main window only |
| Healed (total healing done) | everyone |
| Taken (total damage taken) | everyone |

The job tag next to each name is coloured by role (tank blue, healer green, DPS red).

## Install

1. In game, open `/xlsettings` → **Experimental** → **Custom Plugin Repositories**.
2. Paste this URL into an empty row and click **+**:

   ```
   https://raw.githubusercontent.com/darkendvoid/DalamudPlugins/main/repo.json
   ```

3. Make sure its **Enabled** box is ticked, then click **Save and Close**.
4. Open `/xlplugins`, search for **Battle Stats** and click **Install**.
5. Open it with `/bstats`.

Updates arrive through `/xlplugins` like any other plugin. Releases and changelogs:
[github.com/darkendvoid/battle-stats/releases](https://github.com/darkendvoid/battle-stats/releases).

## Requirements

None.

## Windows

**Main window** (`/bstats`): a header with the fight's state (green during a fight, grey otherwise), the fight time
and how many are in the party, then tabs:

- **Party**: every member in one table: job, name, DPS, HPS (healers), damage, share of the party's damage, healed and
  taken, with **Reset** in the pane's header.
- **Settings**: the options below, each with a (?) explaining it. The plugin installer's Settings button and
  `/bstats config` open this tab.
- **About**: what it does, how it counts, and the commands.

The title bar's minimize button swaps it for the meter. Open, closed or minimized, it comes back the way it was left
when the plugin loads.

**Meter** (the mini window): what the main window minimizes to, 300 pixels wide: the fight's state and time, then each
member with DPS (and HPS for healers) on the first line and Dmg / Healed / Taken underneath, and **Reset**. Its restore
button, `/bstats` and the plugin installer's Open and Settings buttons bring the full window back. Its close button
closes it without bringing the main window back. Settings → *Mini window* hides it outside fights, locks it or hides its
title bar. Its background matches the other windows; Dalamud's window menu (the title bar's menu button) changes its
opacity, as in Automator and Ocean Fisher.

Updating from 1.0: the old small stats window is now the meter, so if it was showing, Battle Stats loads minimized.
The meter starts at the upper right of the screen once; drag it back to where you had it.

## How it reads the battle log

The plugin hooks the two game functions the battle log text is written from, not the chat text itself, so it
works in any client language and whatever your chat filters hide:

- `ActionEffectHandler.Receive`: every action and auto-attack result. Damage, blocked and parried damage
  count as damage. Heals count as healing.
- `PacketDispatcher.HandleActorControlPacket` (category 23): DoT and HoT ticks. If a tick arrives without a
  source, the source is taken from the matching status on the target.

Damage and healing by pets and summons (fairy, carbuncle, Bahamut, turrets, Living Shadow, Bunshin, ...)
count toward their owner. Healing is the amount the battle log shows, overheal included.

A fight starts on the first damage dealt or taken by the party, or when anyone in the party enters combat.
It ends 3 s after nobody is in combat any more. DPS and HPS are divided by the fight length (up to the last
hit once the fight is over). By default the numbers reset when the next fight starts. The last fight stays on
screen until then.

It tracks everyone in the on-screen party list, including Trust and Duty Support NPCs. Solo, that's just you.
Alliance members aren't included.

## Commands

| Command | What it does |
| --- | --- |
| `/bstats` | open or close the main window (brings it back if minimized) |
| `/bstats reset` | clear the numbers |
| `/bstats config` | open the Settings tab |
| `/bstats help` | list the commands (an unknown option says so and lists them too) |

## Settings

| Group | Option | What it does |
| --- | --- | --- |
| Fights | Reset at the start of each fight | clears the numbers when the next fight starts (on by default); off, they add up until Reset |
| Fights | Reset when a duty starts | clears the numbers when the duty commences (on by default) |
| Mini window | Hide when not in a fight | the meter shows only during a fight |
| Mini window | Lock position | stops the meter from being dragged |
| Mini window | Show title bar | the meter's title bar with its restore and close buttons |

## Layout

| Path | What's in it |
| --- | --- |
| `Plugin.cs` | services, commands, and opening, minimizing and restoring the windows |
| `Configuration.cs` | the saved settings and the update from 1.0 |
| `BattleLogHooks.cs` | the two game hooks the battle log is read from |
| `CombatTracker.cs` | fights, party members and their numbers |
| `Core/` | the state enums the shared widgets use |
| `UI/` | the shared look: `Theme`, `Layout`, `Widgets` (identical in every plugin) |
| `Windows/` | the main window, the meter and the Party, Settings and About tabs |

## Build as a dev plugin

```sh
cd BattleStats && dotnet build -c Release
```

In game, open `/xlsettings` → Experimental → Dev Plugin Locations and add
the full path to `BattleStats\dist\BattleStats.dll` (under Wine or Proton, `Z:` plus the Linux path), save, then enable
"Battle Stats" under Dev Tools → Installed Dev Plugins in `/xlplugins`.

## License

AGPL-3.0-or-later. See `LICENSE`.
