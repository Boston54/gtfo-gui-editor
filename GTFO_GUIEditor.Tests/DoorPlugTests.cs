using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using GTFO_GUIEditor.Models;
using GTFO_GUIEditor.Services;
using GTFO_GUIEditor.ViewModels;
using Xunit;

namespace GTFO_GUIEditor.Tests;

public class DoorPlugTests
{
    private static (LevelLayoutViewModel vm, PlacedDoorNode sourceDoor, PlacedDoorNode targetDoor) SetupTwoConnectedGeomorphs(DoorType doorType)
    {
        var vm = new LevelLayoutViewModel();
        const string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";

        vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);
        var spawnTile = vm.GridState.PlacedGeomorphs[0];

        // First expand with a room door so we have a non-spawn tile
        var door1 = spawnTile.Doors.First(d => d.Direction == "Forwards" && !d.IsConnected);
        var tile1 = vm.GridState.ExpandFromDoor(door1, elevatorPrefab, DoorType.RoomDoor);
        Assert.NotNull(tile1);

        // Now expand from tile1 to tile2 with the specified doorType
        var door2 = tile1.Doors.First(d => d.Direction == "Forwards" && !d.IsConnected);
        var tile2 = vm.GridState.ExpandFromDoor(door2, elevatorPrefab, doorType);
        Assert.NotNull(tile2);

        var sourceDoor = door2;
        var targetDoor = door2.ConnectedDoor;
        Assert.NotNull(targetDoor);

