# Welcome
Welcome to the **GTFO GUI Level Editor**, developed for building custom rundowns and level layouts.

This page serves as a user documentation guide. Assistance for how to use the app, as well as general tips for rundown creation, can be found through this tab.

**Shortcuts & Navigation**

| Shortcut | Action | Description |
| --- | --- | --- |
| `Ctrl+N` | New Rundown | Creates a fresh rundown project. |
| `Ctrl+S` | Save Rundown | Saves the current rundown project to disk. |
| `Ctrl+O` | Open Rundown | Opens an existing `.rundown` project file. |
| `Ctrl+E` | Quick Export | Exports all datablocks directly to the last export directory. |
| `Ctrl+I` | Import Rundown | Imports a rundown from datablocks. |

The label of almost every field in the editor can be hovered to show a short description of what the field does, and when relevant, also states common default values.

# Level Layout
## Introduction
The left side of the UI is where the user can manage the level layout of their rundown.
This section is divided into four sections:

**Level** is the bar at the top that can be used to switch between different expeditions, and edit settings such as the level's Elevator Geo, Tileset, and Fog settings.

**Dimension** is the second bar from the top, which allows the user to switch between different dimensions, and change the starting geo for each dimension.

**Sectors** is the third bar from the top, which allows the user to edit many different settings for each sector. Most importantly, this is where users edit **the objective**. This is also where users can choose the location of `Bulkhead Keys`.

**Level Layout** takes up the bulk of the left side of the view, and is where users can edit their level's layout, place alarms, spawn enemies, add resources, and much more. Each dimension has its own layout.

`Note for experienced datablock developers: In this editor, sectors are no longer treated as separate level layouts, and all sectors are instead edited alongside each other in a single view.`

## Glossary

| Term | Description |
| --- | --- |
| Datablocks | Datablocks are `json` files used by the game to define almost everything. Entire rundowns are defined purely through extremely complicated datablocks. The purpose of this editor is to generate these datablocks automatically to alleviate the massive learning curve that comes with rundown development for this game.|
| Geomorph | Geomorphs, also known as geos or tiles, are the preset area layouts that the game uses. Most geomorphs are limited to one space in the level layout grid, although some geos can be 1x2 or 2x2. |
| Tileset | Tilesets define a collection of geomorphs that are available for use in a level. The game is split into three tilesets: Mining, Tech, and Service. Each of these have sub-categories, although geos from any subcategory can be used when the parent tileset is selected. |
| Dimensions | A level can consist of multiple dimensions. These effectively act as their own level layouts that players can be transported to/from via `Warp Events`. |
| Snatcher Boxes | The most common use for additional dimensions in an expedition is Snatcher Boxes. These are boxes that are generated as a separate dimension, where players get transported to when taken by a Snatcher. Without Snatcher Boxes being added to an expedition, snatchers do not work as intended. |
| Markers | Geomorphs define the overall layout and shape of a tile, while markers fill in the blanks. Bridges, objects, boxes, terminals, etc, are all placed via Markers. In some tiles, markers can completely change the flow of a tile. These are randomly generated based on the Marker seed offset. |
| Plugs | Plugs define the asset that is placed at the edge of a geomorph to connect with other geomorphs. These can include simple doors with surrounding structure, staircases between altitudes, and open room dividers with no doors. |
| Boss Aligns | Some geomorphs contain a Boss Align point which defines static points where 'boss' enemeis (such as Tanks or Mothers) will spawn if they are spawned in this tile.|
| Weighted Probability | Weighted probability used to determine the probability of something happening relative to other options. For example, if you have two options, one with a 2 weight and one with a 5 weight, then option one has probability 2/7, and option two has probability 5/7. The probability of each option is calculated as the weight of the given option divided by the sum of all weights. |
| Placement Weights | #TODO |
| Big Pickups | Big Pickups is the name given to the items that players pick up with both hands. This includes Power Cells, Fog Turbines, Data Spheres, etc.|

## Tiles, Rooms & Zones
The connectors at the edge of a geomorph can be clicked by the user to create a new tile for the expedition. This prompts the user to select a geomorph to place, alongside a rotation and altitude.

Most geomorphs are divided into many rooms. When a geomorph is first placed, only the first room is generated. The user can click on the other doors in the room to expand the tile into additional rooms. The in-game name of this room (Room A, B, etc) is determined by the order that these rooms are generated in - the first room in a zone is always A, and the second room that gets expanded to will always be B, etc.

