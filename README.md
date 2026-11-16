# Battle Stats

Dalamud plugin (API 15) that tracks your party in real time and shows it in a small window. Under each
party member it shows:

| Stat | Who |
| --- | --- |
| DPS (damage per second) | everyone |
| HPS (healing per second) | healers only (CNJ, WHM, SCH, AST, SGE) |
| Dmg (total damage done) | everyone |
| Healed (total healing done) | everyone |
| Taken (total damage taken) | everyone |

The job tag next to each name is coloured by role (tank blue, healer green, DPS red).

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

## Commands and settings

- `/bstats`: toggle the window. `/bstats reset`: clear the numbers. `/bstats config`: settings.
- The window header has the fight timer, a reset button and a settings button.
- Settings: reset at the start of each fight, reset when a duty starts (on by default), hide when not in a fight, lock the window, show the title bar,
  background opacity.

## Install

Add the custom plugin repository
`https://git.lab.coylebox.net/acoyle/ffxiv-plugins/raw/branch/main/pluginmaster.json`
in `/xlsettings` → Experimental → Custom Plugin Repositories, then install Battle Stats from `/xlplugins`.
Releases are published with `publish.py` in the [ffxiv-plugins](https://git.lab.coylebox.net/acoyle/ffxiv-plugins) repo.

## Build as a dev plugin

```sh
dotnet build -c Release
```

In game, open `/xlsettings` → Experimental → Dev Plugin Locations and add
`Z:\home\acoyle\Apps\FFXIV\battle-stats\BattleStats\dist\BattleStats.dll`, save, then enable
"Battle Stats" under Dev Tools → Installed Dev Plugins in `/xlplugins`.
