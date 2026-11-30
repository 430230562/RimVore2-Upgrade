# RimVore-2 Upgrade (Core)

## What this core does

When a predator **successfully finishes a fatal vore goal** (anything with `IsLethal == true`), **except Reform**:

| Prey type | Upgrade points | Potential |
|-----------|----------------|-----------|
| Animal / Mechanoid / Entity / other non-humanoid | `BodySize × upgradePointMultiplier` | 0 |
| Humanoid (`RaceProps.Humanlike` or listed extra race) | `BodySize × upgradePointMultiplier × humanoidMultiplier` | `potentialMultiplier` |

Defaults: upgradePointMultiplier=1, humanoidMultiplier=3, potentialMultiplier=1  
All three are adjustable with **sliders** in Mod Settings.

Extra humanoid races: comma-separated `ThingDef` defNames in settings (you fill this list).

## Hook

Harmony postfix on `RimVore2.VoreGoalDef.IncrementRecords`  
(called from `PostVoreUtility.ResolveVore` when a vore path fully completes)

## Build

1. Install .NET SDK 6+ (targets net48).
2. Set environment variables or edit the `.csproj` HintPaths:
   - `RimWorldManaged` → RimWorld `RimWorldWin64_Data/Managed`
   - `RimWorldMods` → your Mods folder (needs Harmony + RimVore-2 assemblies)
3. `dotnet build Source/RimVore2Upgrade/RimVore2Upgrade.csproj`
4. Copy `RimVore2Upgrade.dll` into `1.5/Assemblies/` and `1.6/Assemblies/` as needed.

## Data storage

`UpgradeGameComponent` (GameComponent) holds per-pawn `upgradePoints` and `potential` keyed by `thingIDNumber`.

## Next steps (not in this core)

- Spend upgrade points (abilities, stats, body growth, etc.)
- UI to inspect points on a pawn
- Potential-related progression trees

## UI (v0.2)

- **Pawn Vore inspect tab (RV2 Tabs_PawnVore): shows Upgrade / Potential at the top.
- **Inspect pane** (selected pawn): shows the same line only when the pawn has >0 points.