When expanding any door, the user will be prompted to select a door type to use. It is important to note that a regular Room door is not guaranteed to actually spawn a door when connecting two rooms, and may instead opt to use an open room divider between them.
When expanding with any type of security door (Security, Main, Secondary, or Overload door), the other side of the door is now a new zone. A tile is able to have a security door anywhere inside it, and all paths around the door will be automatically blocked off. When expanding rooms, the new room will inherit the same zone as the room being expanded from.

Clicking on any room in a tile will open the settings config for that room. From here, you can swap tabs to edit the Room, Zone, or Geomorph.

The **Room Config** allows users to view basic information about the room, as well as delete it. Note that if a room, tile, or zone is no longer accessible after this tile is deleted, it will also be deleted.

The **Zone Config** allows users to edit a lot of information about what will spawn in this zone, and how the zone should look. This includes the zone lighting, resource kits, HSUs and other clusters, big pickups such as Fog Turbines and Cells, Terminals, Disinfect Stations, DCs (Door Controllers), and more.

The **Geomorph Config** allows users to view the actual geomorph being used, and change its altitude. The geomorph cannot be modified without deleting and re-placing it.

## Sectors & Settings
Each sector has its own settings, which can be accessed by clicking on the sector in the `Sector` bar above the level layout

To make a sector locked via a DC, a DC must be placed in the zone where the sector builds from.
This can be achieved by accessing the Zone Config by clicking on any room in the zone and swapping to the Zone tab, and checking the `Zone Contains DC` box. Note that DCs can only open sectors or Main doors that expand from the same room as them.

To place bulkhead keys, candidate zones for each key can be created by opening the Sector Config by clicking on the sector above the level layout view.

# Objectives
Objectives are per-sector components that define what the players must do to beat each sector in an expedition.

TODO

# Alarms & Enemy Waves
## Alarms & Scans
Alarms and scans can be attached to any type of security door to require the players to complete scan(s) before unlocking the door. They are both implemented through the Alarms tab, and are differentiated by the `Spawns Enemies` checkbox.

After an alarm has been implemented, users can apply this alarm to a security door by clicking on it and setting the `Alarm` dropdown value in the Door settings popup.

To create an alarm, the Alarms tab can be opened and a new alarm can be created by clicking the `+ Create New Alarm` button. This opens three options:

**Create a new fresh (blank) alarm** which creates a new alarm with some preset default values

**Use an existing alarm as a template** which allows users to duplicate an existing alarm

**Import an alarm from vanilla** allows you to select any alarm from any level in the vanilla game to import. Note: this list includes alarms that both do and do not spawn enemies, meaning a lot of them are just enemyless team scans.

The number and frequency of enemy spawns can be configured through the `Population Points & Ramp` section.

Some common types of alarms can be created by setting the configs as follows:

| Alarm Type | Settings |
| --- | --- |
| Surge | `Points Per Wave (Start)` and `Points Per Wave (End)` set to a very high value (10000+), and `Population Ramp Over Time (s)` set to 0. |
| Diminished | `Points Per Wave (Start)` and `Points Per Wave (End)` set to a lower-than-normal value (~15/20) |
| Error | Check the `Is Error` box in the General settings |
| Ramping Error | In addition to a standard Error, you need `Points Per Wave (Start)` and `Points Per Wave (End)` set to a very high value (10000+), and `Population Ramp Over Time (s)` set to a high value. Higher ramp time values will cause slower ramping; the R2E1 error alarm uses 1800s. |
| Single-Enemy or Few-Enemy | `Population Points Total` set to a low non-negative, non-zero value. As the number gets higher, more enemies will be spawned (based on the cost of the enemy) |

`Tip: You can see the meaning of every field by hovering the label.`

## Enemy Waves
In addition to alarms, enemies can be spawned manually through events.

**Objective-based Enemy Waves**

Objective-based enemy waves can be configured through the objective section of the Sector tab (accessible through the sector buttons in the level layout).
The following lists can be configured to spawn enemies at certain objective stages:
* `WavesOnElevatorLand` - When the elevator lands; commonly used for level-wide error alarms.
* `WavesOnGotoWin` - When the 'goto win' phase begins; commonly used for extraction alarms.
* `WavesOnActivate` - When the objective is activated (such as a neonate HSU being activated)

**Event-Based Enemy Waves**

