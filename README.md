# GTFO Level Editor
## Introduction
This is an unofficial community-made tool designed to simplify the creation and editing of custom GTFO rundowns through a detailed GUI without sacrificing on the customisation options that are available through Datablock development.

Creating custom levels for GTFO is a notoriously complex process, requiring a deep understanding of the game's internal structures, and presents an extremely steep learning curve. This tool aims to make the entire process more user-friendly by abstracting away many of these complexities, expanding the world of GTFO rundown development to users without computer science degrees.

This application integrates Tgb03's LGTunerAdvanced mod to allow highly specific customisation of level layouts that is simply impossible to accomplish through raw Datablocks.

## Features
### Highly Customisable Level Layouts
Place any vanilla geomorph inside the level layout view and expand rooms to build your level's layout. 
* Modify where your zones are, what tiles they are made of, and what they contain
* Configure alarms for your security doors
* Create custom events to be executed by certain triggers

All sectors are displayed within a single layout, eliminating the mental gymnastics of visualising three separate layouts merged together.

![LevelLayoutView.png](GTFO_GUIEditor/Assets/ReadmeImages/LevelLayoutView.png)

<small>*(note: the meshes in the view are pre-generated and will not accurately show the markers your expedition will generate. They are instead intended as a guide for which rooms are being generated)*</small>

### Edit Your Rundown
Configure the rundown menu directly through the editor, allowing you to change the colours and positions of your expeditions in GTFO's rundown UI

![RundownView.png](GTFO_GUIEditor/Assets/ReadmeImages/RundownView.png)

### Detailed Tooltips
New to GTFO modding? Almost every field inside the editor can be hovered over to show exactly what the field does. No more having to search the incomplete wiki or consult the discord for answers.

### Configure Data
Detailed configuration options for alarms, consumables, lighting, and fog. This merges the absurdly complex datablock spaghetti into single, more palatable input pages for each data type.

![AlarmsView.png](GTFO_GUIEditor/Assets/ReadmeImages/AlarmsView.png)

### Saving and Loading
Save your rundowns as a custom `.rundown` file to allow for easy transfer, and then export your rundowns directly to datablocks all through the editor

Easily modify and test your rundowns by quick-exporting your datablocks directly into your game's modded directory - no extra hassle than datablock development

### In-App Guide
Detailed guides built into the application's `Home` tab to help you navigate and understand the various features and functions of the app. Includes full explanations of terminology for new users, as well as common pitfalls and troubleshooting tips.

Note that the app does assume that you are at least familiar with the base game's mechanics and enemies, and will contain spoilers for the game's bosses and unique tiles.

### Modded Support
Built-in support for extension mods, such as LGTunerAdvanced (native), AdvancedWardenObjective, AdditionalRundownAdvancements, and more.

![ObjectsPanelView.png](GTFO_GUIEditor/Assets/ReadmeImages/ObjectsPanelView.png)

## Installation Guide
**Note: This application is only available for Windows operating systems.**
1. Select the latest release version from https://github.com/Boston54/gtfo-gui-editor
2. Choose your installation type and download the associated file:
   
   * **GTFOLevelEditor-win-Setup.exe**
   
     This is the installer for the application, and the recommended choice. This will install the editor as a Windows application, which includes automated updates and the ability to open .rundown files by double-clicking on them.
   
     After downloading the file, run the installer. Windows will likely give a warning when running it. Continue with the installation by clicking `More Info` and then `Run Anyway`.

     With this version, the application can be run by searching for `GTFO Level Editor` in the Windows Start menu, or by clicking on an existing .rundown file and selecting `GTFO Level Editor` as the application to open it with.
   * **GTFOLevelEditor-win-Portable.zip**

     This is a portable version of the application that can be extracted and run without using an installer. The application itself can still be used in its entirety, but some companion features will not be available.

     With this version, the application can be run via the `GTFO Level Editor.exe` file in the extracted folder.

## Planned Updates
We have no estimated timeline for when these features will become available, but we have plans to add the following:
* Modifying Vanilla Enemies
* Modifying Vanilla Weapons
* Fully Custom Enemies
* Fully Custom Weapons
* Importing Custom Geomorphs

## Disclaimer
The GTFO Level Editor is an unofficial community-made tool and is not affiliated with, endorsed by or supported by 10 Chambers.