        return (vm, sourceDoor, targetDoor);
    }

    [Fact]
    public void PlugService_LoadsPlugsFromJson()
    {
        var plugs = PlugService.LoadPlugs();
        Assert.NotEmpty(plugs);

        // Check Mining, Tech, Gardens complexes
        Assert.Contains(plugs, p => p.Complex == "Mining");
        Assert.Contains(plugs, p => p.Complex == "Tech");
        Assert.Contains(plugs, p => p.Complex == "Gardens");

        // Verify known plug properties
        var destroyedPlug = plugs.FirstOrDefault(p => p.IsDestroyedGate);
        Assert.NotNull(destroyedPlug);

        var navmeshPlug = plugs.FirstOrDefault(p => p.HasNavmeshIssues);
        Assert.NotNull(navmeshPlug);
        Assert.Equal("Tech", navmeshPlug.Complex);

        var notedPlug = plugs.FirstOrDefault(p => p.HasNotes);
        Assert.NotNull(notedPlug);
        Assert.False(string.IsNullOrWhiteSpace(notedPlug.Notes));
    }

    [Fact]
    public void PlugOption_HelperProperties_ReflectVanillaAndOverrideState()
    {
        var vanilla = PlugService.CreateVanillaOption();
        Assert.True(vanilla.IsVanilla);
        Assert.Equal("Vanilla", vanilla.Complex);
        Assert.Equal(string.Empty, vanilla.PrefabName);
        Assert.Equal("Vanilla (Default)", vanilla.StatusSummary);
        Assert.Equal("Vanilla (Default)", vanilla.TypeSummary);

        var overridePlug = new PlugOption
        {
            Complex = "Mining",
            PrefabName = "env_plug_test_01",
            DisplayName = "env_plug_test_01",
            IsDestroyedGate = true,
            IsOpen = false,
            HasNavmeshIssues = true,
            Notes = "Test note"
        };
        Assert.False(overridePlug.IsVanilla);
        Assert.Equal("Destroyed Gate", overridePlug.StatusSummary);
        Assert.Equal("Override Prefab", overridePlug.TypeSummary);
        Assert.Contains("env_plug_test_01", overridePlug.OverrideStatusText);
        Assert.True(overridePlug.HasNotes);
        Assert.True(overridePlug.HasNavmeshIssues);
    }

    [Fact]
    public void ClickingRoomDoorBetweenGeomorphs_OpensPlugsOnly()
    {
        var (vm, door, _) = SetupTwoConnectedGeomorphs(DoorType.RoomDoor);

        vm.OnDoorClicked(door);

        Assert.True(vm.IsEditingDoor);
        Assert.Same(door, vm.EditingDoor);
        Assert.False(vm.IsEditingSecurityDoor);
        Assert.True(vm.IsEditingPlugSupportedDoor);
        Assert.False(vm.ShowEditDoorTabs);
        Assert.False(vm.ShowSecurityDoorOnly);
        Assert.True(vm.ShowPlugsOnly);
        Assert.Equal("Edit Room Door - Plugs", vm.EditingDoorTitle);
        Assert.Equal("Room Door", vm.EditingDoorTypeDisplayName);
    }

    [Fact]
    public void ClickingSecurityDoorBetweenGeomorphs_OpensBothSecurityDoorAndPlugsTabs()
    {
        var (vm, door, _) = SetupTwoConnectedGeomorphs(DoorType.SecurityDoor);

        vm.OnDoorClicked(door);

        Assert.True(vm.IsEditingDoor);
        Assert.Same(door, vm.EditingDoor);
        Assert.True(vm.IsEditingSecurityDoor);
        Assert.True(vm.IsEditingPlugSupportedDoor);
        Assert.True(vm.ShowEditDoorTabs);
        Assert.False(vm.ShowSecurityDoorOnly);
        Assert.False(vm.ShowPlugsOnly);
        Assert.Equal("Edit Door - Security Door", vm.EditingDoorTitle);
    }

    [Fact]
    public void ClickingInternalSecurityDoor_ShowsSecurityDoorOnly()
    {
        var vm = new LevelLayoutViewModel();
        const string prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_64x64_mining_dig_site_AS_01.prefab";
        vm.GridState.InitializeStartingTile(prefab, 0, 0);
        var spawnTile = vm.GridState.PlacedGeomorphs[0];

        // Expand an internal room with security door if not from elevator
        // Since spawn tile cannot expand security door, let's create a non-spawn tile first
        var extDoor = spawnTile.Doors.First(d => !d.IsInternal && !d.IsConnected);
        var tile2 = vm.GridState.ExpandFromDoor(extDoor, prefab, DoorType.RoomDoor);
        Assert.NotNull(tile2);

        var internalDoor = tile2.Doors.First(d => d.IsInternal && !d.IsConnected);
        vm.OpenRoomExpansionDialog(internalDoor);
        vm.SelectedRoomExpansionDoorType = DoorType.SecurityDoor;
        Assert.True(vm.ConfirmRoomExpansion());

        vm.OnDoorClicked(internalDoor);
        Assert.True(vm.IsEditingDoor);
        Assert.True(vm.IsEditingSecurityDoor);
        Assert.False(vm.IsEditingPlugSupportedDoor);
        Assert.False(vm.ShowEditDoorTabs);
        Assert.True(vm.ShowSecurityDoorOnly);
        Assert.False(vm.ShowPlugsOnly);
    }

    [Fact]
    public void SelectingPlugOption_UpdatesEditingDoorAndSynchronizesConnectedDoor()
    {
        var (vm, sourceDoor, targetDoor) = SetupTwoConnectedGeomorphs(DoorType.RoomDoor);

        vm.OpenEditDoorDialog(sourceDoor);

        // Initially vanilla (null / empty)
        Assert.True(vm.IsVanillaPlugSelected);
        Assert.Null(sourceDoor.PlugPrefab);
        Assert.Null(targetDoor.PlugPrefab);

        // Select a mining plug
        var miningPlug = vm.FilteredMiningPlugs.First();
        vm.SelectedPlugOption = miningPlug;

        Assert.False(vm.IsVanillaPlugSelected);
        Assert.Equal(miningPlug.PrefabName, sourceDoor.PlugPrefab);
        Assert.Equal(miningPlug.PrefabName, targetDoor.PlugPrefab);

        // Reset to vanilla
        vm.SelectVanillaPlug();
        Assert.True(vm.IsVanillaPlugSelected);
        Assert.Null(sourceDoor.PlugPrefab);
        Assert.Null(targetDoor.PlugPrefab);
    }

    [Fact]
    public void FilterPlugs_FiltersBySearchTextAcrossComplexes()
    {
        var (vm, sourceDoor, _) = SetupTwoConnectedGeomorphs(DoorType.RoomDoor);
        vm.OpenEditDoorDialog(sourceDoor);

        int initialMiningCount = vm.FilteredMiningPlugs.Count;
        Assert.True(initialMiningCount > 0);

        vm.PlugSearchText = "gate";
        Assert.True(vm.FilteredMiningPlugs.Count > 0);
        Assert.True(vm.FilteredMiningPlugs.Count < initialMiningCount);
        Assert.All(vm.FilteredMiningPlugs, p => Assert.Contains("gate", p.DisplayName, System.StringComparison.OrdinalIgnoreCase));

        // Clear filter
        vm.PlugSearchText = string.Empty;
        Assert.Equal(initialMiningCount, vm.FilteredMiningPlugs.Count);
    }

    [Fact]
    public void ProjectSaveAndLoad_PreservesDoorPlugOverrides()
    {
        var (vm, sourceDoor, targetDoor) = SetupTwoConnectedGeomorphs(DoorType.SecurityDoor);

        vm.OpenEditDoorDialog(sourceDoor);
        var plug = vm.FilteredTechPlugs.First();
        vm.SelectedPlugOption = plug;
        vm.CloseEditDoorDialog();

        // Export state
        var exportedData = vm.GridState.ExportStateData();
        var doorData = exportedData.PlacedDoors.FirstOrDefault(d => d.Id == sourceDoor.Id);
        Assert.NotNull(doorData);
        Assert.Equal(plug.PrefabName, doorData.PlugPrefab);

        // Import into fresh GridState
        var newGridState = new LevelLayoutGridState();
        newGridState.ImportStateData(exportedData);

        var loadedSourceDoor = newGridState.PlacedDoors.FirstOrDefault(d => d.Id == sourceDoor.Id);
        var loadedTargetDoor = newGridState.PlacedDoors.FirstOrDefault(d => d.Id == targetDoor.Id);

        Assert.NotNull(loadedSourceDoor);
        Assert.NotNull(loadedTargetDoor);
        Assert.Equal(plug.PrefabName, loadedSourceDoor.PlugPrefab);
        Assert.Equal(plug.PrefabName, loadedTargetDoor.PlugPrefab);
    }

    [Fact]
    public void SwapTabsAndSelectOption_MaintainsProperSelectionWithoutNullWipeout()
    {
        var (vm, sourceDoor, targetDoor) = SetupTwoConnectedGeomorphs(DoorType.RoomDoor);
        vm.OpenEditDoorDialog(sourceDoor);

        // Select a Mining plug first
        var miningPlug = vm.FilteredMiningPlugs.First();
        vm.SelectedPlugComplexTabIndex = 0;
        vm.SelectedPlugOption = miningPlug;

        Assert.Equal(miningPlug.PrefabName, sourceDoor.PlugPrefab);
        Assert.Equal(miningPlug, vm.SelectedPlugOption);
        Assert.Equal(miningPlug, vm.SelectedPlugOptionPreview);

        // Swap to Tech tab (Tab index 1)
        vm.SelectedPlugComplexTabIndex = 1;

        // When switching tabs or when an inactive list evaluates SelectedItem, a null update might occur
        vm.SelectedPlugOption = null;

        // Verify the selection was NOT wiped out by null
        Assert.Equal(miningPlug.PrefabName, sourceDoor.PlugPrefab);
        Assert.Equal(miningPlug, vm.SelectedPlugOption);
        Assert.Equal(miningPlug, vm.SelectedPlugOptionPreview);

        // Now select a Tech plug
        var techPlug = vm.FilteredTechPlugs.First();
        vm.SelectedPlugOption = techPlug;

        // Verify it updates directly to the tech plug
        Assert.Equal(techPlug.PrefabName, sourceDoor.PlugPrefab);
        Assert.Equal(techPlug.PrefabName, targetDoor.PlugPrefab);
        Assert.Equal(techPlug, vm.SelectedPlugOption);
        Assert.Equal(techPlug, vm.SelectedPlugOptionPreview);

        // Swap to Gardens tab (Tab index 2) and simulate null from other ListBoxes
        vm.SelectedPlugComplexTabIndex = 2;
        vm.SelectedPlugOption = null;

        Assert.Equal(techPlug.PrefabName, sourceDoor.PlugPrefab);
        Assert.Equal(techPlug, vm.SelectedPlugOption);

        // Select a Gardens plug
        var gardensPlug = vm.FilteredGardensPlugs.First();
        vm.SelectedPlugOption = gardensPlug;

        Assert.Equal(gardensPlug.PrefabName, sourceDoor.PlugPrefab);
        Assert.Equal(gardensPlug.PrefabName, targetDoor.PlugPrefab);
        Assert.Equal(gardensPlug, vm.SelectedPlugOption);
        Assert.Equal(gardensPlug, vm.SelectedPlugOptionPreview);
    }

    [Fact]
    public void PlugService_PathAndResolveHelpers_WorkCorrectly()
    {
        // 1. GetPlugPath
        Assert.Equal(string.Empty, PlugService.GetPlugPath(null));
        Assert.Equal(string.Empty, PlugService.GetPlugPath(""));
        Assert.Equal(string.Empty, PlugService.GetPlugPath("Vanilla"));
        const string customPath = "Assets/AssetPrefabs/Complex/Mining/Plugs/custom_plug.prefab";
        Assert.Equal(customPath, PlugService.GetPlugPath(customPath));

        // 2. ResolvePlugPrefabName
        Assert.Null(PlugService.ResolvePlugPrefabName(null));
        Assert.Null(PlugService.ResolvePlugPrefabName(""));
        Assert.Null(PlugService.ResolvePlugPrefabName("Vanilla"));
        Assert.Equal("env_plug_8mheight_flat_mining_04", PlugService.ResolvePlugPrefabName("Assets/AssetPrefabs/Complex/Mining/Plugs/env_plug_8mheight_flat_mining_04.prefab"));
        Assert.Equal("env_plug_8mheight_flat_mining_04", PlugService.ResolvePlugPrefabName("env_plug_8mheight_flat_mining_04.PNG"));
        Assert.Equal("env_plug_8mheight_flat_mining_04", PlugService.ResolvePlugPrefabName("env_plug_8mheight_flat_mining_04"));

        // 3. GetPlugComplex
        Assert.Null(PlugService.GetPlugComplex(null));
        Assert.Null(PlugService.GetPlugComplex("Vanilla"));
        Assert.Equal("Mining", PlugService.GetPlugComplex("env_plug_8mheight_flat_mining_04"));
        Assert.Equal("Tech", PlugService.GetPlugComplex("env_plug_8mheight_flat_tech_01"));
        Assert.Equal("Gardens", PlugService.GetPlugComplex("env_plug_8mheight_flat_gardens_01"));
    }

    [Fact]
    public void Export_LgTuner_IncludesDoorPlugsInGeoOverrides()
    {
        var mainVm = new MainWindowViewModel();
        var level = new LevelLayoutBlock { Name = "Export Plug Level", PersistentId = 500, ComplexType = ComplexType.Mining };
        mainVm.LevelLayout.Levels.Add(level);

        const string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        level.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);
        var spawnTile = level.GridState.PlacedGeomorphs[0];

        // Expand tile1 at (0, 1)
        var door1 = spawnTile.Doors.First(d => d.Direction == "Forwards" && !d.IsConnected);
        var tile1 = level.GridState.ExpandFromDoor(door1, elevatorPrefab, DoorType.RoomDoor);
        Assert.NotNull(tile1);

        // Expand tile2 at (0, 2)
        var door2 = tile1.Doors.First(d => d.Direction == "Forwards" && !d.IsConnected);
        var tile2 = level.GridState.ExpandFromDoor(door2, elevatorPrefab, DoorType.SecurityDoor);
        Assert.NotNull(tile2);

        // Set a plug on the door between tile1 (North) and tile2 (South)
        const string testPlugPath = "Assets/AssetPrefabs/Complex/Mining/Plugs/env_plug_8mheight_flat_mining_04.prefab";
        door2.PlugPrefab = testPlugPath;
        if (door2.ConnectedDoor != null)
        {
            door2.ConnectedDoor.PlugPrefab = testPlugPath;
        }

        string tempDir = Path.Combine(Path.GetTempPath(), "GTFO_Export_Plug_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            var exportCtx = new ExportContext(mainVm, tempDir);
            var exporter = new LevelLayoutDataBlockExporter();
            exporter.Export(exportCtx);

            string levelGenPath = Path.Combine(exportCtx.LgTunerDirectory, "LevelGen_500.json");
            Assert.True(File.Exists(levelGenPath));

            string jsonContent = File.ReadAllText(levelGenPath);
            var parsed = JsonNode.Parse(jsonContent) as JsonObject;
            Assert.NotNull(parsed);

            var geoOverrides = parsed["GeoOverrides"] as JsonArray;
            Assert.NotNull(geoOverrides);

            // Find tile1 at (0, -1) -> Position { x: 0, z: 1 }
            var tile1Override = geoOverrides.OfType<JsonObject>().FirstOrDefault(g =>
                g["Position"]?["x"]?.GetValue<int>() == 0 &&
                g["Position"]?["z"]?.GetValue<int>() == 1);
            Assert.NotNull(tile1Override);
            Assert.Equal(testPlugPath, tile1Override["NorthPlug"]?.ToString());

            // Find tile2 at (0, -2) -> Position { x: 0, z: 2 }
            var tile2Override = geoOverrides.OfType<JsonObject>().FirstOrDefault(g =>
                g["Position"]?["x"]?.GetValue<int>() == 0 &&
                g["Position"]?["z"]?.GetValue<int>() == 2);
            Assert.NotNull(tile2Override);
            Assert.Equal(testPlugPath, tile2Override["SouthPlug"]?.ToString());
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    [Fact]
    public void Import_LgTuner_AppliesDoorPlugsFromGeoOverrides()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "GTFO_Import_Plug_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            const string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
            const string plugPrefabPath = "Assets/AssetPrefabs/Complex/Mining/Plugs/env_plug_8mheight_flat_mining_04.prefab";

            // 0. Create ComplexResourceSet DataBlock
            var crsBlock = new JsonObject
            {
                ["persistentID"] = 1,
                ["ComplexType"] = "Mining",
                ["ElevatorShafts_1x1"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["Prefab"] = elevatorPrefab
                    }
                }
            };
            var crsDataBlocks = new JsonObject
            {
                ["Blocks"] = new JsonArray { crsBlock }
            };
            File.WriteAllText(Path.Combine(tempDir, "GameData_ComplexResourceSetDataBlock_bin.json"), crsDataBlocks.ToJsonString());

            // 1. Create Rundown DataBlock
            var rundownBlock = new JsonObject
            {
                ["persistentID"] = 1,
                ["StoryTitle"] = "Test Rundown",
                ["TierA"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["LevelLayoutData"] = 600,
                        ["Descriptive"] = new JsonObject
                        {
                            ["Prefix"] = "A",
                            ["PublicName"] = "Expedition 1"
                        },
                        ["SecondaryLayerEnabled"] = false,
                        ["ThirdLayerEnabled"] = false,
                        ["MainLayerData"] = new JsonObject
                        {
                            ["BulkheadDoorControllerPlacements"] = new JsonArray(),
                            ["BulkheadKeyPlacements"] = new JsonArray(),
                            ["ArtifactData"] = new JsonObject()
                        }
                    }
                }
            };
            var rundownDataBlocks = new JsonObject
            {
                ["Blocks"] = new JsonArray { rundownBlock }
            };
            File.WriteAllText(Path.Combine(tempDir, "GameData_RundownDataBlock_bin.json"), rundownDataBlocks.ToJsonString());

            // 2. Create LevelLayout DataBlock
            var levelLayoutBlock = new JsonObject
            {
                ["name"] = "Unique Test Level 600",
                ["persistentID"] = 600,
                ["Zones"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["LocalIndex"] = "Zone_0",
                        ["ZoneAliasStart"] = 0
                    }
                }
            };
            var levelLayoutDataBlocks = new JsonObject
            {
                ["Blocks"] = new JsonArray { levelLayoutBlock }
            };
            File.WriteAllText(Path.Combine(tempDir, "GameData_LevelLayoutDataBlock_bin.json"), levelLayoutDataBlocks.ToJsonString());

            // 3. Create LGTuner LevelGen_600.json
            string lgTunerDir = Path.Combine(tempDir, "LGTuner");
            Directory.CreateDirectory(lgTunerDir);

            var levelGenObj = new JsonObject
            {
                ["LevelLayoutID"] = 600,
                ["GeoOverrides"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["Position"] = new JsonObject { ["x"] = 0, ["z"] = 1 },
                        ["Rotation"] = "Forwards",
                        ["Geomorph"] = elevatorPrefab,
                        ["Altitude"] = 0,
                        ["NorthPlug"] = plugPrefabPath
                    },
                    new JsonObject
                    {
                        ["Position"] = new JsonObject { ["x"] = 0, ["z"] = 2 },
                        ["Rotation"] = "Forwards",
                        ["Geomorph"] = elevatorPrefab,
                        ["Altitude"] = 0,
                        ["SouthPlug"] = plugPrefabPath
                    }
                },
                ["ZoneOverrides"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["AreaOverrides"] = new JsonArray
                        {
                            new JsonObject
                            {
                                ["PreviousCellPosition"] = new JsonObject { ["x"] = 0, ["z"] = 0 },
                                ["PreviousCellInternalAreaID"] = 0,
                                ["LG_ExpanderID"] = 0
                            },
                            new JsonObject
                            {
                                ["PreviousCellPosition"] = new JsonObject { ["x"] = 0, ["z"] = 0 },
                                ["PreviousCellInternalAreaID"] = 0,
                                ["LG_ExpanderID"] = 2
                            },
                            new JsonObject
                            {
                                ["PreviousCellPosition"] = new JsonObject { ["x"] = 0, ["z"] = 1 },
                                ["PreviousCellInternalAreaID"] = 0,
                                ["LG_ExpanderID"] = 2
                            }
                        }
                    }
                },
                ["ExtraComplexResourceToLoad"] = new JsonArray()
            };
            File.WriteAllText(Path.Combine(lgTunerDir, "LevelGen_600.json"), levelGenObj.ToJsonString());

            // 4. Run Import
            var mainVm = new MainWindowViewModel();
            var importCtx = new ImportContext(mainVm, tempDir);
            var importer = new LevelLayoutDataBlockImporter();
            importer.Import(importCtx);

            var importedLevel = mainVm.LevelLayout.Levels.FirstOrDefault(l => l.PersistentId == 600);
            Assert.NotNull(importedLevel);

            var tile1 = importedLevel.GridState.PlacedGeomorphs.FirstOrDefault(g => g.GridX == 0 && g.GridY == -1);
            var tile2 = importedLevel.GridState.PlacedGeomorphs.FirstOrDefault(g => g.GridX == 0 && g.GridY == -2);
            Assert.NotNull(tile1);
            Assert.NotNull(tile2);

            Assert.NotEmpty(tile1.Doors);
            var northDoor = tile1.Doors.FirstOrDefault(d => d.Direction == "Forwards" && !d.IsInternal);
            Assert.NotNull(northDoor);
            Assert.Equal("env_plug_8mheight_flat_mining_04", northDoor.PlugPrefab);

            var southDoor = tile2.Doors.FirstOrDefault(d => d.Direction == "Backwards" && !d.IsInternal);
            Assert.NotNull(southDoor);
            Assert.Equal("env_plug_8mheight_flat_mining_04", southDoor.PlugPrefab);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    [Fact]
    public void ExportAndImport_RoundTrip_PreservesDoorPlugsInLgTuner()
    {
        var mainVm = new MainWindowViewModel();
        var level = new LevelLayoutBlock { Name = "RoundTrip Level", PersistentId = 700, ComplexType = ComplexType.Mining };
        mainVm.LevelLayout.Levels.Add(level);

        const string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        level.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);
        var spawnTile = level.GridState.PlacedGeomorphs[0];

        // Expand tile1 at (0, -1)
        var door1 = spawnTile.Doors.First(d => d.Direction == "Forwards" && !d.IsConnected);
        var tile1 = level.GridState.ExpandFromDoor(door1, elevatorPrefab, DoorType.RoomDoor);
        Assert.NotNull(tile1);

        // Expand tile2 at (0, -2)
        var door2 = tile1.Doors.First(d => d.Direction == "Forwards" && !d.IsConnected);
        var tile2 = level.GridState.ExpandFromDoor(door2, elevatorPrefab, DoorType.SecurityDoor);
        Assert.NotNull(tile2);

        // Set door plug on door between tile1 and tile2
        const string testPlugPath = "Assets/AssetPrefabs/Complex/Mining/Plugs/env_plug_8mheight_flat_mining_04.prefab";
        door2.PlugPrefab = testPlugPath;
        if (door2.ConnectedDoor != null)
        {
            door2.ConnectedDoor.PlugPrefab = testPlugPath;
        }

        var exp = new ExpeditionBlock
        {
            Enabled = true,
            LevelLayoutData = 700,
            Descriptive = new ExpeditionDescriptiveData { Prefix = "A", PublicName = "RoundTrip Level" }
        };
        Assert.NotNull(mainVm.Rundown.SelectedRundown);
        mainVm.Rundown.SelectedRundown.PersistentId = 1;
        mainVm.Rundown.SelectedRundown.TierA.Clear();
        mainVm.Rundown.SelectedRundown.TierA.Add(exp);

        string tempDir = Path.Combine(Path.GetTempPath(), "GTFO_RoundTrip_Plug_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            // 1. Export
            var exportCtx = new ExportContext(mainVm, tempDir);
            new RundownDataBlockExporter().Export(exportCtx);
            new ComplexResourceSetDataBlockExporter().Export(exportCtx);
            new LevelLayoutDataBlockExporter().Export(exportCtx);

            // 2. Import into a new MainWindowViewModel
            var importMainVm = new MainWindowViewModel();
            var importCtx = new ImportContext(importMainVm, tempDir);
            var importer = new LevelLayoutDataBlockImporter();
            importer.Import(importCtx);

            var importedLevel = importMainVm.LevelLayout.Levels.FirstOrDefault(l => l.PersistentId == 700);
            Assert.NotNull(importedLevel);

            var importedTile1 = importedLevel.GridState.PlacedGeomorphs.FirstOrDefault(g => g.GridX == 0 && g.GridY == -1);
            var importedTile2 = importedLevel.GridState.PlacedGeomorphs.FirstOrDefault(g => g.GridX == 0 && g.GridY == -2);
            Assert.NotNull(importedTile1);
            Assert.NotNull(importedTile2);

            var importedNorthDoor = importedTile1.Doors.FirstOrDefault(d => d.Direction == "Forwards" && !d.IsInternal);
            Assert.NotNull(importedNorthDoor);
            Assert.Equal("env_plug_8mheight_flat_mining_04", importedNorthDoor.PlugPrefab);

            var importedSouthDoor = importedTile2.Doors.FirstOrDefault(d => d.Direction == "Backwards" && !d.IsInternal);
            Assert.NotNull(importedSouthDoor);
            Assert.Equal("env_plug_8mheight_flat_mining_04", importedSouthDoor.PlugPrefab);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }
}