All events can be made to spawn enemies through the `SpawnEnemyWaves` or the `SpawnEnemyOnPoint` event types.
* `SpawnEnemyWaves` - allows users to define an enemy wave to spawn. For help with the different settings this allows, you can either hover the label for a short explanation, or view the `Alarms & Scans` tab.
* `SpawnEnemyOnPoint` - allows users to spawn an enemy at a specific point in a geomorph, based on a `WorldEventObjectFilter` baked into the geomorph. When the 'count' value is used, all of the enemies on top of one another. This is generally used to spawn Flyers. Due to requiring a `WorldEventObjectFilter` value, it is recommended to only use this if you know what you're doing.

## Blood Doors
TODO

# Resources & Items
## Resource Packs
Resource packs can be distributed throughout a zone using the Zone Config panel. This can be accessed by clicking on any room in a zone and then swapping to the 'Zone' tab. From here, it can be found under the 'Resource Kit Uses' section.

The first row of the matrix is the number of each resource kit type - Medikit, Ammo, Tool, and Disinfect Packs. The values that you input in this row are the number of uses that will be placed in the zone (i.e., 4 means there will be 4 uses, or 80% total).

The next three rows of the matrix are the weighted placements for the start, middle, and end of the zone, which determine where in the zone you would like the resources to spawn. Leaving them all at 0 means random placement.

## Consumables
Consumables can be added to a level through the Zone Config panel. This can be accessed by clicking on any room in a zone and then swapping to the 'Zone' tab, where the user can select the consumable distribution config that they would like for this zone.

The consumable distribution configs themselves are defined through the Consumables tab, where configs can be created to define settings such as how many consumable items to place, and the weighted probabilities for each item to be selected.

## Big Pickup Items
Big pickup items (Cells, Turbines, etc) can be added to a zone through the Zone Config panel. This can be accessed by clicking on any room in a zone and then swapping to the 'Zone' tab, where the user can add values to the Big Pickup Distribution list to place.

It is important to note that items that are placed this way are *not* objective items. For example, a Neonate HSU placed through this field will not automatically work for completing an `ActivateSmallHSU` objective.

## Artifacts
Artifacts can be configured through multiple different fields across the editor.

The Level Config dialog (accessible via the Level bar at the top of the level view) can be used to set the number of artifacts per segment and sector, as well as the chances of artifacts spawning inside boxes.

The sectors dialog (accessible via the Sectors bar at the top of the level view) can be used to set a multiplier for the number of artifacts to be spawned in this sector. By setting this to 0, no artifacts will be spawned in this sector regardless of what the value is for the level's artifact information, which allows users to spawn artifacts in specific sectors but not others.

# Environment
## Lighting
TODO

## Fog
TODO

# Dimensions
## Dimensions
TODO

## Snatcher Boxes
Snatcher boxes are a special type of dimension that snatchers teleport players to when they 'snatch' them. Without snatcher boxes being added to an expedition, snatchers will not work as intended.

Adding snatcher boxes to an expedition can be done through the Level Config dialog (accessible via the Level bar at the top of the level view), via the `Snatcher Boxes` field.

## Outdoor Dimensions
TODO

# Events
## Introduction
Events are usable to trigger various actions in the game, and can be configured to be triggered by a wide range of conditions.

Events are defined by many fields, including the type of event (what should happen), a delay before the event will be executed after the condition is triggered, the Dimension/Layer/Zone for the event to occur in, etc.

Users can also define Warden Intel for an event, which defines on-screen text to show to players when the event is triggered.

More config options will be displayed based on the event type that is selected.

The most commonly used events are door events and objective events.

## Door Events
Events can be added to any type of Security door to configure what events should be executed when various triggers are met. They can be added by clicking on the security door to access the Door Settings, and scrolling down to the Door Events section.

Note that not all of the door settings are actually intended for use with the door, but rather for use with the zone that the door belongs to.
For example, Events On Portal Warp is intended for use with the zone that contains a Portal tile.

The following are all triggers in the door settings:
* **Events On Portal Warp** - Events to trigger when a portal scan is completed inside this zone, for use with the R6B1/R6D1 portal geomorph.
* **Events On Approach Door** - Events to trigger when a player gets close to the door. Commonly used for dialogue or ambush enemy spawns.
* **Events On Unlock Door** - Events to trigger when the door is unlocked. There are many ways that a door can be unlocked.
* **Events On Open Door** - Events to trigger when the door is opened.
* **Events On Door Scan Start** - Events to trigger when the alarm on this door is started.
* **Events On Door Scan Done** - Events to trigger when the alarm on this door is completed.
* **Events On Boss Death** - Events to trigger when an enemy considered to be a 'boss' dies. In vanilla, this is limited for use with the R6D1 Kraken, making it unusable for anything else.
* **Events On Trigger** - Events to trigger when a player approaches an object using triggers that are pre-defined in the prefabs. If you are looking to use triggers for events, AdvancedWardenObjective can be enabled in the Modded tab to allow users to place triggers anywhere in an expedition.

## Objective Events
Objective events can be added to a sector to define events to execute on objective-based triggers. These are configurable through the Sector settings by clicking on the sector at the top of the Level Layout view.

Note that all of the event triggers also have a separate section for users to define waves to be started on the trigger. This is equivalent to using a SpawnEnemyWave event type.

The following event triggers are available for use in all sectors:
* **Waves On Activate** - Events to trigger when the objective is 'activated'. This means different things based on the objective type.
* **Waves On Goto Win** - Events to trigger as soon as the 'goto win' phase begins, which is after all objectives have been completed in this sector.

The following event trigger is available for use only in the Main sector:
* **Events On Elevator Land** - Events to trigger as soon as the players are ejected from the elevator at the start of the expedition.

## AWO
AdvancedWardenObjective can be enabled in the Modded tab to add a LOT more event types to the list of available events.

AWO also adds the ability to drag and drop triggers into the level layout view, which allow users to add events that will trigger on collision, interaction, or when looked at.

When AWO is enabled, it adds a sidebar to the level layout view that can be expanded to view the different shapes of event triggers. After dragging-and-dropping an event trigger into the level, it can be clicked on to configure.

`Tip: You can see the meaning of every field by hovering the label.`

# Sounds
TODO

# Exporting & Testing
TODO

## Datablocks & Configs
TODO

## How to Test Your Rundown
TODO

## Publishing a Rundown
TODO

## Common Issues
TODO
mention snatcher boxes here

# Importing
Rundowns can be imported directly into the editor via the `File -> Import` option, or by pressing `CTRL+I`.

It is important to note that due to how the editor works, a rundown that has levels that were not made using LGTunerAdvanced for the level layout, are not possible to fully import into the editor.
When importing a level without a config, users will be presented with an error dialog telling them which Levels could not be loaded.

The import dialog expects the folder that your datablocks are in, with a subfolder called `Custom` for your mod configs.
```
My Rundown
|- GameData_ChainedPuzzleDataBlock_bin.json
|- GameData_ChainedPuzzleTypeDataBlock_bin.json
|- GameData_ComplexResourceSetDataBlock_bin.json
|- ...
|- Custom
  |- LGTunerAdvanced
    |- <LGTA config files>
  |- <other mod config folder name>
    |- ...
  |- ...
```


TODO THESE LIKELY NEED CHANGING:


The following datablocks are fully compatible with the import system:
* `ChainedPuzzleDataBlock`
* `ConsumableDistributionDataBlock`
* `DimensionDataBlock`
* `EnemyGroupDataBlock`
* `ExpeditionBalanceDataBlock`
* `FogSettingsDataBlock`
* `LightSettingsDataBlock`
* `RundownDataBlock`
* `SurvivalWavePopulationDataBlock`
* `SurvivalWaveSettingsDataBlock`
* `TextDataBlock`
* `WardenObjectiveDataBlock`

The following files have caveats with their importing behavior:
* `LevelLayoutDataBlock`
  * As mentioned, the level layouts the editor uses rely entirely on LGTunerAdvanced config files. While this datablock *is* still needed for a rundown, it also needs these configs.

The following files will be *exported* by the program, but will have no impact when imported.
* `ChainedPuzzleTypeDataBlock`
* `ComplexResourceSetDataBlock`
  * These are generated automatically by the export system for each level based on which tiles the user places, meaning that importing them has no effect.
* `EnemyDataBlock`
* `GameSetupDataBlock`

# Credits
**This App Was Created By:**

**Boston54** - Application Developer

**Tgb03** - Plugin Developer (LGTunerAdvanced) and Game Data Extraction

**MasterBuilderMAC** - Application Developer

---

**Special Thanks To:**

Ribbit

GhostlyMire

---

```
This application is licensed under the Creative Commons Attribution-NonCommercial-ShareAlike 4.0 International (CC BY-NC-SA 4.0) license.

You are free to share and adapt this work, provided that appropriate credit is given, it is not used for commercial purposes, and any derivative works are distributed under the same license.

Full license: https://creativecommons.org/licenses/by-nc-sa/4.0/
```