using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using GTFO_GUIEditor.Models;
using GTFO_GUIEditor.Services;
using GTFO_GUIEditor.ViewModels;
using Xunit;

namespace GTFO_GUIEditor.Tests;

public class LevelLayoutTests
{
    private static PlacedGeomorphNode ExpandNonSpawnTile(LevelLayoutViewModel vm, string prefab)
    {
        var spawn = vm.GridState.PlacedGeomorphs[0];
        var door = spawn.Doors.First(d => d.Direction == "Forwards" && !d.IsConnected);
        var tile = vm.GridState.ExpandFromDoor(door, prefab, DoorType.RoomDoor);
        Assert.NotNull(tile);
        return tile;
    }

    private static PlacedGeomorphNode InitializeNonSpawnTile(LevelLayoutViewModel vm, string prefab)
    {
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);
        return ExpandNonSpawnTile(vm, prefab);
    }

    [Fact]
    public void LevelLayoutBlock_DefaultsAndClone_WorkCorrectly()
    {
        var block = new LevelLayoutBlock
        {
            Name = "Mining Run A",
            PersistentId = 42,
            ComplexResourceSet = 1,
            ElevatorTile = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_mining_02.prefab",
            InternalEnabled = true
        };

        Assert.Equal("Mining Run A", block.DisplayText);

        var clone = block.Clone();
        Assert.Equal(block.Name, clone.Name);
        Assert.Equal(block.PersistentId, clone.PersistentId);
        Assert.Equal(block.ComplexResourceSet, clone.ComplexResourceSet);
        Assert.Equal(block.ElevatorTile, clone.ElevatorTile);
        Assert.Equal(block.InternalEnabled, clone.InternalEnabled);

        clone.Name = "Mining Run B";
        Assert.NotEqual(block.Name, clone.Name);
    }

    [Fact]
    public void LevelLayoutBlock_DisplayText_HandlesEmptyName()
    {
        var block = new LevelLayoutBlock
        {
            Name = "",
            PersistentId = 100
        };

        Assert.Equal("Unnamed Level", block.DisplayText);
    }

    [Fact]
    public void LevelLayoutViewModel_InitializesWithDefaultLevel()
    {
        var vm = new LevelLayoutViewModel();

        Assert.NotEmpty(vm.Levels);
        Assert.NotNull(vm.SelectedLevel);
        Assert.True(vm.HasSelectedLevel);
        Assert.False(vm.HasDuplicatePersistentId);
    }

    [Fact]
    public void LevelLayoutViewModel_SelectingComplexType_UpdatesElevatorTilesFromElevatorsJson()
    {
        var vm = new LevelLayoutViewModel(null, new List<LevelLayoutBlock>());

        vm.OpenCreateLevelDialog();
        vm.SelectedComplexType = ComplexType.Mining;

        Assert.Equal(11, vm.AvailableElevatorTiles.Count);
        Assert.Contains(vm.AvailableElevatorTiles, opt => opt.Prefab == "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_01.prefab");
        Assert.Equal("Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_01.prefab", vm.SelectedElevatorTile?.Prefab);

        // Switch to Tech complex type
        vm.SelectedComplexType = ComplexType.Tech;
        Assert.Equal(6, vm.AvailableElevatorTiles.Count);
        Assert.Equal("Assets/AssetPrefabs/Complex/Tech/Geomorphs/geo_32x32_elevator_shaft_tech_01.prefab", vm.SelectedElevatorTile?.Prefab);

        // Switch to Service complex type
        vm.SelectedComplexType = ComplexType.Service;
        Assert.Equal(5, vm.AvailableElevatorTiles.Count);
        Assert.Equal("Assets/AssetPrefabs/Complex/Service/Geomorphs/geo_32x32_elevator_shaft_Gardens_01.prefab", vm.SelectedElevatorTile?.Prefab);
    }

    [Fact]
    public void LevelLayoutViewModel_ConfirmCreateLevel_CreatesAndSelectsLevel()
    {
        var vm = new LevelLayoutViewModel(null, new List<LevelLayoutBlock>());

        vm.OpenCreateLevelDialog();
        vm.NewLevelName = "Level Alpha";
        vm.NewLevelPersistentId = 500;
        vm.SelectedComplexType = ComplexType.Tech;

        bool success = vm.ConfirmCreateLevel();

        Assert.True(success);
        Assert.False(vm.IsCreatingLevel);
        Assert.Single(vm.Levels);
        Assert.NotNull(vm.SelectedLevel);
        Assert.Equal("Level Alpha", vm.SelectedLevel.Name);
        Assert.Equal((uint)500, vm.SelectedLevel.PersistentId);
        Assert.Equal(ComplexType.Tech, vm.SelectedLevel.ComplexType);
        Assert.Equal("Assets/AssetPrefabs/Complex/Tech/Geomorphs/geo_32x32_elevator_shaft_tech_01.prefab", vm.SelectedLevel.ElevatorTile);
    }

    [Fact]
    public void LevelLayoutViewModel_ConfirmCreateLevel_ValidatesInput()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Mining Set",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/Mining/Elevator01.prefab" }
            }
        };

        var existingLevel = new LevelLayoutBlock { Name = "Existing", PersistentId = 100 };
        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { existingLevel });

        vm.OpenCreateLevelDialog();

        // Empty Name
        vm.NewLevelName = "   ";
        Assert.False(vm.ConfirmCreateLevel());
        Assert.True(vm.HasCreationErrorMessage);

        // PersistentId = 0
        vm.NewLevelName = "Valid Name";
        vm.NewLevelPersistentId = 0;
        Assert.False(vm.ConfirmCreateLevel());
        Assert.True(vm.HasCreationErrorMessage);

        // Duplicate PersistentId
        vm.NewLevelPersistentId = 100;
        Assert.False(vm.ConfirmCreateLevel());
        Assert.Contains("already exists", vm.CreationErrorMessage);

        // Missing Elevator Tile
        vm.NewLevelPersistentId = 200;
        vm.SelectedElevatorTile = null;
        Assert.False(vm.ConfirmCreateLevel());
        Assert.True(vm.HasCreationErrorMessage);

        // Cancel dialog
        vm.CancelCreateLevel();
        Assert.False(vm.IsCreatingLevel);
    }

    [Fact]
    public void LevelLayoutViewModel_DeleteLevelWorkflow_WorksCorrectly()
    {
        var level1 = new LevelLayoutBlock { Name = "L1", PersistentId = 1 };
        var level2 = new LevelLayoutBlock { Name = "L2", PersistentId = 2 };

        var vm = new LevelLayoutViewModel(null, new List<LevelLayoutBlock> { level1, level2 });
        vm.SelectedLevel = level1;

        vm.RequestDeleteSelectedLevel();
        Assert.True(vm.IsConfirmingDelete);
        Assert.Equal(level1, vm.LevelToDelete);
        Assert.Contains("L1", vm.DeleteConfirmationMessage);

        // Cancel delete
        vm.CancelDeleteLevel();
        Assert.False(vm.IsConfirmingDelete);
        Assert.Equal(2, vm.Levels.Count);

        // Request again and confirm delete
        vm.RequestDeleteSelectedLevel();
        bool deleted = vm.ConfirmDeleteLevel();

        Assert.True(deleted);
        Assert.False(vm.IsConfirmingDelete);
        Assert.Single(vm.Levels);
        Assert.Equal(level2, vm.SelectedLevel);
    }

    [Fact]
    public void LevelLayoutViewModel_DetectsDuplicatePersistentId()
    {
        var level1 = new LevelLayoutBlock { Name = "L1", PersistentId = 10 };
        var level2 = new LevelLayoutBlock { Name = "L2", PersistentId = 20 };

        var vm = new LevelLayoutViewModel(null, new List<LevelLayoutBlock> { level1, level2 });
        vm.SelectedLevel = level1;

        Assert.False(vm.HasDuplicatePersistentId);
        Assert.Empty(vm.DuplicatePersistentIdWarning);

        // Change level2 ID to match level1
        level2.PersistentId = 10;

        Assert.True(vm.HasDuplicatePersistentId);
        Assert.Contains("duplicated", vm.DuplicatePersistentIdWarning);
    }

    [Fact]
    public void MainWindowViewModel_InitializesLevelLayout()
    {
        var mainVm = new MainWindowViewModel();

        Assert.NotNull(mainVm.LevelLayout);
        Assert.NotEmpty(mainVm.LevelLayout.Levels);
    }

    [Fact]
    public void DimensionLayoutBlock_PropertiesAndClone_WorkCorrectly()
    {
        var dim = new DimensionLayoutBlock
        {
            DimensionIndex = "Dimension_1",
            Name = "Dimension 1",
            ComplexResourceSet = 47,
            DimensionGeomorph = "Assets/AssetPrefabs/Complex/Dimensions/Desert/Dimension_Jungle_E2.prefab",
            TileCategory = "Dimension Geomorph",
            InternalEnabled = true,
            LevelLayoutData = 100
        };

        Assert.Equal("Dimension 1", dim.DisplayText);
        Assert.Equal((uint)47, dim.DimensionResourceSetID);

        var clone = dim.Clone();
        Assert.Equal(dim.DimensionIndex, clone.DimensionIndex);
        Assert.Equal(dim.Name, clone.Name);
        Assert.Equal(dim.ComplexResourceSet, clone.ComplexResourceSet);
        Assert.Equal(dim.DimensionGeomorph, clone.DimensionGeomorph);
        Assert.Equal(dim.TileCategory, clone.TileCategory);
        Assert.Equal(dim.LevelLayoutData, clone.LevelLayoutData);
        Assert.Equal(dim.InternalEnabled, clone.InternalEnabled);
    }

    [Fact]
    public void LevelLayoutBlock_DimensionsAndDimensionGeomorph_WorkCorrectly()
    {
        var level = new LevelLayoutBlock
        {
            Name = "Complex Level",
            PersistentId = 42,
            ComplexResourceSet = 1,
            ElevatorTile = "Assets/Mining/Elevator01.prefab"
        };

        Assert.Equal("Assets/Mining/Elevator01.prefab", level.DimensionGeomorph);
        Assert.True(level.HasDimension("Reality"));
        Assert.False(level.HasDimension("Dimension_1"));

        var realityDim = level.GetDimension("Reality");
        Assert.NotNull(realityDim);
        Assert.Equal("Reality", realityDim.DimensionIndex);
        Assert.Equal((uint)1, realityDim.ComplexResourceSet);
        Assert.Equal("Assets/Mining/Elevator01.prefab", realityDim.DimensionGeomorph);

        var dim1 = new DimensionLayoutBlock
        {
            DimensionIndex = "Dimension_1",
            Name = "Dimension 1",
            ComplexResourceSet = 104,
            DimensionGeomorph = "Assets/Mining/ObjectiveReactor.prefab"
        };

        level.SetDimension(dim1);
        Assert.True(level.HasDimension("Dimension_1"));
        Assert.Equal(dim1, level.GetDimension("Dimension_1"));

        var clone = level.Clone();
        Assert.Single(clone.Dimensions);
        Assert.True(clone.HasDimension("Dimension_1"));
        Assert.Equal("Assets/Mining/ObjectiveReactor.prefab", clone.GetDimension("Dimension_1")?.DimensionGeomorph);

        bool removed = level.RemoveDimension("Dimension_1");
        Assert.True(removed);
        Assert.False(level.HasDimension("Dimension_1"));
    }

    [Fact]
    public void LevelLayoutViewModel_DimensionDropdown_InitiallyOnlyContainsReality_UnlessDimensionsExist()
    {
        var vm = new LevelLayoutViewModel();

        Assert.NotEmpty(vm.AvailableDimensions);
        Assert.Single(vm.AvailableDimensions);
        Assert.Equal("Reality", vm.AvailableDimensions[0].DimensionIndex);
        Assert.Equal("Reality", vm.SelectedDimension?.DimensionIndex);
        Assert.True(vm.IsViewingReality);
        Assert.True(vm.CanAddDimension);
    }

    [Fact]
    public void LevelLayoutViewModel_AddDimension_AddsWithCustomName()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Desert Resource Set",
            PersistentId = 47,
            ElevatorShafts_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/Desert/Elevator_D1.prefab" }
            },
            CustomGeomorphs_Objective_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Dimensions/Desert/Dimension_Jungle_E2.prefab" }
            }
        };

        var level = new LevelLayoutBlock { Name = "Desert Level", PersistentId = 20, ComplexResourceSet = 47, ElevatorTile = "Assets/Desert/Elevator_D1.prefab" };
        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });

        Assert.Single(vm.AvailableDimensions);

        vm.OpenAddDimensionDialog();
        Assert.True(vm.IsConfiguringDimension);
        Assert.Equal("Dimension 1", vm.DimensionCustomName);

        // Customize the dimension name
        vm.DimensionCustomName = "Jungle Subsector";
        vm.SelectedTileSource = "Dimension Geomorphs (Custom Objective 1x1)";
        vm.SelectedDimensionTile = vm.AvailableDimensionTiles.First();

        bool confirmed = vm.ConfirmPromptDimension();
        Assert.True(confirmed);
        Assert.False(vm.IsConfiguringDimension);

        // Verify available dimensions in dropdown
        Assert.Equal(2, vm.AvailableDimensions.Count);
        Assert.Equal("Reality", vm.AvailableDimensions[0].DisplayName);
        Assert.Equal("Jungle Subsector", vm.AvailableDimensions[1].DisplayName);
        Assert.Equal("Dimension_1", vm.AvailableDimensions[1].DimensionIndex);

        // Verify active dimension
        Assert.False(vm.IsViewingReality);
        Assert.Equal("Dimension_1", vm.ActiveDimensionIndex);
        Assert.Equal("Jungle Subsector", vm.ActiveDimensionDisplayName);
        Assert.Equal("Dimension: Jungle Subsector", vm.ActiveDimensionTitle);

        // Verify stored in level
        var dim = level.GetDimension("Dimension_1");
        Assert.NotNull(dim);
        Assert.Equal("Jungle Subsector", dim.Name);
    }

    [Fact]
    public void LevelLayoutViewModel_Max20DimensionsLimit()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Set",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem> { new PrefabItem { Prefab = "Elevator.prefab" } }
        };

        var level = new LevelLayoutBlock { Name = "Level", PersistentId = 1, ComplexResourceSet = 1, ElevatorTile = "Elevator.prefab" };
        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });

        for (int i = 1; i <= 20; i++)
        {
            Assert.True(vm.CanAddDimension);
            vm.OpenAddDimensionDialog();
            vm.DimensionCustomName = $"Sector {i}";
            vm.ConfirmPromptDimension();
        }

        Assert.Equal(20, level.Dimensions.Count);
        Assert.Equal(21, vm.AvailableDimensions.Count); // Reality + 20 dimensions
        Assert.False(vm.CanAddDimension);

        // Attempting to open add dimension dialog when at limit does nothing
        vm.OpenAddDimensionDialog();
        Assert.False(vm.IsConfiguringDimension);

        // Removing a dimension allows adding again
        vm.DeleteActiveDimension();
        Assert.Equal(19, level.Dimensions.Count);
        Assert.True(vm.CanAddDimension);
    }

    [Fact]
    public void LevelLayoutViewModel_CancelPromptDimension_RevertsSelection()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Set",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem> { new PrefabItem { Prefab = "Elevator.prefab" } }
        };
        var level = new LevelLayoutBlock { Name = "Level", PersistentId = 1, ComplexResourceSet = 1, ElevatorTile = "Elevator.prefab" };
        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });

        Assert.Equal("Reality", vm.SelectedDimension?.DimensionIndex);

        vm.OpenAddDimensionDialog();
        Assert.True(vm.IsConfiguringDimension);

        vm.CancelPromptDimension();
        Assert.False(vm.IsConfiguringDimension);
        Assert.Equal("Reality", vm.SelectedDimension?.DimensionIndex);
        Assert.True(vm.IsViewingReality);
        Assert.False(level.HasDimension("Dimension_1"));
    }

    [Fact]
    public void LevelLayoutViewModel_DeleteDimension_RemovesAndSwapsBackToReality()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Set",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem> { new PrefabItem { Prefab = "RealityElevator.prefab" } }
        };
        var level = new LevelLayoutBlock { Name = "Level", PersistentId = 1, ComplexResourceSet = 1, ElevatorTile = "RealityElevator.prefab" };
        var dim1 = new DimensionLayoutBlock { DimensionIndex = "Dimension_1", Name = "Sub Lab", ComplexResourceSet = 1, DimensionGeomorph = "Dim1Geo.prefab" };
        level.SetDimension(dim1);

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });

        Assert.Equal(2, vm.AvailableDimensions.Count);
        Assert.Equal("Sub Lab", vm.AvailableDimensions[1].DisplayName);

        var dim1Option = vm.AvailableDimensions.First(d => d.DimensionIndex == "Dimension_1");
        vm.SelectedDimension = dim1Option;

        Assert.False(vm.IsConfiguringDimension);
        Assert.Equal("Dimension_1", vm.ActiveDimensionIndex);
        Assert.Equal("Sub Lab", vm.ActiveDimensionDisplayName);
        Assert.True(vm.CanDeleteActiveDimension);

        vm.DeleteActiveDimension();

        Assert.False(level.HasDimension("Dimension_1"));
        Assert.True(vm.IsViewingReality);
        Assert.Equal("Reality", vm.SelectedDimension?.DimensionIndex);
        Assert.Single(vm.AvailableDimensions);
    }

    [Fact]
    public void LevelLayoutViewModel_ChangingLevel_ResetsSelectedDimensionToRealityAndLoadsItsDimensions()
    {
        var set = new ComplexResourceSetBlock { Name = "Set", PersistentId = 1 };
        var level1 = new LevelLayoutBlock { Name = "Level 1", PersistentId = 1, ComplexResourceSet = 1, ElevatorTile = "Elevator1.prefab" };
        var dim1 = new DimensionLayoutBlock { DimensionIndex = "Dimension_1", Name = "Level 1 Dim", ComplexResourceSet = 1, DimensionGeomorph = "DimGeo1.prefab" };
        level1.SetDimension(dim1);

        var level2 = new LevelLayoutBlock { Name = "Level 2", PersistentId = 2, ComplexResourceSet = 1, ElevatorTile = "Elevator2.prefab" };
        var dim2 = new DimensionLayoutBlock { DimensionIndex = "Dimension_1", Name = "Level 2 Dim", ComplexResourceSet = 1, DimensionGeomorph = "DimGeo2.prefab" };
        level2.SetDimension(dim2);

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level1, level2 });

        // On Level 1
        Assert.Equal(2, vm.AvailableDimensions.Count);
        Assert.Equal("Level 1 Dim", vm.AvailableDimensions[1].DisplayName);
        vm.SelectedDimension = vm.AvailableDimensions.First(d => d.DimensionIndex == "Dimension_1");
        Assert.Equal("Dimension_1", vm.ActiveDimensionIndex);

        // Switch to Level 2
        vm.SelectedLevel = level2;
        Assert.Equal("Reality", vm.SelectedDimension?.DimensionIndex);
        Assert.True(vm.IsViewingReality);
        Assert.Equal(2, vm.AvailableDimensions.Count);
        Assert.Equal("Level 2 Dim", vm.AvailableDimensions[1].DisplayName);
    }

    [Fact]
    public void LevelLayoutViewModel_CustomLevelName_UpdatesDisplayText()
    {
        var level = new LevelLayoutBlock { Name = "Initial Name", PersistentId = 5 };
        var vm = new LevelLayoutViewModel(null, new List<LevelLayoutBlock> { level });

        Assert.Equal("Initial Name", level.DisplayText);

        level.Name = "Underground Complex Alpha";
        Assert.Equal("Underground Complex Alpha", level.DisplayText);
        Assert.Contains("Underground Complex Alpha", vm.StatusText);
    }

    [Fact]
    public void LevelLayoutViewModel_DeleteDimensionConfirmation_Workflow()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Set",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem> { new PrefabItem { Prefab = "RealityElevator.prefab" } }
        };
        var level = new LevelLayoutBlock { Name = "Level", PersistentId = 1, ComplexResourceSet = 1, ElevatorTile = "RealityElevator.prefab" };
        var dim1 = new DimensionLayoutBlock { DimensionIndex = "Dimension_1", Name = "Laboratory Sector", ComplexResourceSet = 1, DimensionGeomorph = "Dim1Geo.prefab" };
        level.SetDimension(dim1);

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });
        vm.SelectedDimension = vm.AvailableDimensions.First(d => d.DimensionIndex == "Dimension_1");

        Assert.False(vm.IsConfirmingDeleteDimension);

        // Request delete opens confirmation
        vm.RequestDeleteActiveDimension();
        Assert.True(vm.IsConfirmingDeleteDimension);
        Assert.Contains("Laboratory Sector", vm.DimensionDeleteConfirmationMessage);

        // Cancel aborts deletion
        vm.CancelDeleteDimension();
        Assert.False(vm.IsConfirmingDeleteDimension);
        Assert.True(level.HasDimension("Dimension_1"));

        // Request again and confirm
        vm.RequestDeleteActiveDimension();
        Assert.True(vm.IsConfirmingDeleteDimension);
        bool confirmed = vm.ConfirmDeleteDimension();
        Assert.True(confirmed);
        Assert.False(vm.IsConfirmingDeleteDimension);
        Assert.False(level.HasDimension("Dimension_1"));
        Assert.True(vm.IsViewingReality);
    }

    [Fact]
    public void LevelLayoutViewModel_ActiveDimensionName_InlineEditing()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Set",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem> { new PrefabItem { Prefab = "RealityElevator.prefab" } }
        };
        var level = new LevelLayoutBlock { Name = "Main Level", PersistentId = 1, ComplexResourceSet = 1, ElevatorTile = "RealityElevator.prefab" };
        var dim1 = new DimensionLayoutBlock { DimensionIndex = "Dimension_1", Name = "Dim Alpha", ComplexResourceSet = 1, DimensionGeomorph = "Dim1Geo.prefab" };
        level.SetDimension(dim1);

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });

        // In Reality, name is fixed and inline edit is disabled
        Assert.True(vm.IsViewingReality);
        Assert.Equal("Reality", vm.ActiveDimensionName);
        Assert.False(vm.CanEditActiveDimensionName);

        // Switch to Dimension 1
        vm.SelectedDimension = vm.AvailableDimensions.First(d => d.DimensionIndex == "Dimension_1");
        Assert.True(vm.CanEditActiveDimensionName);
        Assert.Equal("Dim Alpha", vm.ActiveDimensionName);

        // Edit dimension name inline
        vm.ActiveDimensionName = "Research Complex";
        Assert.Equal("Research Complex", dim1.Name);
        Assert.Equal("Research Complex", vm.ActiveDimensionDisplayName);
        Assert.Equal("Dimension: Research Complex", vm.ActiveDimensionTitle);
        Assert.Equal("Research Complex", vm.AvailableDimensions.First(d => d.DimensionIndex == "Dimension_1").DisplayName);
    }

    [Fact]
    public void LevelLayoutViewModel_RealityDimension_CanOnlyHaveElevators()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Tech Complex",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/Elevators/Shaft1.prefab" },
                new PrefabItem { Prefab = "Assets/Elevators/Shaft2.prefab" }
            },
            CustomGeomorphs_Objective_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/Geomorphs/ObjectiveGeomorph1.prefab" }
            }
        };

        var level = new LevelLayoutBlock
        {
            Name = "Main Expedition",
            PersistentId = 1,
            ComplexResourceSet = 1,
            ElevatorTile = "Assets/Elevators/Shaft1.prefab"
        };

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });

        // Request edit for Reality dimension
        vm.RequestEditActiveDimension();
        Assert.True(vm.IsConfiguringDimension);
        Assert.True(vm.IsPromptingReality);
        Assert.Equal("Starting Elevator Tile:", vm.PromptStartingTileLabel);
        Assert.NotNull(vm.EditingDimension);
        Assert.Equal("Reality", vm.EditingDimension.DimensionIndex);

        // Elevator Shafts and Dimension Geomorphs source should be available
        Assert.Equal(2, vm.AvailableTileSources.Count);
        Assert.Contains("Elevator Shafts", vm.AvailableTileSources);
        Assert.Contains("Dimension Geomorphs (Custom Objective 1x1)", vm.AvailableTileSources);
        Assert.Equal("Elevator Shafts", vm.SelectedTileSource);

        // Can switch tile source
        vm.SelectedTileSource = "Dimension Geomorphs (Custom Objective 1x1)";
        Assert.Equal("Dimension Geomorphs (Custom Objective 1x1)", vm.SelectedTileSource);

        // Switch back to Elevator Shafts
        vm.SelectedTileSource = "Elevator Shafts";
        Assert.Equal("Elevator Shafts", vm.SelectedTileSource);

        // Only elevator tiles are available to pick when Elevator Shafts is selected
        Assert.Equal(11, vm.AvailableDimensionTiles.Count);
        Assert.All(vm.AvailableDimensionTiles, t => Assert.Equal("Elevator Shaft", t.Category));

        // Select the second elevator shaft
        vm.SelectedDimensionTile = vm.AvailableDimensionTiles[1];
        bool confirmed = vm.ConfirmPromptDimension();
        Assert.True(confirmed);
        Assert.Equal("Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_02.prefab", level.ElevatorTile);
    }

    [Fact]
    public void LevelLayoutViewModel_OtherDimension_CanUseCustomGeomorphsOrElevators()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Tech Complex",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/Elevators/Shaft1.prefab" }
            },
            CustomGeomorphs_Objective_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/Geomorphs/ObjectiveGeomorph1.prefab" }
            }
        };

        var level = new LevelLayoutBlock
        {
            Name = "Main Expedition",
            PersistentId = 1,
            ComplexResourceSet = 1,
            ElevatorTile = "Assets/Elevators/Shaft1.prefab"
        };

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });

        // Add Dimension 1
        vm.OpenAddDimensionDialog();
        Assert.True(vm.IsConfiguringDimension);
        Assert.False(vm.IsPromptingReality);
        Assert.Equal("Starting Tile / DimensionGeomorph:", vm.PromptStartingTileLabel);

        // Non-reality dimensions have both sources available
        Assert.Equal(2, vm.AvailableTileSources.Count);
        Assert.Contains("Elevator Shafts", vm.AvailableTileSources);
        Assert.Contains("Dimension Geomorphs (Custom Objective 1x1)", vm.AvailableTileSources);

        // Choose Custom Geomorph
        vm.SelectedTileSource = "Dimension Geomorphs (Custom Objective 1x1)";
        Assert.NotEmpty(vm.AvailableDimensionTiles);
        Assert.All(vm.AvailableDimensionTiles, t => Assert.Equal("Dimension Geomorph", t.Category));

        vm.SelectedDimensionTile = vm.AvailableDimensionTiles[0];
        vm.ConfirmPromptDimension();

        var dim = level.GetDimension("Dimension_1");
        Assert.NotNull(dim);
        Assert.Equal(vm.SelectedDimensionTile.Prefab, dim.DimensionGeomorph);
        Assert.Equal("Dimension Geomorph", dim.TileCategory);
    }

    [Fact]
    public void GeomorphMetadataService_LoadsVanillaMetadata_Successfully()
    {
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        var metadata = GeomorphMetadataService.GetMetadata(elevatorPrefab);

        Assert.NotNull(metadata);
        Assert.NotEmpty(metadata.AreaDatas);
        Assert.NotEmpty(metadata.AreaDatas[0].ExpanderDatas);

        // Verify the 4 expanders on this elevator shaft (Forwards, Backwards, Left, Right) and rotation
        var expanders = metadata.AreaDatas[0].ExpanderDatas;
        Assert.Contains(expanders, e => e.Direction == "Forwards" && e.ExpanderPosition.Z > 0 && Math.Round(e.YAngle, 1) == 0);
        Assert.Contains(expanders, e => e.Direction == "Backwards" && e.ExpanderPosition.Z < 0 && Math.Round(e.YAngle, 1) == 180);
        Assert.Contains(expanders, e => e.Direction == "Left" && e.ExpanderPosition.X < 0 && Math.Round(e.YAngle, 1) == 270);
        Assert.Contains(expanders, e => e.Direction == "Right" && e.ExpanderPosition.X > 0 && Math.Round(e.YAngle, 1) == 90);
    }

    [Fact]
    public void LevelLayoutGridState_InitializeStartingTile_PlacesAtCell00WithDoors()
    {
        var gridState = new LevelLayoutGridState();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";

        gridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        Assert.Single(gridState.PlacedGeomorphs);
        var geo = gridState.PlacedGeomorphs[0];
        Assert.Equal(0, geo.GridX);
        Assert.Equal(0, geo.GridY);
        Assert.Equal(0.0, geo.WorldLeft); // 0 * 64
        Assert.Equal(0.0, geo.WorldTop);  // 0 * 64
        Assert.Equal(32.0, geo.WorldX);   // 0 + 32
        Assert.Equal(32.0, geo.WorldY);   // 0 + 32
        Assert.Equal(64.0, geo.WidthInPixels);
        Assert.Equal(64.0, geo.HeightInPixels);

        // Doors
        Assert.Equal(4, gridState.PlacedDoors.Count);

        // Forwards door: Z = +32 -> mapped to LocalY = -32 -> WorldY = 32 - 32 = 0 (cell top edge), YAngle = 0
        var fwdDoor = gridState.PlacedDoors.FirstOrDefault(d => d.Direction == "Forwards");
        Assert.NotNull(fwdDoor);
        Assert.Equal(32.0, fwdDoor.WorldX, precision: 1);
        Assert.Equal(0.0, fwdDoor.WorldY, precision: 1);
        Assert.Equal(0.0, fwdDoor.RotationAngle, precision: 1);

        // Backwards door: Z = -32 -> mapped to LocalY = +32 -> WorldY = 32 + 32 = 64 (cell bottom edge), YAngle = 180
        var backDoor = gridState.PlacedDoors.FirstOrDefault(d => d.Direction == "Backwards");
        Assert.NotNull(backDoor);
        Assert.Equal(32.0, backDoor.WorldX, precision: 1);
        Assert.Equal(64.0, backDoor.WorldY, precision: 1);
        Assert.Equal(180.0, backDoor.RotationAngle, precision: 1);

        // Left door: X = -32 -> WorldX = 32 - 32 = 0 (cell left edge), YAngle = 270
        var leftDoor = gridState.PlacedDoors.FirstOrDefault(d => d.Direction == "Left");
        Assert.NotNull(leftDoor);
        Assert.Equal(0.0, leftDoor.WorldX, precision: 1);
        Assert.Equal(32.0, leftDoor.WorldY, precision: 1);
        Assert.Equal(270.0, leftDoor.RotationAngle, precision: 1);

        // Right door: X = +32 -> WorldX = 32 + 32 = 64 (cell right edge), YAngle = 90
        var rightDoor = gridState.PlacedDoors.FirstOrDefault(d => d.Direction == "Right");
        Assert.NotNull(rightDoor);
        Assert.Equal(64.0, rightDoor.WorldX, precision: 1);
        Assert.Equal(32.0, rightDoor.WorldY, precision: 1);
        Assert.Equal(90.0, rightDoor.RotationAngle, precision: 1);
    }

    [Fact]
    public void LevelLayoutGridState_PanAndZoom_BehaveCorrectly()
    {
        var gridState = new LevelLayoutGridState();
        gridState.InitializeStartingTile("Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab", 0, 0);
        gridState.ResetView(800, 600);

        Assert.Equal(4.0, gridState.Zoom);
        Assert.Equal("400%", gridState.ZoomPercentage);
        // Center of cell (0,0) is (32, 32)
        // PanX = 800 / 2 - 32 * 4 = 400 - 128 = 272
        // PanY = 600 / 2 - 32 * 4 = 300 - 128 = 172
        Assert.Equal(272.0, gridState.PanX);
        Assert.Equal(172.0, gridState.PanY);

        gridState.Pan(50, -30);
        Assert.Equal(322.0, gridState.PanX);
        Assert.Equal(142.0, gridState.PanY);

        gridState.ZoomIn(400, 300);
        Assert.True(gridState.Zoom > 4.0);

        gridState.ZoomOut(400, 300);
        Assert.Equal(4.0, gridState.Zoom, precision: 2);
    }

    [Fact]
    public void LevelLayoutGridState_ZoomAt_ZoomsTowardCursor()
    {
        var gridState = new LevelLayoutGridState();
        gridState.InitializeStartingTile("Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab", 0, 0);
        gridState.ResetView(800, 600); // Zoom = 4.0, PanX = 272, PanY = 172

        // Cursor at (400, 300) -> world position ((400 - 272)/4, (300 - 172)/4) = (32, 32)
        double mouseX = 400;
        double mouseY = 300;
        double worldXBefore = (mouseX - gridState.PanX) / gridState.Zoom;
        double worldYBefore = (mouseY - gridState.PanY) / gridState.Zoom;
        Assert.Equal(32.0, worldXBefore, precision: 2);
        Assert.Equal(32.0, worldYBefore, precision: 2);

        // Zoom in towards mouse cursor
        gridState.ZoomAt(1.0, mouseX, mouseY);
        Assert.True(gridState.Zoom > 4.0);

        // World position under cursor should remain exactly the same
        double worldXAfter = (mouseX - gridState.PanX) / gridState.Zoom;
        double worldYAfter = (mouseY - gridState.PanY) / gridState.Zoom;
        Assert.Equal(worldXBefore, worldXAfter, precision: 2);
        Assert.Equal(worldYBefore, worldYAfter, precision: 2);
    }

    [Fact]
    public void LevelLayoutGridState_ResetView_CentersOnPlacedElevatorTile()
    {
        var gridState = new LevelLayoutGridState();
        gridState.InitializeStartingTile("Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab", 0, 0);

        Assert.Single(gridState.PlacedGeomorphs);
        var tile = gridState.PlacedGeomorphs[0];
        Assert.Equal(32.0, tile.WorldX);
        Assert.Equal(32.0, tile.WorldY);

        gridState.ResetView(500, 400);

        Assert.Equal(4.0, gridState.Zoom);
        // PanX = 500 / 2 - 32 * 4 = 250 - 128 = 122
        // PanY = 400 / 2 - 32 * 4 = 200 - 128 = 72
        Assert.Equal(122.0, gridState.PanX);
        Assert.Equal(72.0, gridState.PanY);

        // Screen position of tile center should be exactly at the center of the viewport (250, 200)
        double screenCenterX = tile.WorldX * gridState.Zoom + gridState.PanX;
        double screenCenterY = tile.WorldY * gridState.Zoom + gridState.PanY;
        Assert.Equal(250.0, screenCenterX);
        Assert.Equal(200.0, screenCenterY);
    }

    [Fact]
    public void PlacedDoorNode_HasProportionalDimensions()
    {
        var externalDoor = new PlacedDoorNode { AreaTo = -1 };
        Assert.False(externalDoor.IsInternal);
        Assert.Equal(4.0, externalDoor.DoorWidth);
        Assert.Equal(1.5, externalDoor.DoorHeight);

        var internalDoor = new PlacedDoorNode { AreaTo = 1 };
        Assert.True(internalDoor.IsInternal);
        Assert.Equal(4.0, internalDoor.DoorWidth);
        Assert.Equal(1.5, internalDoor.DoorHeight);
    }

    [Fact]
    public void LevelLayoutViewModel_GridState_UpdatesOnSelectionChanges()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Mining Complex",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab" }
            }
        };

        var level = new LevelLayoutBlock
        {
            Name = "Level A",
            PersistentId = 10,
            ComplexResourceSet = 1,
            ElevatorTile = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab"
        };

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });

        Assert.NotNull(vm.GridState);
        Assert.Single(vm.GridState.PlacedGeomorphs);
        Assert.Equal(0, vm.GridState.PlacedGeomorphs[0].GridX);
        Assert.Equal(0, vm.GridState.PlacedGeomorphs[0].GridY);
        Assert.Equal(4, vm.GridState.PlacedDoors.Count);
    }

    [Fact]
    public void LevelLayoutGridState_ExpandFromDoor_PlacesGeomorphInCorrectDirection()
    {
        var gridState = new LevelLayoutGridState();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        gridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        var rightDoor = gridState.PlacedDoors.First(d => d.Direction == "Right");
        var (targetX, targetY, dirName) = gridState.GetExpansionTargetCell(rightDoor);

        Assert.Equal(1, targetX);
        Assert.Equal(0, targetY);
        Assert.Contains("East", dirName);

        // Expand with elevator prefab (which has all 4 external doors in room 0)
        var newGeo = gridState.ExpandFromDoor(rightDoor, elevatorPrefab, isSecurityDoor: false);

        Assert.NotNull(newGeo);
        Assert.Equal(2, gridState.PlacedGeomorphs.Count);
        Assert.Equal(1, newGeo.GridX);
        Assert.Equal(0, newGeo.GridY);
        Assert.True(rightDoor.IsConnected);
        Assert.NotNull(rightDoor.ConnectedDoor);
    }

    [Fact]
    public void LevelLayoutGridState_MultiRoomGeomorph_GeneratesOnlyFirstRoomInitially_AndProgressivelyAddsRooms()
    {
        var gridState = new LevelLayoutGridState();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        gridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        var rightDoor = gridState.PlacedDoors.First(d => d.Direction == "Right");
        string digSiteGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";

        var newGeo = gridState.ExpandFromDoor(rightDoor, digSiteGeo, isSecurityDoor: false);
        Assert.NotNull(newGeo);

        // Expanding East into digSiteGeo connects to the West (Left) door located in Area 2.
        // The first room (Area 2) is automatically generated/expanded!
        Assert.True(newGeo.IsRoomGenerated(2));
        Assert.False(newGeo.IsRoomGenerated(0));
        Assert.False(newGeo.IsRoomGenerated(1));
        Assert.False(newGeo.IsRoomGenerated(3));

        // The door expanded from is immediately connected and expanded
        Assert.True(rightDoor.IsConnected);
        Assert.NotNull(rightDoor.ConnectedDoor);
        Assert.Equal(rightDoor, rightDoor.ConnectedDoor.ConnectedDoor);

        // Area 2 has 3 doors: 1 external (Left door connected to elevator) and 2 internal room doors (to Area 0 and Area 1)
        Assert.Equal(3, newGeo.Doors.Count);
        var doorToArea0 = newGeo.Doors.First(d => d.IsInternal && (d.AreaFrom == 0 || d.AreaTo == 0));
        Assert.False(doorToArea0.IsConnected);

        // Now generate Area 0 from Area 2 door
        int generated = gridState.GenerateRoomFromDoor(doorToArea0);
        Assert.Equal(0, generated);
        Assert.True(newGeo.IsRoomGenerated(0));
        Assert.True(doorToArea0.IsConnected);
    }

    [Fact]
    public void LevelLayoutViewModel_OnDoorClicked_GeomorphDoor_OpensExpansionDialog()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Mining Complex",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab" }
            },
            GeomorphTiles_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab" }
            }
        };

        var level = new LevelLayoutBlock
        {
            Name = "Mining Level",
            PersistentId = 10,
            ComplexResourceSet = 1,
            ElevatorTile = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab"
        };

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });

        var forwardDoor = vm.GridState.PlacedDoors.First(d => d.Direction == "Forwards");
        Assert.False(forwardDoor.IsInternal);
        Assert.False(vm.IsPickingGeomorphForDoor);

        vm.OnDoorClicked(forwardDoor);

        Assert.True(vm.IsPickingGeomorphForDoor);
        Assert.Equal(forwardDoor, vm.SelectedDoorForExpansion);
        Assert.Equal("Cell (0, -1)", vm.ExpansionTargetCellText);
        Assert.NotEmpty(vm.AvailableExpansionGeomorphs);

        // Confirm expansion
        vm.SelectedExpansionGeomorph = vm.AvailableExpansionGeomorphs.First();
        bool success = vm.ConfirmDoorExpansion();

        Assert.True(success);
        Assert.False(vm.IsPickingGeomorphForDoor);
        Assert.Equal(2, vm.GridState.PlacedGeomorphs.Count);
        Assert.True(forwardDoor.IsConnected);
    }

    [Fact]
    public void LevelLayoutViewModel_OnDoorClicked_RoomDoor_PromptsRoomExpansionAndGeneratesRoom()
    {
        var vm = new LevelLayoutViewModel();
        string multiAreaGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        vm.GridState.InitializeStartingTile(multiAreaGeo, 0, 0);

        var internalDoor = vm.GridState.PlacedDoors.FirstOrDefault(d => d.IsInternal);
        Assert.NotNull(internalDoor);
        Assert.False(internalDoor.IsConnected);
        Assert.Contains("Click to expand", internalDoor.TooltipText);

        // Clicking ungenerated internal room door opens room expansion dialog
        vm.OnDoorClicked(internalDoor);

        Assert.True(vm.IsExpandingRoom);
        Assert.False(vm.IsPickingGeomorphForDoor);
        Assert.Equal(internalDoor, vm.SelectedRoomDoorForExpansion);
        Assert.False(vm.IsRoomExpansionSecurityDoor);

        // Confirm expansion as normal room door
        bool confirmed = vm.ConfirmRoomExpansion();
        Assert.True(confirmed);
        Assert.False(vm.IsExpandingRoom);
        Assert.True(internalDoor.IsConnected);
        Assert.False(internalDoor.IsSecurityDoor);
        Assert.Equal("#9D00FF", internalDoor.DoorBrush);
        Assert.Contains("Connected", internalDoor.TooltipText);

        // Clicking again on connected door stays connected and does not toggle
        vm.OnDoorClicked(internalDoor);
        Assert.False(internalDoor.IsSecurityDoor);
        Assert.Equal("#9D00FF", internalDoor.DoorBrush);
    }

    [Fact]
    public void LevelLayoutViewModel_OnDoorClicked_RoomDoor_CanExpandAsSecurityDoorAndStays()
    {
        var vm = new LevelLayoutViewModel();
        string multiAreaGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        InitializeNonSpawnTile(vm, multiAreaGeo);

        var internalDoor = vm.GridState.PlacedDoors.FirstOrDefault(d => d.IsInternal && (d.AreaFrom == 1 || d.AreaTo == 1));
        Assert.NotNull(internalDoor);

        // Open prompt
        vm.OnDoorClicked(internalDoor);
        Assert.True(vm.IsExpandingRoom);

        // Set as Security Door
        vm.IsRoomExpansionSecurityDoor = true;
        bool confirmed = vm.ConfirmRoomExpansion();
        Assert.True(confirmed);
        Assert.False(vm.IsExpandingRoom);

        // Verify door is a security door
        Assert.True(internalDoor.IsConnected);
        Assert.True(internalDoor.IsSecurityDoor);
        Assert.Equal("#FF0000", internalDoor.DoorBrush);

        // Target area has its own zone
        var geo = internalDoor.Geomorph!;
        Assert.NotEqual(geo.GetRoomZone(0), geo.GetRoomZone(1));

        // Clicking the connected security door again does not toggle - it stays a security door
        vm.OnDoorClicked(internalDoor);
        Assert.True(internalDoor.IsSecurityDoor);
        Assert.Equal("#FF0000", internalDoor.DoorBrush);
    }

    [Fact]
    public void LevelLayoutViewModel_CancelRoomExpansion_DismissesDialogWithoutGenerating()
    {
        var vm = new LevelLayoutViewModel();
        string multiAreaGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        vm.GridState.InitializeStartingTile(multiAreaGeo, 0, 0);

        var internalDoor = vm.GridState.PlacedDoors.FirstOrDefault(d => d.IsInternal);
        Assert.NotNull(internalDoor);

        vm.OnDoorClicked(internalDoor);
        Assert.True(vm.IsExpandingRoom);

        vm.CancelRoomExpansion();
        Assert.False(vm.IsExpandingRoom);
        Assert.False(internalDoor.IsConnected);
    }

    [Fact]
    public void LevelLayoutGridState_MultiRoomGeomorph_GeneratesAllRoomsStepByStep()
    {
        var gridState = new LevelLayoutGridState();
        string multiAreaGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        var geoNode = gridState.CreateGeomorphNode(multiAreaGeo, 0, 0);
        gridState.PlacedGeomorphs.Add(geoNode);
        foreach (var door in geoNode.Doors)
        {
            gridState.PlacedDoors.Add(door);
        }

        // Room 0: 4 doors (1 external South + 3 room doors to Area 1, 2, 3)
        Assert.Equal(4, gridState.PlacedDoors.Count);
        Assert.Single(gridState.PlacedDoors.Where(d => !d.IsInternal)); // Backwards

        // Generate Area 1
        var doorToArea1 = gridState.PlacedDoors.First(d => d.IsInternal && (d.AreaFrom == 1 || d.AreaTo == 1));
        gridState.GenerateRoomFromDoor(doorToArea1);
        Assert.True(geoNode.IsRoomGenerated(1));
        Assert.Equal(2, gridState.PlacedDoors.Count(d => !d.IsInternal)); // Backwards + Forwards

        // Generate Area 3
        var doorToArea3 = gridState.PlacedDoors.First(d => d.IsInternal && (d.AreaFrom == 3 || d.AreaTo == 3));
        gridState.GenerateRoomFromDoor(doorToArea3);
        Assert.True(geoNode.IsRoomGenerated(3));
        Assert.Equal(3, gridState.PlacedDoors.Count(d => !d.IsInternal)); // Backwards + Forwards + Right

        // Generate Area 2
        var doorToArea2 = gridState.PlacedDoors.First(d => d.IsInternal && (d.AreaFrom == 2 || d.AreaTo == 2));
        gridState.GenerateRoomFromDoor(doorToArea2);
        Assert.True(geoNode.IsRoomGenerated(2));
        Assert.Equal(4, gridState.PlacedDoors.Count(d => !d.IsInternal)); // Backwards + Forwards + Right + Left

        // All 4 areas generated
        Assert.True(geoNode.IsRoomGenerated(0));
        Assert.True(geoNode.IsRoomGenerated(1));
        Assert.True(geoNode.IsRoomGenerated(2));
        Assert.True(geoNode.IsRoomGenerated(3));

        // All room doors are now connected
        foreach (var door in gridState.PlacedDoors.Where(d => d.IsInternal))
        {
            Assert.True(door.IsConnected);
        }

        // Toggle security door on a room door
        gridState.ToggleSecurityDoor(doorToArea1);
        Assert.True(doorToArea1.IsSecurityDoor);
        Assert.Equal("#FF0000", doorToArea1.DoorBrush);
    }

    [Fact]
    public void LevelLayoutGridState_SecurityDoor_BlocksDuplicateRoutesBetweenSameAreas()
    {
        var gridState = new LevelLayoutGridState();
        var geoNode = new PlacedGeomorphNode
        {
            GridX = 0,
            GridY = 0
        };
        geoNode.UpdateWorldPosition();
        gridState.PlacedGeomorphs.Add(geoNode);

        // Create two room doors connecting Area 0 and Area 1 in the same geomorph
        var door1 = new PlacedDoorNode
        {
            Geomorph = geoNode,
            AreaFrom = 0,
            AreaTo = 1,
            Direction = "InZoneArea",
            LocalX = 0,
            LocalY = -10,
            WorldX = 32,
            WorldY = 22
        };

        var door2 = new PlacedDoorNode
        {
            Geomorph = geoNode,
            AreaFrom = 0,
            AreaTo = 1,
            Direction = "InZoneArea",
            LocalX = 0,
            LocalY = 10,
            WorldX = 32,
            WorldY = 42
        };

        geoNode.Doors.Add(door1);
        geoNode.Doors.Add(door2);
        gridState.PlacedDoors.Add(door1);
        gridState.PlacedDoors.Add(door2);

        gridState.RecalculateSecurityDoorConstraints();
        Assert.False(door1.IsBlocked);
        Assert.False(door2.IsBlocked);

        // Set door1 as a security door
        door1.IsSecurityDoor = true;
        gridState.RecalculateSecurityDoorConstraints();

        Assert.False(door1.IsBlocked);
        Assert.True(door2.IsBlocked); // door2 must be blocked / no longer exists

        // Unset security door
        door1.IsSecurityDoor = false;
        gridState.RecalculateSecurityDoorConstraints();

        Assert.False(door1.IsBlocked);
        Assert.False(door2.IsBlocked);
    }

    [Fact]
    public void LevelLayoutGridState_SecurityDoor_BlocksDuplicateRoutesBetweenSameGeomorphs()
    {
        var gridState = new LevelLayoutGridState();
        var geo1 = new PlacedGeomorphNode { GridX = 0, GridY = 0 };
        geo1.UpdateWorldPosition();
        var geo2 = new PlacedGeomorphNode { GridX = 1, GridY = 0 };
        geo2.UpdateWorldPosition();

        gridState.PlacedGeomorphs.Add(geo1);
        gridState.PlacedGeomorphs.Add(geo2);

        // Create two external door connections between geo1 and geo2
        var geo1DoorA = new PlacedDoorNode { Geomorph = geo1, AreaTo = -1, WorldX = 64, WorldY = 20 };
        var geo2DoorA = new PlacedDoorNode { Geomorph = geo2, AreaTo = -1, WorldX = 64, WorldY = 20 };
        geo1DoorA.ConnectedDoor = geo2DoorA;
        geo2DoorA.ConnectedDoor = geo1DoorA;

        var geo1DoorB = new PlacedDoorNode { Geomorph = geo1, AreaTo = -1, WorldX = 64, WorldY = 44 };
        var geo2DoorB = new PlacedDoorNode { Geomorph = geo2, AreaTo = -1, WorldX = 64, WorldY = 44 };
        geo1DoorB.ConnectedDoor = geo2DoorB;
        geo2DoorB.ConnectedDoor = geo1DoorB;

        gridState.PlacedDoors.Add(geo1DoorA);
        gridState.PlacedDoors.Add(geo2DoorA);
        gridState.PlacedDoors.Add(geo1DoorB);
        gridState.PlacedDoors.Add(geo2DoorB);

        gridState.RecalculateSecurityDoorConstraints();
        Assert.False(geo1DoorA.IsBlocked);
        Assert.False(geo1DoorB.IsBlocked);

        // Set Door A as security door
        geo1DoorA.IsSecurityDoor = true;
        geo2DoorA.IsSecurityDoor = true;
        gridState.RecalculateSecurityDoorConstraints();

        Assert.False(geo1DoorA.IsBlocked);
        Assert.False(geo2DoorA.IsBlocked);
        Assert.True(geo1DoorB.IsBlocked);
        Assert.True(geo2DoorB.IsBlocked);
    }

    [Fact]
    public void PlacedDoorNode_DoorBrush_ReflectsDoorTypesAndStates()
    {
        // Unexpanded doors (room door or geomorph door) are yellow
        var unexpandedRoomDoor = new PlacedDoorNode { AreaTo = 1, IsConnected = false };
        Assert.True(unexpandedRoomDoor.IsInternal);
        Assert.Equal("#FFFF00", unexpandedRoomDoor.DoorBrush); // Yellow

        var unexpandedGeoDoor = new PlacedDoorNode { AreaTo = -1, IsConnected = false };
        Assert.False(unexpandedGeoDoor.IsInternal);
        Assert.Equal("#FFFF00", unexpandedGeoDoor.DoorBrush); // Yellow

        // Connected standard doors are purple
        var connectedRoomDoor = new PlacedDoorNode { AreaTo = 1, IsConnected = true };
        Assert.Equal("#9D00FF", connectedRoomDoor.DoorBrush); // Purple

        var connectedGeoDoor = new PlacedDoorNode { AreaTo = -1, IsConnected = true };
        Assert.Equal("#9D00FF", connectedGeoDoor.DoorBrush); // Purple

        var securityDoor = new PlacedDoorNode { AreaTo = -1, IsConnected = true, IsSecurityDoor = true };
        Assert.Equal("#FF0000", securityDoor.DoorBrush); // Red

        var secondaryDoor = new PlacedDoorNode { AreaTo = -1, IsConnected = true, IsSecondaryDoor = true };
        Assert.Equal("#FFA200", secondaryDoor.DoorBrush); // Orange

        var overloadDoor = new PlacedDoorNode { AreaTo = -1, IsConnected = true, IsOverloadDoor = true };
        Assert.Equal("#00F2FF", overloadDoor.DoorBrush); // Cyan

        var blockedDoor = new PlacedDoorNode { AreaTo = 1, IsBlocked = true };
        Assert.Equal("#757575", blockedDoor.DoorBrush); // Grey
    }

    [Fact]
    public void LevelLayoutViewModel_ConfirmDoorExpansion_PreventsCollisionAndOutOfBounds()
    {
        var vm = new LevelLayoutViewModel();
        vm.GridState.InitializeStartingTile("Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab", 0, 0);

        var rightDoor = vm.GridState.PlacedDoors.First(d => d.Direction == "Right");
        vm.OpenDoorExpansionDialog(rightDoor);

        Assert.True(vm.IsPickingGeomorphForDoor);
        Assert.True(vm.ConfirmDoorExpansion());

        // Now cell (1, 0) is occupied. If we try to expand from another door into (1, 0):
        vm.OpenDoorExpansionDialog(rightDoor);
        Assert.False(vm.ConfirmDoorExpansion());
        Assert.True(vm.HasExpansionErrorMessage);
        Assert.Contains("occupied", vm.ExpansionErrorMessage);
    }

    [Fact]
    public void LevelLayoutGridState_MultiRoomGeomorph_SecurityDoorInLoop_BlocksAlternativePath()
    {
        var gridState = new LevelLayoutGridState();
        var geoNode = new PlacedGeomorphNode { GridX = 0, GridY = 0 };
        geoNode.UpdateWorldPosition();
        gridState.PlacedGeomorphs.Add(geoNode);

        // Generate rooms 0, 1, 2, 3 in the geomorph
        geoNode.GenerateRoom(0);
        geoNode.GenerateRoom(1);
        geoNode.GenerateRoom(2);
        geoNode.GenerateRoom(3);

        // Create a cycle of 4 doors: 0-1, 1-2, 2-3, 3-0
        var door01 = new PlacedDoorNode { Geomorph = geoNode, AreaFrom = 0, AreaTo = 1, Direction = "InZoneArea", WorldX = 20, WorldY = 20 };
        var door12 = new PlacedDoorNode { Geomorph = geoNode, AreaFrom = 1, AreaTo = 2, Direction = "InZoneArea", WorldX = 30, WorldY = 20 };
        var door23 = new PlacedDoorNode { Geomorph = geoNode, AreaFrom = 2, AreaTo = 3, Direction = "InZoneArea", WorldX = 30, WorldY = 30 };
        var door30 = new PlacedDoorNode { Geomorph = geoNode, AreaFrom = 3, AreaTo = 0, Direction = "InZoneArea", WorldX = 20, WorldY = 30 };

        geoNode.Doors.Add(door01);
        geoNode.Doors.Add(door12);
        geoNode.Doors.Add(door23);
        geoNode.Doors.Add(door30);

        gridState.PlacedDoors.Add(door01);
        gridState.PlacedDoors.Add(door12);
        gridState.PlacedDoors.Add(door23);
        gridState.PlacedDoors.Add(door30);

        // Initially no security doors -> all in Zone 0 and connected
        gridState.RecalculateSecurityDoorConstraints();
        Assert.Equal(0, geoNode.GetRoomZone(0));
        Assert.Equal(0, geoNode.GetRoomZone(1));
        Assert.Equal(0, geoNode.GetRoomZone(2));
        Assert.Equal(0, geoNode.GetRoomZone(3));
        Assert.False(door01.IsBlocked);
        Assert.False(door12.IsBlocked);
        Assert.False(door23.IsBlocked);
        Assert.False(door30.IsBlocked);

        // Now set door01 as a Security Door
        door01.IsSecurityDoor = true;
        gridState.RecalculateSecurityDoorConstraints();

        // Area 0 and 3 are in Zone 0 (connected via normal door 3-0)
        Assert.Equal(0, geoNode.GetRoomZone(0));
        Assert.Equal(0, geoNode.GetRoomZone(3));

        // Area 1 and 2 are in Zone 1 (connected via normal door 1-2)
        int zone1 = geoNode.GetRoomZone(1);
        Assert.NotEqual(0, zone1);
        Assert.Equal(zone1, geoNode.GetRoomZone(2));

        // door01 is the single security door connecting Zone 0 and Zone 1
        Assert.False(door01.IsBlocked);
        Assert.True(door01.IsConnected);

        // door12 (in Zone 1) and door30 (in Zone 0) are normal connected doors
        Assert.False(door12.IsBlocked);
        Assert.True(door12.IsConnected);
        Assert.False(door30.IsBlocked);
        Assert.True(door30.IsConnected);

        // door23 connects Area 2 (Zone 1) and Area 3 (Zone 0) without being a security door -> MUST BE BLOCKED!
        Assert.True(door23.IsBlocked);
        Assert.False(door23.IsConnected);

        // Unset security door -> everything becomes Zone 0 and door23 unblocks
        door01.IsSecurityDoor = false;
        gridState.RecalculateSecurityDoorConstraints();
        Assert.False(door23.IsBlocked);
        Assert.True(door23.IsConnected);
    }

    [Fact]
    public void LevelLayoutGridState_AdjacentGeomorphsInDifferentZones_NeverConnectDoors()
    {
        var gridState = new LevelLayoutGridState();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        gridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        var elevator = gridState.PlacedGeomorphs[0];
        Assert.Equal(0, elevator.GetRoomZone(0));

        // 1. Expand North with Security Door -> Geo North is in Zone 1
        var northDoor = gridState.PlacedDoors.First(d => d.Geomorph == elevator && d.Direction == "Forwards");
        var geoNorth = gridState.ExpandFromDoor(northDoor, elevatorPrefab, isSecurityDoor: true);
        Assert.NotNull(geoNorth);
        Assert.Equal(0, geoNorth.GridX);
        Assert.Equal(-1, geoNorth.GridY);
        Assert.NotEqual(0, geoNorth.GetRoomZone(0));
        int northZone = geoNorth.GetRoomZone(0);

        // 2. Expand East from Geo North (normal door) -> Geo NE is in Zone 1
        var geoNorthEastDoor = gridState.PlacedDoors.First(d => d.Geomorph == geoNorth && d.Direction == "Right");
        var geoNE = gridState.ExpandFromDoor(geoNorthEastDoor, elevatorPrefab, isSecurityDoor: false);
        Assert.NotNull(geoNE);
        Assert.Equal(1, geoNE.GridX);
        Assert.Equal(-1, geoNE.GridY);
        Assert.Equal(northZone, geoNE.GetRoomZone(0));

        // 3. Expand East from Elevator (normal door) -> Geo East is in Zone 0
        var elevatorEastDoor = gridState.PlacedDoors.First(d => d.Geomorph == elevator && d.Direction == "Right");
        var geoEast = gridState.ExpandFromDoor(elevatorEastDoor, elevatorPrefab, isSecurityDoor: false);
        Assert.NotNull(geoEast);
        Assert.Equal(1, geoEast.GridX);
        Assert.Equal(0, geoEast.GridY);
        Assert.Equal(0, geoEast.GetRoomZone(0));

        // Now Geo NE (1, -1 in Zone 1) and Geo East (1, 0 in Zone 0) are adjacent!
        // Geo NE's South door (Backwards) and Geo East's North door (Forwards) face each other
        var geoNESouthDoor = gridState.PlacedDoors.First(d => d.Geomorph == geoNE && d.Direction == "Backwards");
        var geoEastNorthDoor = gridState.PlacedDoors.First(d => d.Geomorph == geoEast && d.Direction == "Forwards");

        // Since they are in different zones and not connected by a security door, they must NOT connect and MUST be blocked!
        Assert.False(geoNESouthDoor.IsConnected);
        Assert.False(geoEastNorthDoor.IsConnected);
        Assert.True(geoNESouthDoor.IsBlocked);
        Assert.True(geoEastNorthDoor.IsBlocked);
    }

    [Fact]
    public void LevelLayoutGridState_NewRoomInheritsZone_AndDoorsLeadingToAnotherZoneAreBlocked()
    {
        var gridState = new LevelLayoutGridState();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        gridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        var elevator = gridState.PlacedGeomorphs[0];
        var eastDoor = gridState.PlacedDoors.First(d => d.Direction == "Right");

        // Expand East as a Security Door with multi-room digsite geo
        string digSiteGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        var geoDigSite = gridState.ExpandFromDoor(eastDoor, digSiteGeo, isSecurityDoor: true);
        Assert.NotNull(geoDigSite);

        // When expanding East, the entrance room is Area 2 (West door), placed in Zone 1 (Security Door)
        Assert.True(geoDigSite.IsRoomGenerated(2));
        Assert.Equal(1, geoDigSite.GetRoomZone(2));

        // The West door on Area 2 connects to the elevator East door as the primary Security Door between Zone 0 and Zone 1
        var westDoor = geoDigSite.Doors.First(d => !d.IsInternal && d.Direction == "Left");
        Assert.True(westDoor.IsConnected);
        Assert.True(westDoor.IsSecurityDoor);
        Assert.False(westDoor.IsBlocked);

        // Now generate Area 0 from Area 2
        var doorToArea0 = geoDigSite.Doors.First(d => d.IsInternal && (d.AreaFrom == 0 || d.AreaTo == 0));
        gridState.GenerateRoomFromDoor(doorToArea0);

        // Area 0 inherits the zone of Area 2
        Assert.Equal(geoDigSite.GetRoomZone(2), geoDigSite.GetRoomZone(0));

        // Now generate Area 1 from Area 0
        var doorToArea1 = geoDigSite.Doors.First(d => d.IsInternal && (d.AreaFrom == 1 || d.AreaTo == 1));
        gridState.GenerateRoomFromDoor(doorToArea1);

        // Area 1 inherits the zone of Area 0
        Assert.Equal(geoDigSite.GetRoomZone(0), geoDigSite.GetRoomZone(1));
    }

    [Fact]
    public void LevelLayoutViewModel_OnDoorClicked_BlockedDoor_DoesNotExpandOrGenerate()
    {
        var vm = new LevelLayoutViewModel();
        var blockedDoor = new PlacedDoorNode
        {
            AreaFrom = 0,
            AreaTo = -1,
            IsBlocked = true
        };

        vm.OnDoorClicked(blockedDoor);
        Assert.False(vm.IsPickingGeomorphForDoor);
        Assert.Contains("blocked", vm.StatusText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LevelLayoutGridState_UngeneratedInternalDoors_InNonZeroZone_AreNotBlocked()
    {
        var vm = new LevelLayoutViewModel();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        var elevator = vm.GridState.PlacedGeomorphs[0];
        var eastDoor = vm.GridState.PlacedDoors.First(d => d.Direction == "Right");

        // Expand East across a Security Door (places geomorph in Zone 1, entrance is Area 2)
        string digSiteGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        var geoDigSite = vm.GridState.ExpandFromDoor(eastDoor, digSiteGeo, isSecurityDoor: true);
        Assert.NotNull(geoDigSite);
        Assert.NotEqual(0, geoDigSite.GetRoomZone(2));

        // Verify that internal doors on geoDigSite leading to ungenerated areas (0, 1) are NOT blocked
        var ungeneratedInternalDoors = vm.GridState.PlacedDoors
            .Where(d => d.Geomorph == geoDigSite && d.IsInternal)
            .ToList();
        Assert.NotEmpty(ungeneratedInternalDoors);

        foreach (var door in ungeneratedInternalDoors)
        {
            Assert.False(door.IsBlocked, $"Internal door [Area {door.AreaFrom} <-> Area {door.AreaTo}] should not be blocked before generation.");
            Assert.False(door.IsConnected);

            // Clicking should trigger room expansion
            vm.OnDoorClicked(door);
            Assert.True(vm.IsExpandingRoom);
            vm.CancelRoomExpansion();
        }

        // Generate Area 0 from Area 2
        var doorToArea0 = ungeneratedInternalDoors.First(d => d.AreaFrom == 0 || d.AreaTo == 0);
        vm.OnDoorClicked(doorToArea0);
        Assert.True(vm.IsExpandingRoom);
        bool confirmed = vm.ConfirmRoomExpansion();
        Assert.True(confirmed);
        Assert.True(geoDigSite.IsRoomGenerated(0));

        // Verify remaining ungenerated internal doors (Areas 1, 3) are STILL not blocked
        var remainingUngenerated = vm.GridState.PlacedDoors
            .Where(d => d.Geomorph == geoDigSite && d.IsInternal && (!geoDigSite.IsRoomGenerated(d.AreaFrom) || !geoDigSite.IsRoomGenerated(d.AreaTo)))
            .ToList();
        Assert.NotEmpty(remainingUngenerated);
        foreach (var door in remainingUngenerated)
        {
            Assert.False(door.IsBlocked, $"Internal door [Area {door.AreaFrom} <-> Area {door.AreaTo}] should remain unblocked.");
        }
    }

    [Fact]
    public void LevelLayoutGridState_GridSize_AndShrinkWarning_WorkCorrectly()
    {
        var gridState = new LevelLayoutGridState();
        gridState.GridSize = 40;
        gridState.CellDimension = 64.0;

        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        gridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        Assert.False(gridState.HasGridSizeWarning);

        // Expand East 3 times -> placing geos at (1, 0), (2, 0), (3, 0)
        var door0 = gridState.PlacedDoors.First(d => d.Geomorph.GridX == 0 && d.Direction == "Right");
        var geo1 = gridState.ExpandFromDoor(door0, elevatorPrefab, false);
        Assert.NotNull(geo1);

        var door1 = gridState.PlacedDoors.First(d => d.Geomorph.GridX == 1 && d.Direction == "Right");
        var geo2 = gridState.ExpandFromDoor(door1, elevatorPrefab, false);
        Assert.NotNull(geo2);

        var door2 = gridState.PlacedDoors.First(d => d.Geomorph.GridX == 2 && d.Direction == "Right");
        var geo3 = gridState.ExpandFromDoor(door2, elevatorPrefab, false);
        Assert.NotNull(geo3);

        // Total layout width is 4 cells (from minX=0 to maxX=3)
        var bounds = gridState.GetLayoutBounds();
        Assert.Equal(4, bounds.width);
        Assert.Equal(1, bounds.height);
        Assert.False(gridState.HasGridSizeWarning);

        // Shrink grid size to 3 (which is less than layout width of 4)
        gridState.GridSize = 3;
        Assert.True(gridState.HasGridSizeWarning);
        Assert.Contains("exceed the grid size", gridState.GridSizeWarningMessage);

        // Expand grid size back to 10
        gridState.GridSize = 10;
        Assert.False(gridState.HasGridSizeWarning);
    }

    [Fact]
    public void ComplexResourceSetsViewModel_GridSizeWarning_NotifiesWhenGridSizeIsInvalid()
    {
        var block = new ComplexResourceSetBlock
        {
            Name = "Mining Block",
            PersistentId = 1,
            LevelGenConfig = new LevelGenConfig
            {
                GridSize = 40,
                CellDimension = 64
            }
        };

        var vm = new ComplexResourceSetsViewModel(new List<ComplexResourceSetBlock> { block });
        vm.SelectedBlock = block;

        Assert.False(vm.HasGridSizeWarning);

        block.LevelGenConfig.GridSize = 0;
        Assert.True(vm.HasGridSizeWarning);
        Assert.Contains("at least 1", vm.GridSizeWarningMessage);

        block.LevelGenConfig.GridSize = 30;
        Assert.False(vm.HasGridSizeWarning);
    }

    [Fact]
    public void LevelLayoutViewModel_DoorOptions_CanExpandAsSecondaryAndOverloadDoor_AndEnforcesLimit()
    {
        var vm = new LevelLayoutViewModel();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);
        var tile = ExpandNonSpawnTile(vm, elevatorPrefab);

        Assert.True(vm.CanAddSecondaryDoor);
        Assert.True(vm.CanAddOverloadDoor);
        Assert.False(vm.GridState.HasSecondaryDoor);
        Assert.False(vm.GridState.HasOverloadDoor);

        var rightDoor = tile.Doors.First(d => d.Direction == "Right");
        vm.OpenDoorExpansionDialog(rightDoor);

        Assert.True(vm.IsPickingGeomorphForDoor);
        Assert.True(vm.CanAddSecondaryDoor);
        Assert.True(vm.CanAddOverloadDoor);
        Assert.True(vm.IsExpansionRoomDoor);

        // Select Secondary Door
        vm.IsExpansionSecondaryDoor = true;
        Assert.Equal(DoorType.SecondaryDoor, vm.SelectedExpansionDoorType);
        bool confirmed = vm.ConfirmDoorExpansion();
        Assert.True(confirmed);

        Assert.True(rightDoor.IsSecondaryDoor);
        Assert.Equal("#FFA200", rightDoor.DoorBrush);
        Assert.Contains("[Secondary Door]", rightDoor.TooltipText);
        Assert.True(vm.GridState.HasSecondaryDoor);
        Assert.False(vm.CanAddSecondaryDoor);
        Assert.True(vm.CanAddOverloadDoor);

        // Try expanding North door as another Secondary Door
        var northDoor = tile.Doors.First(d => d.Direction == "Forwards" && !d.IsConnected);
        vm.OpenDoorExpansionDialog(northDoor);
        Assert.False(vm.CanAddSecondaryDoor);
        Assert.True(vm.CanAddOverloadDoor);

        // Attempting to force secondary door should fail validation
        vm.SelectedExpansionDoorType = DoorType.SecondaryDoor;
        bool failConfirm = vm.ConfirmDoorExpansion();
        Assert.False(failConfirm);
        Assert.Contains("Secondary Door has already been added", vm.ExpansionErrorMessage);

        // Now select Overload Door instead
        vm.IsExpansionOverloadDoor = true;
        Assert.Equal(DoorType.OverloadDoor, vm.SelectedExpansionDoorType);
        bool overloadConfirmed = vm.ConfirmDoorExpansion();
        Assert.True(overloadConfirmed);

        Assert.True(northDoor.IsOverloadDoor);
        Assert.Equal("#00F2FF", northDoor.DoorBrush);
        Assert.Contains("[Overload Door]", northDoor.TooltipText);
        Assert.True(vm.GridState.HasOverloadDoor);
        Assert.False(vm.CanAddOverloadDoor);
        Assert.False(vm.CanAddSecondaryDoor);
    }

    [Fact]
    public void LevelLayoutViewModel_RoomExpansion_CanExpandAsSecondaryAndOverloadDoor_AndEnforcesLimit()
    {
        var vm = new LevelLayoutViewModel();
        string multiAreaGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        InitializeNonSpawnTile(vm, multiAreaGeo);

        var internalDoor1 = vm.GridState.PlacedDoors.First(d => d.IsInternal && (d.AreaFrom == 1 || d.AreaTo == 1));
        var internalDoor2 = vm.GridState.PlacedDoors.First(d => d.IsInternal && (d.AreaFrom == 2 || d.AreaTo == 2));

        Assert.True(vm.CanAddSecondaryDoor);
        Assert.True(vm.CanAddOverloadDoor);

        // Expand Room 1 as Secondary Door
        vm.OpenRoomExpansionDialog(internalDoor1);
        Assert.True(vm.CanAddSecondaryDoor);
        Assert.True(vm.CanAddOverloadDoor);
        Assert.True(vm.IsRoomExpansionRoomDoor);

        vm.IsRoomExpansionSecondaryDoor = true;
        Assert.Equal(DoorType.SecondaryDoor, vm.SelectedRoomExpansionDoorType);
        bool confirmed1 = vm.ConfirmRoomExpansion();
        Assert.True(confirmed1);

        Assert.True(internalDoor1.IsSecondaryDoor);
        Assert.Equal("#FFA200", internalDoor1.DoorBrush);
        Assert.True(vm.GridState.HasSecondaryDoor);
        Assert.False(vm.CanAddSecondaryDoor);

        // Try expanding Room 2 as Secondary Door -> fails
        vm.OpenRoomExpansionDialog(internalDoor2);
        Assert.False(vm.CanAddSecondaryDoor);
        vm.SelectedRoomExpansionDoorType = DoorType.SecondaryDoor;
        bool failedConfirm = vm.ConfirmRoomExpansion();
        Assert.False(failedConfirm);
        Assert.Contains("Secondary Door has already been added", vm.RoomExpansionErrorMessage);

        // Select Overload Door instead -> succeeds
        vm.IsRoomExpansionOverloadDoor = true;
        bool confirmed2 = vm.ConfirmRoomExpansion();
        Assert.True(confirmed2);

        Assert.True(internalDoor2.IsOverloadDoor);
        Assert.Equal("#00F2FF", internalDoor2.DoorBrush);
        Assert.True(vm.GridState.HasOverloadDoor);
        Assert.False(vm.CanAddOverloadDoor);
    }

    [Fact]
    public void PlacedDoorNode_GeomorphAndRoomDoors_LookIdenticalAndColorByExpansionState()
    {
        var vm = new LevelLayoutViewModel();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        string multiAreaGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        var rightDoor = vm.GridState.PlacedDoors.First(d => d.Direction == "Right" && !d.IsConnected);
        Assert.False(rightDoor.IsInternal);
        Assert.Equal("#FFFF00", rightDoor.DoorBrush); // Yellow when unexpanded

        // Expand elevator right door with another elevator geomorph (1x1 with 4 external doors in Room 0)
        var placedGeo = vm.GridState.ExpandFromDoor(rightDoor, elevatorPrefab, DoorType.RoomDoor);
        Assert.NotNull(placedGeo);

        // Expanded geomorph door is now connected -> purple
        Assert.True(rightDoor.IsConnected);
        Assert.Equal("#9D00FF", rightDoor.DoorBrush);

        // Now expand from the new geomorph's east door into a multi-room geomorph
        var newGeoEastDoor = placedGeo.Doors.First(d => d.Direction == "Right" && !d.IsConnected);
        var multiGeo = vm.GridState.ExpandFromDoor(newGeoEastDoor, multiAreaGeo, DoorType.RoomDoor);
        Assert.NotNull(multiGeo);

        // Find an unexpanded internal room door inside the multi-room geomorph
        var internalRoomDoor = vm.GridState.PlacedDoors.First(d => d.IsInternal && !d.IsConnected);
        Assert.True(internalRoomDoor.IsInternal);

        // Unexpanded room door looks identical to unexpanded geomorph door: same dimensions (4.0 x 1.5) and yellow (#FFFF00)
        Assert.Equal(rightDoor.DoorWidth, internalRoomDoor.DoorWidth);
        Assert.Equal(rightDoor.DoorHeight, internalRoomDoor.DoorHeight);
        Assert.Equal("#FFFF00", internalRoomDoor.DoorBrush);

        // Expand the room door
        vm.OpenRoomExpansionDialog(internalRoomDoor);
        bool expandedRoom = vm.ConfirmRoomExpansion();
        Assert.True(expandedRoom);

        // Once expanded/connected, the room door turns purple (#9D00FF) and still has identical dimensions
        Assert.True(internalRoomDoor.IsConnected);
        Assert.Equal("#9D00FF", internalRoomDoor.DoorBrush);
        Assert.Equal(rightDoor.DoorWidth, internalRoomDoor.DoorWidth);
        Assert.Equal(rightDoor.DoorHeight, internalRoomDoor.DoorHeight);

        // Backend functionality remains differentiated
        Assert.True(internalRoomDoor.IsInternal);
        Assert.False(rightDoor.IsInternal);
    }

    [Fact]
    public void Doors_WhenRoomGeneratedOnBothSides_SameZone_MarkedAsExpanded_EvenIfNotDirectlyExpandedDoor()
    {
        var vm = new LevelLayoutViewModel();
        string multiAreaGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        vm.GridState.InitializeStartingTile(multiAreaGeo, 0, 0);

        var geo = vm.GridState.PlacedGeomorphs[0];
        Assert.True(geo.IsRoomGenerated(0));
        Assert.False(geo.IsRoomGenerated(1));
        Assert.False(geo.IsRoomGenerated(2));

        var door0To1 = vm.GridState.PlacedDoors.First(d => d.IsInternal && (d.AreaFrom == 0 && d.AreaTo == 1 || d.AreaFrom == 1 && d.AreaTo == 0));
        var door0To2 = vm.GridState.PlacedDoors.First(d => d.IsInternal && (d.AreaFrom == 0 && d.AreaTo == 2 || d.AreaFrom == 2 && d.AreaTo == 0));

        // Initially both doors are unexpanded (yellow)
        Assert.False(door0To1.IsConnected);
        Assert.False(door0To1.IsBlocked);
        Assert.Equal("#FFFF00", door0To1.DoorBrush);

        Assert.False(door0To2.IsConnected);
        Assert.False(door0To2.IsBlocked);
        Assert.Equal("#FFFF00", door0To2.DoorBrush);

        // Step 1: Expand Room 1 from door0To1 as a normal Room Door
        vm.OpenRoomExpansionDialog(door0To1);
        bool expanded1 = vm.ConfirmRoomExpansion();
        Assert.True(expanded1);
        Assert.True(geo.IsRoomGenerated(1));

        // door0To1 is now connected (purple)
        Assert.True(door0To1.IsConnected);
        Assert.False(door0To1.IsBlocked);
        Assert.Equal("#9D00FF", door0To1.DoorBrush);

        // door0To2 is still unexpanded (Area 2 is not generated yet)
        Assert.False(door0To2.IsConnected);
        Assert.False(door0To2.IsBlocked);
        Assert.Equal("#FFFF00", door0To2.DoorBrush);

        // Find internal door between Area 1 and Area 2
        var door1To2 = vm.GridState.PlacedDoors.First(d => d.IsInternal && (d.AreaFrom == 1 && d.AreaTo == 2 || d.AreaFrom == 2 && d.AreaTo == 1));
        Assert.False(door1To2.IsConnected);
        Assert.False(door1To2.IsBlocked);
        Assert.Equal("#FFFF00", door1To2.DoorBrush);

        // Step 2: Expand Room 2 from door1To2 as a normal Room Door (NOT door0To2)
        vm.OpenRoomExpansionDialog(door1To2);
        bool expanded2 = vm.ConfirmRoomExpansion();
        Assert.True(expanded2);
        Assert.True(geo.IsRoomGenerated(2));

        // door1To2 is connected (purple)
        Assert.True(door1To2.IsConnected);
        Assert.False(door1To2.IsBlocked);
        Assert.Equal("#9D00FF", door1To2.DoorBrush);

        // All 3 rooms are in the same zone (Zone 0)
        Assert.Equal(0, geo.GetRoomZone(0));
        Assert.Equal(0, geo.GetRoomZone(1));
        Assert.Equal(0, geo.GetRoomZone(2));

        // Crucial requirement check: door0To2 was NOT the door that was expanded,
        // but now rooms on both sides (Area 0 and Area 2) have been generated in the same zone.
        // It must now be marked as expanded (connected, purple)!
        Assert.True(door0To2.IsConnected);
        Assert.False(door0To2.IsBlocked);
        Assert.Equal("#9D00FF", door0To2.DoorBrush);
    }

    [Fact]
    public void Doors_WhenRoomGeneratedOnBothSides_DifferentZones_MarkedAsBlocked_AndSecondaryOverloadAreZoneSeparators()
    {
        var vm = new LevelLayoutViewModel();
        string multiAreaGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        var geo = InitializeNonSpawnTile(vm, multiAreaGeo);
        var door0To1 = vm.GridState.PlacedDoors.First(d => d.IsInternal && (d.AreaFrom == 0 && d.AreaTo == 1 || d.AreaFrom == 1 && d.AreaTo == 0));
        var door0To2 = vm.GridState.PlacedDoors.First(d => d.IsInternal && (d.AreaFrom == 0 && d.AreaTo == 2 || d.AreaFrom == 2 && d.AreaTo == 0));

        // Expand Room 1 from door0To1 as a Secondary Door (Zone separator)
        vm.OpenRoomExpansionDialog(door0To1);
        vm.IsRoomExpansionSecondaryDoor = true;
        bool expanded1 = vm.ConfirmRoomExpansion();
        Assert.True(expanded1);

        // Area 0 is in Main Sector Zone 0, Area 1 is in Secondary Sector Zone 0 (Secondary Door separated sectors)
        Assert.Equal(0, geo.GetRoomZone(0));
        Assert.Equal(SectorType.Secondary, geo.GetRoomSector(1));
        Assert.Equal(0, geo.GetRoomZone(1));
        int secondaryZone = geo.GetRoomZone(1);

        Assert.True(door0To1.IsConnected);
        Assert.True(door0To1.IsSecondaryDoor);
        Assert.Equal("#FFA200", door0To1.DoorBrush);

        // Find internal door between Area 1 and Area 2, expand as standard Room Door
        var door1To2 = vm.GridState.PlacedDoors.First(d => d.IsInternal && (d.AreaFrom == 1 && d.AreaTo == 2 || d.AreaFrom == 2 && d.AreaTo == 1));
        vm.OpenRoomExpansionDialog(door1To2);
        bool expanded2 = vm.ConfirmRoomExpansion();
        Assert.True(expanded2);

        // Area 2 is in the same zone as Area 1 (Zone 1)
        Assert.Equal(secondaryZone, geo.GetRoomZone(2));

        // door1To2 is connected within Zone 1
        Assert.True(door1To2.IsConnected);
        Assert.Equal("#9D00FF", door1To2.DoorBrush);

        // Crucial requirement check: door0To2 has Area 0 (Zone 0) on one side and Area 2 (Zone 1) on the other.
        // Since both sides are generated and they are in different zones without being the designated zone separator,
        // door0To2 MUST be marked as BLOCKED (grey, not connected)!
        Assert.False(door0To2.IsConnected);
        Assert.True(door0To2.IsBlocked);
        Assert.Equal("#757575", door0To2.DoorBrush);
        Assert.Contains("Blocked by Zone", door0To2.TooltipText);
    }

    [Fact]
    public void Doors_ExternalFacingDoors_ConnectedWhenSameZone_AndBlockedWhenDifferentZones()
    {
        var vm = new LevelLayoutViewModel();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        // Create a 2x2 loop of 1x1 geomorphs:
        // (0,0) [Elevator, Zone 0] -> expands East to (1,0) [Zone 0]
        // (1,0) -> expands North to (1,-1) [Overload Door -> Zone 1]
        // (1,-1) -> expands West to (0,-1) [Zone 1]
        // Now (0,-1) [Zone 1] faces (0,0) [Zone 0] on South/North boundary!

        // 1. Expand East from (0,0) as Room Door
        var eastDoor00 = vm.GridState.PlacedDoors.First(d => d.Geomorph.GridX == 0 && d.Geomorph.GridY == 0 && d.Direction == "Right");
        var geo10 = vm.GridState.ExpandFromDoor(eastDoor00, elevatorPrefab, DoorType.RoomDoor);
        Assert.NotNull(geo10);
        Assert.Equal(0, geo10.GetRoomZone(0));

        // 2. Expand North from (1,0) as Overload Door (Zone separator)
        var northDoor10 = vm.GridState.PlacedDoors.First(d => d.Geomorph.GridX == 1 && d.Geomorph.GridY == 0 && d.Direction == "Forwards");
        var geo1neg1 = vm.GridState.ExpandFromDoor(northDoor10, elevatorPrefab, DoorType.OverloadDoor);
        Assert.NotNull(geo1neg1);
        Assert.Equal(SectorType.Overload, geo1neg1.GetRoomSector(0));
        Assert.Equal(0, geo1neg1.GetRoomZone(0));
        int overloadZone = geo1neg1.GetRoomZone(0);
        Assert.True(northDoor10.IsOverloadDoor);

        // 3. Expand West from (1,-1) as Room Door
        var westDoor1neg1 = vm.GridState.PlacedDoors.First(d => d.Geomorph.GridX == 1 && d.Geomorph.GridY == -1 && d.Direction == "Left");
        var geo0neg1 = vm.GridState.ExpandFromDoor(westDoor1neg1, elevatorPrefab, DoorType.RoomDoor);
        Assert.NotNull(geo0neg1);
        Assert.Equal(overloadZone, geo0neg1.GetRoomZone(0));

        // Now (0,-1) [Zone 1] has a South (Backwards) door facing (0,0) [Zone 0]'s North (Forwards) door!
        var southDoor0neg1 = vm.GridState.PlacedDoors.First(d => d.Geomorph.GridX == 0 && d.Geomorph.GridY == -1 && d.Direction == "Backwards");
        var northDoor00 = vm.GridState.PlacedDoors.First(d => d.Geomorph.GridX == 0 && d.Geomorph.GridY == 0 && d.Direction == "Forwards");

        // Both sides are generated (Room 0 on (0,-1) is generated, Room 0 on (0,0) is generated).
        // Since (0,-1) is in Zone 1 (Overload) and (0,0) is in Zone 0, and this doorway is NOT the designated primary overload door:
        // Both doors must be marked as BLOCKED!
        Assert.False(southDoor0neg1.IsConnected);
        Assert.True(southDoor0neg1.IsBlocked);
        Assert.Equal("#757575", southDoor0neg1.DoorBrush);

        Assert.False(northDoor00.IsConnected);
        Assert.True(northDoor00.IsBlocked);
        Assert.Equal("#757575", northDoor00.DoorBrush);
    }

    [Fact]
    public void GeomorphExpansion_AutomaticallyExpandsConnectingEntranceRoom_AndMarksSourceDoorAsExpanded_InAllDirections()
    {
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        string multiAreaGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";

        // In digSiteGeo:
        // Area 0 contains Backwards (-Z / South) door
        // Area 1 contains Forwards (+Z / North) door
        // Area 2 contains Left (-X / West) door
        // Area 3 contains Right (+X / East) door

        // 1. Expand North from elevator:
        // Target is (0, -1). Facing door on digSiteGeo is Backwards (South) door -> located in Area 0!
        {
            var vm = new LevelLayoutViewModel();
            vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);
            var northDoor = vm.GridState.PlacedDoors.First(d => d.Direction == "Forwards");

            var newGeo = vm.GridState.ExpandFromDoor(northDoor, multiAreaGeo, DoorType.RoomDoor);
            Assert.NotNull(newGeo);

            Assert.True(northDoor.IsConnected);
            Assert.Equal("#9D00FF", northDoor.DoorBrush);
            Assert.True(newGeo.IsRoomGenerated(0));
            Assert.False(newGeo.IsRoomGenerated(1));
            Assert.False(newGeo.IsRoomGenerated(2));
            Assert.False(newGeo.IsRoomGenerated(3));
        }

        // 2. Expand South from elevator:
        // Target is (0, 1). Facing door on digSiteGeo is Forwards (North) door -> located in Area 1!
        {
            var vm = new LevelLayoutViewModel();
            vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);
            var southDoor = vm.GridState.PlacedDoors.First(d => d.Direction == "Backwards");

            var newGeo = vm.GridState.ExpandFromDoor(southDoor, multiAreaGeo, DoorType.RoomDoor);
            Assert.NotNull(newGeo);

            Assert.True(southDoor.IsConnected);
            Assert.Equal("#9D00FF", southDoor.DoorBrush);
            Assert.True(newGeo.IsRoomGenerated(1)); // Area 1 automatically generated!
            Assert.False(newGeo.IsRoomGenerated(0));
            Assert.False(newGeo.IsRoomGenerated(2));
            Assert.False(newGeo.IsRoomGenerated(3));
        }

        // 3. Expand East from elevator:
        // Target is (1, 0). Facing door on digSiteGeo is Left (West) door -> located in Area 2!
        {
            var vm = new LevelLayoutViewModel();
            vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);
            var eastDoor = vm.GridState.PlacedDoors.First(d => d.Direction == "Right");

            var newGeo = vm.GridState.ExpandFromDoor(eastDoor, multiAreaGeo, DoorType.RoomDoor);
            Assert.NotNull(newGeo);

            Assert.True(eastDoor.IsConnected);
            Assert.Equal("#9D00FF", eastDoor.DoorBrush);
            Assert.True(newGeo.IsRoomGenerated(2)); // Area 2 automatically generated!
            Assert.False(newGeo.IsRoomGenerated(0));
            Assert.False(newGeo.IsRoomGenerated(1));
            Assert.False(newGeo.IsRoomGenerated(3));
        }

        // 4. Expand West from elevator:
        // Target is (-1, 0). Facing door on digSiteGeo is Right (East) door -> located in Area 3!
        {
            var vm = new LevelLayoutViewModel();
            vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);
            var westDoor = vm.GridState.PlacedDoors.First(d => d.Direction == "Left");

            var newGeo = vm.GridState.ExpandFromDoor(westDoor, multiAreaGeo, DoorType.RoomDoor);
            Assert.NotNull(newGeo);

            Assert.True(westDoor.IsConnected);
            Assert.Equal("#9D00FF", westDoor.DoorBrush);
            Assert.True(newGeo.IsRoomGenerated(3)); // Area 3 automatically generated!
            Assert.False(newGeo.IsRoomGenerated(0));
            Assert.False(newGeo.IsRoomGenerated(1));
            Assert.False(newGeo.IsRoomGenerated(2));
        }
    }

    [Fact]
    public void GetValidRotationsForGeomorph_FiltersRotationsBasedOnDoorAlignment()
    {
        var gridState = new LevelLayoutGridState();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        gridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        var rightDoor = gridState.PlacedDoors.First(d => d.Direction == "Right");
        var northDoor = gridState.PlacedDoors.First(d => d.Direction == "Forwards");
        var southDoor = gridState.PlacedDoors.First(d => d.Direction == "Backwards");
        var westDoor = gridState.PlacedDoors.First(d => d.Direction == "Left");

        // Elevator shaft has 4 external doors in all 4 directions -> all 4 rotations are valid from any expanding door
        var elevatorRotations = gridState.GetValidRotationsForGeomorph(rightDoor, elevatorPrefab);
        Assert.Equal(4, elevatorRotations.Count);
        Assert.Contains(0.0, elevatorRotations);
        Assert.Contains(90.0, elevatorRotations);
        Assert.Contains(180.0, elevatorRotations);
        Assert.Contains(270.0, elevatorRotations);

        // Digsite AS 01 has external doors on its unrotated sides:
        // Area 0: Backwards (South, z = -32)
        // Area 1: Forwards (North, z = +32)
        // Area 2: Left (West, x = -32)
        // Area 3: Right (East, x = +32)
        string digSiteGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        var digsiteRotations = gridState.GetValidRotationsForGeomorph(rightDoor, digSiteGeo);
        Assert.Equal(4, digsiteRotations.Count); // Has doors in all 4 directions as well
    }

    [Fact]
    public void GetValidRotationsForGeomorph_SingleDoorTile_ReturnsOnlyRotationFacingSourceDoor()
    {
        var gridState = new LevelLayoutGridState();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        gridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        var rightDoor = gridState.PlacedDoors.First(d => d.Direction == "Right");
        var northDoor = gridState.PlacedDoors.First(d => d.Direction == "Forwards");
        var southDoor = gridState.PlacedDoors.First(d => d.Direction == "Backwards");
        var westDoor = gridState.PlacedDoors.First(d => d.Direction == "Left");

        // Single North-door metadata (Z = 32 -> LocalY = -32 at 0°):
        string singleDoorPrefab = "test/single_north_door.prefab";
        var singleNorthMetadata = new GeomorphMetadata
        {
            GeoAssetLink = singleDoorPrefab,
            AreaDatas = new List<AreaData>
            {
                new AreaData
                {
                    ExpanderDatas = new List<ExpanderData>
                    {
                        new ExpanderData
                        {
                            AreaTo = -1,
                            Direction = "Forwards",
                            YAngle = 0,
                            ExpanderPosition = new ExpanderPosition { X = 0, Y = 0, Z = 32 }
                        }
                    }
                }
            }
        };
        GeomorphMetadataService.RegisterMetadata(singleDoorPrefab, singleNorthMetadata);

        // Expanding East (into 1, 0): connecting door must be at West (-X, localX = -32, localY = 0)
        // Original North door (0, -32) rotated 270° clockwise becomes (-32, 0)
        var eastRotations = gridState.GetValidRotationsForGeomorph(rightDoor, singleDoorPrefab);
        Assert.Single(eastRotations);
        Assert.Equal(270.0, eastRotations[0]);

        // Expanding South (into 0, 1): connecting door must be at North (+Z, localX = 0, localY = -32)
        // Original North door (0, -32) at 0° is (0, -32)
        var southRotations = gridState.GetValidRotationsForGeomorph(southDoor, singleDoorPrefab);
        Assert.Single(southRotations);
        Assert.Equal(0.0, southRotations[0]);

        // Expanding West (into -1, 0): connecting door must be at East (+X, localX = 32, localY = 0)
        // Original North door (0, -32) rotated 90° clockwise becomes (32, 0)
        var westRotations = gridState.GetValidRotationsForGeomorph(westDoor, singleDoorPrefab);
        Assert.Single(westRotations);
        Assert.Equal(90.0, westRotations[0]);

        // Expanding North (into 0, -1): connecting door must be at South (-Z, localX = 0, localY = 32)
        // Original North door (0, -32) rotated 180° clockwise becomes (0, 32)
        var northRotations = gridState.GetValidRotationsForGeomorph(northDoor, singleDoorPrefab);
        Assert.Single(northRotations);
        Assert.Equal(180.0, northRotations[0]);
    }

    [Fact]
    public void LevelLayoutViewModel_RotationSelection_LimitsOptionsAndAppliesRotation()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Mining Complex",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab" }
            },
            GeomorphTiles_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab" }
            }
        };

        var level = new LevelLayoutBlock
        {
            Name = "Mining Level",
            PersistentId = 10,
            ComplexResourceSet = 1,
            ElevatorTile = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab"
        };

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });

        var eastDoor = vm.GridState.PlacedDoors.First(d => d.Direction == "Right");
        vm.OpenDoorExpansionDialog(eastDoor);

        Assert.True(vm.IsPickingGeomorphForDoor);
        Assert.True(vm.HasAvailableRotations);
        Assert.NotEmpty(vm.AvailableExpansionRotations);
        Assert.NotNull(vm.SelectedExpansionRotation);

        // Pick 90° rotation
        var rot90 = vm.AvailableExpansionRotations.FirstOrDefault(r => r.RotationAngle == 90.0);
        Assert.NotNull(rot90);
        vm.SelectedExpansionRotation = rot90;

        bool success = vm.ConfirmDoorExpansion();
        Assert.True(success);
        Assert.False(vm.IsPickingGeomorphForDoor);

        var placed = vm.GridState.GetGeomorphAt(1, 0);
        Assert.NotNull(placed);
        Assert.Equal(90.0, placed.RotationAngle);
    }

    [Fact]
    public void LevelLayoutGridState_ExpandWithRotation_RotatesDoorsAndGeometryProperly()
    {
        var gridState = new LevelLayoutGridState();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        gridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        var rightDoor = gridState.PlacedDoors.First(d => d.Direction == "Right");

        // Expand East into (1, 0) with 90° rotation
        var newGeo = gridState.ExpandFromDoor(rightDoor, elevatorPrefab, DoorType.RoomDoor, rotationAngle: 90.0);
        Assert.NotNull(newGeo);
        Assert.Equal(90.0, newGeo.RotationAngle);

        // Elevator shaft doors at 0°:
        // Forwards (0°): LocalX = 0, LocalY = -32
        // Right (90°): LocalX = 32, LocalY = 0
        // Backwards (180°): LocalX = 0, LocalY = 32
        // Left (270°): LocalX = -32, LocalY = 0

        // At 90° clockwise rotation:
        // Forwards -> LocalX = 32, LocalY = 0 (Facing East / Right, Angle = 90°)
        // Right -> LocalX = 0, LocalY = 32 (Facing South / Backwards, Angle = 180°)
        // Backwards -> LocalX = -32, LocalY = 0 (Facing West / Left, Angle = 270°) -> connects to rightDoor at (64, 32)!
        // Left -> LocalX = 0, LocalY = -32 (Facing North / Forwards, Angle = 0°)

        var connectingDoor = newGeo.Doors.FirstOrDefault(d => Math.Abs(d.WorldX - 64.0) < 1.0 && Math.Abs(d.WorldY - 32.0) < 1.0);
        Assert.NotNull(connectingDoor);
        Assert.True(connectingDoor.IsConnected);
        Assert.Equal(270.0, connectingDoor.RotationAngle, precision: 1);
        Assert.Equal(rightDoor, connectingDoor.ConnectedDoor);
    }

    [Fact]
    public void PlacedDoorNode_MainDoor_PropertiesAndBrush()
    {
        var door = new PlacedDoorNode
        {
            IsConnected = true
        };

        door.IsMainDoor = true;
        Assert.True(door.IsMainDoor);
        Assert.Equal(DoorType.MainDoor, door.DoorType);
        Assert.True(door.IsZoneBoundary);
        Assert.Equal("#CCCCCC", door.DoorBrush);
        Assert.Contains("[Main Door]", door.TooltipText);

        // Setting another door type should clear IsMainDoor
        door.IsSecondaryDoor = true;
        Assert.False(door.IsMainDoor);
        Assert.True(door.IsSecondaryDoor);
        Assert.Equal(DoorType.SecondaryDoor, door.DoorType);

        // Setting back via DoorType
        door.DoorType = DoorType.MainDoor;
        Assert.True(door.IsMainDoor);
        Assert.False(door.IsSecondaryDoor);
        Assert.Equal("#CCCCCC", door.DoorBrush);
    }

    [Fact]
    public void LevelLayoutViewModel_MainDoor_AllowsMultipleMainDoors()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Mining Complex",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab" }
            },
            GeomorphTiles_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab" }
            }
        };

        var level = new LevelLayoutBlock
        {
            Name = "Mining Level",
            PersistentId = 10,
            ComplexResourceSet = 1,
            ElevatorTile = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab"
        };

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });
        var tile = ExpandNonSpawnTile(vm, level.ElevatorTile);

        // First Main Door expansion to the East
        var eastDoor = tile.Doors.First(d => d.Direction == "Right");
        vm.OpenDoorExpansionDialog(eastDoor);
        Assert.True(vm.IsPickingGeomorphForDoor);

        vm.IsExpansionMainDoor = true;
        Assert.Equal(DoorType.MainDoor, vm.SelectedExpansionDoorType);

        bool success1 = vm.ConfirmDoorExpansion();
        Assert.True(success1);
        Assert.True(eastDoor.IsMainDoor);
        Assert.Equal("#CCCCCC", eastDoor.DoorBrush);

        // Second Main Door expansion to the West (multiple Main doors allowed!)
        var westDoor = tile.Doors.First(d => d.Direction == "Left");
        vm.OpenDoorExpansionDialog(westDoor);
        Assert.True(vm.IsPickingGeomorphForDoor);

        vm.IsExpansionMainDoor = true;
        bool success2 = vm.ConfirmDoorExpansion();
        Assert.True(success2);
        Assert.True(westDoor.IsMainDoor);
        Assert.Equal("#CCCCCC", westDoor.DoorBrush);

        // Count main doors in the grid
        int mainDoorCount = vm.GridState.PlacedDoors.Count(d => d.IsMainDoor);
        Assert.True(mainDoorCount >= 2);
    }

    [Fact]
    public void LevelLayoutViewModel_RoomExpansion_SupportsMainDoor()
    {
        var vm = new LevelLayoutViewModel();
        string multiAreaPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        InitializeNonSpawnTile(vm, multiAreaPrefab);

        var internalDoor = vm.GridState.PlacedDoors.FirstOrDefault(d => d.IsInternal && !d.IsConnected);
        Assert.NotNull(internalDoor);

        vm.OpenRoomExpansionDialog(internalDoor);
        Assert.True(vm.IsExpandingRoom);

        vm.IsRoomExpansionMainDoor = true;
        Assert.Equal(DoorType.MainDoor, vm.SelectedRoomExpansionDoorType);

        bool result = vm.ConfirmRoomExpansion();
        Assert.True(result);
        Assert.True(internalDoor.IsMainDoor);
        Assert.Equal("#CCCCCC", internalDoor.DoorBrush);
        Assert.Contains("Main Door", vm.StatusText);
    }

    [Fact]
    public void LevelLayoutBlock_SectorSettings_DefaultsAndClone()
    {
        var block = new LevelLayoutBlock
        {
            Name = "Sector Test Level",
            PersistentId = 50
        };

        // Defaults
        Assert.NotNull(block.MainSector);
        Assert.NotNull(block.SecondarySector);
        Assert.NotNull(block.OverloadSector);
        Assert.Equal(1.0, block.MainSector.ArtifactAmountMultiplier);
        Assert.Equal(1.0, block.SecondarySector.ArtifactAmountMultiplier);
        Assert.Equal(1.0, block.OverloadSector.ArtifactAmountMultiplier);

        // GetSectorSettings helper
        Assert.Same(block.MainSector, block.GetSectorSettings(SectorType.Main));
        Assert.Same(block.SecondarySector, block.GetSectorSettings(SectorType.Secondary));
        Assert.Same(block.OverloadSector, block.GetSectorSettings(SectorType.Overload));

        // Modify values
        block.MainSector.ArtifactAmountMultiplier = 0.5;
        block.SecondarySector.ArtifactAmountMultiplier = 1.8;
        block.OverloadSector.ArtifactAmountMultiplier = 2.2;

        // Clone
        var clone = block.Clone();
        Assert.NotSame(block.MainSector, clone.MainSector);
        Assert.NotSame(block.SecondarySector, clone.SecondarySector);
        Assert.NotSame(block.OverloadSector, clone.OverloadSector);

        Assert.Equal(0.5, clone.MainSector.ArtifactAmountMultiplier);
        Assert.Equal(1.8, clone.SecondarySector.ArtifactAmountMultiplier);
        Assert.Equal(2.2, clone.OverloadSector.ArtifactAmountMultiplier);

        // Modify clone should not affect original
        clone.MainSector.ArtifactAmountMultiplier = 3.0;
        Assert.Equal(0.5, block.MainSector.ArtifactAmountMultiplier);
        Assert.Equal(3.0, clone.MainSector.ArtifactAmountMultiplier);
    }

    [Fact]
    public void LevelLayoutViewModel_SectorButtons_EnableDisableBasedOnDoors()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Mining Set",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab" }
            },
            GeomorphTiles_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab" }
            }
        };

        var level = new LevelLayoutBlock
        {
            Name = "Mining Level",
            PersistentId = 10,
            ComplexResourceSet = 1,
            ElevatorTile = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab"
        };

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });
        var tile = ExpandNonSpawnTile(vm, level.ElevatorTile);

        // Initially with level selected and no sector doors:
        Assert.True(vm.HasSelectedLevel);
        Assert.True(vm.HasMainSector);
        Assert.False(vm.HasSecondarySector);
        Assert.False(vm.HasOverloadSector);

        // Expand with Secondary Door to East
        var eastDoor = tile.Doors.First(d => d.Direction == "Right");
        vm.OpenDoorExpansionDialog(eastDoor);
        vm.IsExpansionSecondaryDoor = true;
        Assert.True(vm.ConfirmDoorExpansion());

        Assert.True(vm.HasMainSector);
        Assert.True(vm.HasSecondarySector);
        Assert.False(vm.HasOverloadSector);

        // Expand with Overload Door to West
        var westDoor = tile.Doors.First(d => d.Direction == "Left");
        vm.OpenDoorExpansionDialog(westDoor);
        vm.IsExpansionOverloadDoor = true;
        Assert.True(vm.ConfirmDoorExpansion());

        Assert.True(vm.HasMainSector);
        Assert.True(vm.HasSecondarySector);
        Assert.True(vm.HasOverloadSector);

        // When no level selected, all are false
        vm.SelectedLevel = null;
        Assert.False(vm.HasMainSector);
        Assert.False(vm.HasSecondarySector);
        Assert.False(vm.HasOverloadSector);

        // Reselect level
        vm.SelectedLevel = level;
        Assert.True(vm.HasMainSector);
        Assert.True(vm.HasSecondarySector);
        Assert.True(vm.HasOverloadSector);
    }

    [Fact]
    public void LevelLayoutViewModel_SectorSettingsModal_OpensAndEditsSectorSettings()
    {
        var level = new LevelLayoutBlock
        {
            Name = "Sector Modal Level",
            PersistentId = 25
        };

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock>(), new List<LevelLayoutBlock> { level });
        vm.SelectedLevel = level;

        // 1. Main Sector
        Assert.False(vm.IsEditingSector);
        vm.OpenMainSectorSettings();
        Assert.True(vm.IsEditingSector);
        Assert.Equal(SectorType.Main, vm.EditingSectorType);
        Assert.Equal("Sector Settings - Main", vm.EditingSectorTitle);
        Assert.NotNull(vm.EditingSectorSettings);
        Assert.Same(level.MainSector, vm.EditingSectorSettings);

        vm.EditingSectorSettings.ArtifactAmountMultiplier = 0.75;
        vm.CloseSectorSettings();
        Assert.False(vm.IsEditingSector);
        Assert.Equal(0.75, level.MainSector.ArtifactAmountMultiplier);

        // 2. Secondary Sector
        vm.OpenSecondarySectorSettings();
        Assert.True(vm.IsEditingSector);
        Assert.Equal(SectorType.Secondary, vm.EditingSectorType);
        Assert.Equal("Sector Settings - Secondary", vm.EditingSectorTitle);
        Assert.Same(level.SecondarySector, vm.EditingSectorSettings);

        vm.EditingSectorSettings.ArtifactAmountMultiplier = 1.35;
        vm.CloseSectorSettings();
        Assert.False(vm.IsEditingSector);
        Assert.Equal(1.35, level.SecondarySector.ArtifactAmountMultiplier);

        // 3. Overload Sector
        vm.OpenOverloadSectorSettings();
        Assert.True(vm.IsEditingSector);
        Assert.Equal(SectorType.Overload, vm.EditingSectorType);
        Assert.Equal("Sector Settings - Overload", vm.EditingSectorTitle);
        Assert.Same(level.OverloadSector, vm.EditingSectorSettings);

        vm.EditingSectorSettings.ArtifactAmountMultiplier = 2.5;
        vm.CloseSectorSettings();
        Assert.False(vm.IsEditingSector);
        Assert.Equal(2.5, level.OverloadSector.ArtifactAmountMultiplier);
    }

    [Fact]
    public void SectorSettings_ZoneAliasStart_ComputesCorrectZoneDisplayName()
    {
        var settings = new SectorSettings
        {
            ZoneAliasStart = 40
        };

        Assert.Equal("Zone 40", settings.GetZoneDisplayName(0));
        Assert.Equal("Zone 42", settings.GetZoneDisplayName(2));
        Assert.Equal("Zone 55", settings.GetZoneDisplayName(15));

        settings.ZoneAliasStart = 100;
        Assert.Equal("Zone 100", settings.GetZoneDisplayName(0));
        Assert.Equal("Zone 103", settings.GetZoneDisplayName(3));
    }

    [Fact]
    public void LevelLayoutBlock_GetZoneDisplayName_UsesAppropriateSectorAlias()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Mining Set",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab" }
            },
            GeomorphTiles_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab" }
            }
        };

        var level = new LevelLayoutBlock
        {
            Name = "Mining Level",
            PersistentId = 10,
            ComplexResourceSet = 1,
            ElevatorTile = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab"
        };

        level.MainSector.ZoneAliasStart = 20;
        level.SecondarySector.ZoneAliasStart = 200;

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });
        vm.SelectedLevel = level;
        var tile = ExpandNonSpawnTile(vm, level.ElevatorTile);

        // Elevator room is in Zone 0 (Main Sector)
        Assert.Equal("Zone 20", level.GetZoneDisplayName(0));

        // Expand Secondary door -> New geomorph placed in Secondary Sector, Zone 0
        var eastDoor = tile.Doors.First(d => d.Direction == "Right");
        vm.OpenDoorExpansionDialog(eastDoor);
        vm.IsExpansionSecondaryDoor = true;
        Assert.True(vm.ConfirmDoorExpansion());

        Assert.Equal("Zone 20", level.GetZoneDisplayName(0));
        Assert.Equal("Zone 200", level.GetZoneDisplayName(SectorType.Secondary, 0));
    }

    [Fact]
    public void SectorSettings_WinConditionAndExitZone_ConfiguresCorrectly()
    {
        var settings = new SectorSettings
        {
            WinCondition = WinCondition.GoToExitGeo,
            ExitZone = 3
        };

        Assert.Equal(WinCondition.GoToExitGeo, settings.WinCondition);
        Assert.Equal(3, settings.ExitZone);

        var clone = settings.Clone();
        Assert.Equal(WinCondition.GoToExitGeo, clone.WinCondition);
        Assert.Equal(3, clone.ExitZone);
    }

    [Fact]
    public void SectorSettings_ObjectiveType_HsuPlacementAndWeights_ConfiguresCorrectly()
    {
        var settings = new SectorSettings
        {
            ObjectiveType = ObjectiveType.HSU_FindTakeSample,
            HsuPlacementZone = 5,
            HsuPlacementStartWeight = 0.2,
            HsuPlacementMiddleWeight = 0.5,
            HsuPlacementEndWeight = 0.3
        };

        Assert.Equal(ObjectiveType.HSU_FindTakeSample, settings.ObjectiveType);
        Assert.Equal(5, settings.HsuPlacementZone);
        Assert.Equal(0.2, settings.HsuPlacementStartWeight);
        Assert.Equal(0.5, settings.HsuPlacementMiddleWeight);
        Assert.Equal(0.3, settings.HsuPlacementEndWeight);

        var clone = settings.Clone();
        Assert.Equal(ObjectiveType.HSU_FindTakeSample, clone.ObjectiveType);
        Assert.Equal(5, clone.HsuPlacementZone);
        Assert.Equal(0.2, clone.HsuPlacementStartWeight);
        Assert.Equal(0.5, clone.HsuPlacementMiddleWeight);
        Assert.Equal(0.3, clone.HsuPlacementEndWeight);
    }

    [Fact]
    public void LevelLayoutViewModel_SectorSettingsModal_ObjectiveAndZoneOptions_WorksCorrectly()
    {
        var set = new ComplexResourceSetBlock
        {
            Name = "Mining Set",
            PersistentId = 1,
            ElevatorShafts_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab" }
            },
            GeomorphTiles_1x1 = new List<PrefabItem>
            {
                new PrefabItem { Prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab" }
            }
        };

        var level = new LevelLayoutBlock
        {
            Name = "Mining Level",
            PersistentId = 10,
            ComplexResourceSet = 1,
            ElevatorTile = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab"
        };

        level.MainSector.ZoneAliasStart = 40;

        var vm = new LevelLayoutViewModel(new ObservableCollection<ComplexResourceSetBlock> { set }, new List<LevelLayoutBlock> { level });
        vm.SelectedLevel = level;

        // Open Main Sector settings
        vm.OpenMainSectorSettings();
        Assert.True(vm.IsEditingSector);
        Assert.NotEmpty(vm.AvailableWinConditions);
        Assert.NotEmpty(vm.AvailableObjectiveTypes);
        Assert.NotEmpty(vm.AvailableMainExitZones);
        Assert.NotEmpty(vm.AvailableObjectiveZones);

        // Win condition starts as GoToElevator
        Assert.Equal(WinCondition.GoToElevator, vm.SelectedSectorWinCondition);
        Assert.False(vm.IsExitGeoWinCondition);

        // Switch to GoToExitGeo
        vm.SelectedSectorWinCondition = WinCondition.GoToExitGeo;
        Assert.True(vm.IsExitGeoWinCondition);
        Assert.Equal(WinCondition.GoToExitGeo, level.MainSector.WinCondition);

        // Check Exit Zone options format
        Assert.Contains(vm.AvailableMainExitZones, opt => opt.ZoneIndex == 0 && opt.DisplayName == "Zone 40");

        // Objective Type is HSU_FindTakeSample
        Assert.Equal(ObjectiveType.HSU_FindTakeSample, vm.SelectedSectorObjectiveType);
        Assert.True(vm.IsHsuObjective);

        // Set HSU placement zone & weights
        Assert.NotNull(vm.SelectedHsuPlacementZoneOption);
        vm.EditingSectorSettings!.HsuPlacementStartWeight = 0.8;
        vm.EditingSectorSettings.HsuPlacementMiddleWeight = 0.2;
        vm.EditingSectorSettings.HsuPlacementEndWeight = 0.0;

        Assert.Equal(0.8, level.MainSector.HsuPlacementStartWeight);
        Assert.Equal(0.2, level.MainSector.HsuPlacementMiddleWeight);
        Assert.Equal(0.0, level.MainSector.HsuPlacementEndWeight);

        // Changing ZoneAliasStart updates zone option display names
        vm.EditingSectorSettings.ZoneAliasStart = 50;
        Assert.Contains(vm.AvailableMainExitZones, opt => opt.ZoneIndex == 0 && opt.DisplayName == "Zone 50");
        Assert.Contains(vm.AvailableObjectiveZones, opt => opt.ZoneIndex == 0 && opt.DisplayName == "Zone 50");

        vm.CloseSectorSettings();
        Assert.False(vm.IsEditingSector);
    }

    [Fact]
    public void LevelLayoutGridState_LegendPresenceProperties_ReflectActiveDoorTypes()
    {
        var gridState = new LevelLayoutGridState();

        // Initially with no doors, all door legend properties should be false
        Assert.False(gridState.HasUnexpandedDoors);
        Assert.False(gridState.HasConnectedDoors);
        Assert.False(gridState.HasSecurityDoors);
        Assert.False(gridState.HasMainDoors);
        Assert.False(gridState.HasSecondaryDoors);
        Assert.False(gridState.HasOverloadDoors);
        Assert.False(gridState.HasBlockedDoors);

        var door1 = new PlacedDoorNode();
        gridState.PlacedDoors.Add(door1);

        // door1 is default (Unexpanded: yellow)
        Assert.True(gridState.HasUnexpandedDoors);
        Assert.False(gridState.HasConnectedDoors);
        Assert.False(gridState.HasSecurityDoors);
        Assert.False(gridState.HasMainDoors);
        Assert.False(gridState.HasSecondaryDoors);
        Assert.False(gridState.HasOverloadDoors);
        Assert.False(gridState.HasBlockedDoors);

        // Connect door1 -> Connected (purple)
        door1.IsConnected = true;
        Assert.False(gridState.HasUnexpandedDoors);
        Assert.True(gridState.HasConnectedDoors);

        // Add door2 as Security Door (red)
        var door2 = new PlacedDoorNode { IsSecurityDoor = true };
        gridState.PlacedDoors.Add(door2);
        Assert.True(gridState.HasSecurityDoors);
        Assert.True(gridState.HasConnectedDoors);

        // Add door3 as Main Door (light grey)
        var door3 = new PlacedDoorNode { IsMainDoor = true };
        gridState.PlacedDoors.Add(door3);
        Assert.True(gridState.HasMainDoors);

        // Add door4 as Secondary Door (orange)
        var door4 = new PlacedDoorNode { IsSecondaryDoor = true };
        gridState.PlacedDoors.Add(door4);
        Assert.True(gridState.HasSecondaryDoors);

        // Add door5 as Overload Door (cyan)
        var door5 = new PlacedDoorNode { IsOverloadDoor = true };
        gridState.PlacedDoors.Add(door5);
        Assert.True(gridState.HasOverloadDoors);

        // Add door6 as Blocked (grey)
        var door6 = new PlacedDoorNode { IsBlocked = true };
        gridState.PlacedDoors.Add(door6);
        Assert.True(gridState.HasBlockedDoors);

        // Verify all are true now except Unexpanded
        Assert.False(gridState.HasUnexpandedDoors);
        Assert.True(gridState.HasConnectedDoors);
        Assert.True(gridState.HasSecurityDoors);
        Assert.True(gridState.HasMainDoors);
        Assert.True(gridState.HasSecondaryDoors);
        Assert.True(gridState.HasOverloadDoors);
        Assert.True(gridState.HasBlockedDoors);

        // Clear gridState -> all reset to false
        gridState.Clear();
        Assert.False(gridState.HasUnexpandedDoors);
        Assert.False(gridState.HasConnectedDoors);
        Assert.False(gridState.HasSecurityDoors);
        Assert.False(gridState.HasMainDoors);
        Assert.False(gridState.HasSecondaryDoors);
        Assert.False(gridState.HasOverloadDoors);
        Assert.False(gridState.HasBlockedDoors);
    }

    [Fact]
    public void ZoneHasGenClusterTile_DetectsGenClusterGeomorphsInZone()
    {
        var gridState = new LevelLayoutGridState();

        // Zone 0 has regular elevator shaft
        var geo0 = new PlacedGeomorphNode
        {
            Id = "geo-0",
            PrefabPath = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_01.prefab"
        };
        geo0.SetRoomZone(0, 0);
        var room0 = new PlacedRoomNode
        {
            Id = "room-0",
            AreaIndex = 0,
            Zone = 0,
            Geomorph = geo0
        };
        geo0.Rooms.Add(room0);
        gridState.PlacedGeomorphs.Add(geo0);
        gridState.PlacedRooms.Add(room0);

        // Zone 1 has gen cluster geomorph
        var geo1 = new PlacedGeomorphNode
        {
            Id = "geo-1",
            PrefabPath = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_hub_HA_01.prefab"
        };
        geo1.SetRoomZone(0, 1);
        var room1 = new PlacedRoomNode
        {
            Id = "room-1",
            AreaIndex = 0,
            Zone = 1,
            Geomorph = geo1
        };
        geo1.Rooms.Add(room1);
        gridState.PlacedGeomorphs.Add(geo1);
        gridState.PlacedRooms.Add(room1);

        Assert.False(gridState.ZoneHasGenClusterTile(0, ComplexType.Mining));
        Assert.True(gridState.ZoneHasGenClusterTile(1, ComplexType.Mining));
        Assert.False(gridState.ZoneHasGenClusterTile(1, ComplexType.Tech)); // Tech complex should not match mining-specific gen cluster tile
    }

    [Fact]
    public void LevelLayoutViewModel_ActiveZoneHasGenClusterTile_ReflectsZoneGenClusterState()
    {
        var level = new LevelLayoutBlock
        {
            Name = "Level 1",
            PersistentId = 1,
            ComplexType = ComplexType.Mining
        };
        var vm = new LevelLayoutViewModel(null, new List<LevelLayoutBlock> { level });
        vm.SelectedLevel = level;

        var geo = new PlacedGeomorphNode
        {
            Id = "geo-gen",
            PrefabPath = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Refinery/geo_64x64_mining_refinery_X_HA_07.prefab"
        };
        geo.SetRoomZone(0, 2);
        var room = new PlacedRoomNode
        {
            Id = "room-gen",
            AreaIndex = 0,
            Zone = 2,
            Geomorph = geo
        };
        geo.Rooms.Add(room);
        vm.GridState.PlacedGeomorphs.Add(geo);
        vm.GridState.PlacedRooms.Add(room);

        vm.EditingRoom = room;

        Assert.True(vm.ActiveZoneHasGenClusterTile);
        Assert.NotNull(vm.ActiveZoneSettings);
        Assert.False(vm.ActiveZoneSettings.ContainsGenCluster);

        // Toggle ContainsGenCluster checkbox
        vm.ActiveZoneSettings.ContainsGenCluster = true;
        Assert.True(vm.ActiveZoneSettings.ContainsGenCluster);
    }

    [Fact]
    public void LevelLayoutGridState_ExportAndImport_PersistsContainsGenCluster()
    {
        var gridState = new LevelLayoutGridState();
        var zs = gridState.GetOrCreateZoneSettings(3);
        zs.ContainsGenCluster = true;

        var exported = gridState.ExportStateData();
        var zsData = exported.ZoneSettings.FirstOrDefault(z => z.ZoneIndex == 3);
        Assert.NotNull(zsData);
        Assert.True(zsData.ContainsGenCluster);

        var newGridState = new LevelLayoutGridState();
        newGridState.ImportStateData(exported);
        var importedZs = newGridState.GetOrCreateZoneSettings(3);
        Assert.True(importedZs.ContainsGenCluster);
    }

    [Fact]
    public void LevelLayoutViewModel_OnDoorClicked_ExpandedSecurityDoor_OpensEditDoorDialog()
    {
        var vm = new LevelLayoutViewModel();
        string multiAreaGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        InitializeNonSpawnTile(vm, multiAreaGeo);

        var internalDoor = vm.GridState.PlacedDoors.FirstOrDefault(d => d.IsInternal);
        Assert.NotNull(internalDoor);

        vm.OnDoorClicked(internalDoor);
        Assert.True(vm.IsExpandingRoom);

        vm.IsRoomExpansionSecurityDoor = true;
        Assert.True(vm.ConfirmRoomExpansion());
        Assert.True(internalDoor.IsConnected);
        Assert.True(internalDoor.IsSecurityDoor);

        // Clicking the expanded security door opens Edit Door dialog
        Assert.False(vm.IsEditingDoor);
        vm.OnDoorClicked(internalDoor);
        Assert.True(vm.IsEditingDoor);
        Assert.Equal(internalDoor, vm.EditingDoor);
        Assert.Equal("Edit Door - Security Door", vm.EditingDoorTitle);
        Assert.Equal("Security Door", vm.EditingDoorTypeDisplayName);
        Assert.Equal("#FF0000", vm.EditingDoorBrushColor);

        // Close dialog
        vm.CloseEditDoorDialog();
        Assert.False(vm.IsEditingDoor);
        Assert.Null(vm.EditingDoor);
    }

    [Fact]
    public void LevelLayoutViewModel_OnDoorClicked_ExpandedSecondaryAndOverloadDoors_OpensEditDoorDialog()
    {
        var vm = new LevelLayoutViewModel();
        string multiAreaGeo = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        InitializeNonSpawnTile(vm, multiAreaGeo);

        var internalDoor = vm.GridState.PlacedDoors.FirstOrDefault(d => d.IsInternal);
        Assert.NotNull(internalDoor);

        // Expand as Secondary Door
        vm.OnDoorClicked(internalDoor);
        vm.SelectedRoomExpansionDoorType = DoorType.SecondaryDoor;
        Assert.True(vm.ConfirmRoomExpansion());

        vm.OnDoorClicked(internalDoor);
        Assert.True(vm.IsEditingDoor);
        Assert.Equal("Secondary Door", vm.EditingDoorTypeDisplayName);
        Assert.Equal("#FFA200", vm.EditingDoorBrushColor);
        vm.CloseEditDoorDialog();

        // Create an Overload Door
        var overloadDoor = new PlacedDoorNode
        {
            IsOverloadDoor = true,
            IsConnected = true
        };
        vm.OnDoorClicked(overloadDoor);
        Assert.True(vm.IsEditingDoor);
        Assert.Equal("Overload Door", vm.EditingDoorTypeDisplayName);
        Assert.Equal("#00F2FF", vm.EditingDoorBrushColor);
        vm.CloseEditDoorDialog();

        // Create a Main Door
        var mainDoor = new PlacedDoorNode
        {
            IsMainDoor = true,
            IsConnected = true
        };
        vm.OnDoorClicked(mainDoor);
        Assert.True(vm.IsEditingDoor);
        Assert.Equal("Main Door", vm.EditingDoorTypeDisplayName);
        Assert.Equal("#CCCCCC", vm.EditingDoorBrushColor);
        vm.CloseEditDoorDialog();
    }

    [Fact]
    public void LevelLayoutViewModel_DoorConfiguration_AlarmAndOverrides_SyncsWithConnectedDoor()
    {
        var vm = new LevelLayoutViewModel();
        var door1 = new PlacedDoorNode { IsSecurityDoor = true, IsConnected = true };
        var door2 = new PlacedDoorNode { IsSecurityDoor = true, IsConnected = true };
        door1.ConnectedDoor = door2;
        door2.ConnectedDoor = door1;

        vm.OpenEditDoorDialog(door1);
        Assert.True(vm.IsEditingDoor);
        Assert.Equal(door1, vm.EditingDoor);

        // Configure Alarm
        var testAlarm = vm.AvailableAlarms.FirstOrDefault(a => a.PersistentId > 0) ?? new AlarmBlock { PersistentId = 123, Name = "Class II Alarm" };
        vm.SelectedDoorAlarmOption = testAlarm;
        Assert.Equal(testAlarm.PersistentId, door1.ChainedPuzzleToSolve);
        Assert.Equal(testAlarm.PersistentId, door2.ChainedPuzzleToSolve);

        // Configure Alias Override
        vm.EditingDoorAliasOverride = 42;
        Assert.Equal(42, door1.AliasOverride);
        Assert.Equal(42, door2.AliasOverride);

        // Configure Alias Prefix Short Override
        vm.EditingDoorAliasPrefixShortOverride = "SEC_ZONE";
        Assert.Equal("SEC_ZONE", door1.AliasPrefixShortOverride);
        Assert.Equal("SEC_ZONE", door2.AliasPrefixShortOverride);
    }

    [Fact]
    public void LevelLayoutGridState_ExportAndImport_PreservesDoorConfiguration()
    {
        var gridState = new LevelLayoutGridState();
        var geo = new PlacedGeomorphNode
        {
            Id = "geo-test",
            PrefabPath = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab"
        };
        var door = new PlacedDoorNode
        {
            Id = "door-test",
            Geomorph = geo,
            IsSecurityDoor = true,
            IsConnected = true,
            ChainedPuzzleToSolve = 456,
            AliasOverride = 99,
            AliasPrefixShortOverride = "DOOR_PREFIX"
        };
        geo.Doors.Add(door);
        gridState.PlacedGeomorphs.Add(geo);
        gridState.PlacedDoors.Add(door);

        var exported = gridState.ExportStateData();
        var doorData = exported.PlacedDoors.FirstOrDefault(d => d.Id == "door-test");
        Assert.NotNull(doorData);
        Assert.Equal((uint)456, doorData.ChainedPuzzleToSolve);
        Assert.Equal(99, doorData.AliasOverride);
        Assert.Equal("DOOR_PREFIX", doorData.AliasPrefixShortOverride);

        var newGridState = new LevelLayoutGridState();
        newGridState.ImportStateData(exported);
        var importedDoor = newGridState.PlacedDoors.FirstOrDefault(d => d.Id == "door-test");
        Assert.NotNull(importedDoor);
        Assert.Equal((uint)456, importedDoor.ChainedPuzzleToSolve);
        Assert.Equal(99, importedDoor.AliasOverride);
        Assert.Equal("DOOR_PREFIX", importedDoor.AliasPrefixShortOverride);
    }

    [Fact]
    public void WardenEvent_FieldVisibilityRules_MatchConfiguredEventTypes()
    {
        var ev = new WardenEvent();

        // Default None
        Assert.Equal(EventType.None, ev.Type);
        Assert.False(ev.IsChainPuzzleVisible);
        Assert.False(ev.IsUseStaticBioscanPointsVisible);
        Assert.False(ev.IsDurationVisible);
        Assert.False(ev.IsClearDimensionVisible);
        Assert.False(ev.IsCustomSubObjectiveVisible);
        Assert.False(ev.IsFogSettingVisible);
        Assert.False(ev.IsFogTransitionDurationVisible);
        Assert.False(ev.IsEnemyWaveDataVisible);
        Assert.False(ev.IsEnemyIdVisible);
        Assert.False(ev.IsCountVisible);
        Assert.False(ev.IsPositionVisible);

        // ActivateChainedPuzzle
        ev.Type = EventType.ActivateChainedPuzzle;
        Assert.True(ev.IsChainPuzzleVisible);
        Assert.True(ev.IsUseStaticBioscanPointsVisible);
        Assert.False(ev.IsDurationVisible);

        // AddToTimer, DimensionFlashTeam, LightsInZone
        ev.Type = EventType.AddToTimer;
        Assert.True(ev.IsDurationVisible);
        Assert.False(ev.IsChainPuzzleVisible);

        ev.Type = EventType.DimensionFlashTeam;
        Assert.True(ev.IsDurationVisible);

        ev.Type = EventType.LightsInZone;
        Assert.True(ev.IsDurationVisible);
        Assert.True(ev.IsPositionVisible);

        // DimensionWarpTeam
        ev.Type = EventType.DimensionWarpTeam;
        Assert.True(ev.IsClearDimensionVisible);
        Assert.False(ev.IsDurationVisible);

        // UpdateCustomSubObjective
        ev.Type = EventType.UpdateCustomSubObjective;
        Assert.True(ev.IsCustomSubObjectiveVisible);
        Assert.True(ev.IsCustomSubObjectiveHeaderVisible);

        // SetFogSetting
        ev.Type = EventType.SetFogSetting;
        Assert.True(ev.IsFogSettingVisible);
        Assert.True(ev.IsFogTransitionDurationVisible);

        // SpawnEnemyWave
        ev.Type = EventType.SpawnEnemyWave;
        Assert.True(ev.IsEnemyWaveDataVisible);
        Assert.False(ev.IsEnemyIdVisible);

        // SpawnEnemyOnPoint
        ev.Type = EventType.SpawnEnemyOnPoint;
        Assert.True(ev.IsEnemyIdVisible);
        Assert.True(ev.IsCountVisible);
        Assert.True(ev.IsWorldEventObjectFilterVisible);
        Assert.False(ev.IsEnemyWaveDataVisible);

        // SetNavMarker
        ev.Type = EventType.SetNavMarker;
        Assert.True(ev.IsWorldEventObjectFilterVisible);
        Assert.False(ev.IsEnemyIdVisible);
        Assert.False(ev.IsCountVisible);
    }

    [Fact]
    public void WardenEvent_Clone_CopiesAllProperties()
    {
        var original = new WardenEvent
        {
            Type = EventType.SpawnEnemyWave,
            Trigger = EventTrigger.OnStart,
            ChainPuzzle = 123,
            UseStaticBioscanPoints = true,
            Layer = SectorType.Secondary,
            Dimension = "Dimension_1",
            Zone = 3,
            Delay = 5.5,
            Duration = 10.0,
            ClearDimension = true,
            WardenIntel = "Intel 123",
            CustomSubObjectiveHeader = "Header Text",
            CustomSubObjective = "Objective Text",
            SoundID = 456,
            SoundSubtitle = "Subtitle Text",
            FogSetting = 789,
            FogTransitionDuration = 15,
            EnemyID = 999,
            Count = 4,
            Enabled = true,
            Position = new Vector3Data(1.0, 2.0, 3.0),
            WorldEventObjectFilter = "FilterTest_123",
            EnemyWaveData = new GenericWaveSettings
            {
                WaveRoleStandard = 1001,
                PauseBeforeStart = 8.0
            }
        };

        var clone = original.Clone();
        Assert.Equal(original.Type, clone.Type);
        Assert.Equal(original.Trigger, clone.Trigger);
        Assert.Equal(original.ChainPuzzle, clone.ChainPuzzle);
        Assert.Equal(original.UseStaticBioscanPoints, clone.UseStaticBioscanPoints);
        Assert.Equal(original.Layer, clone.Layer);
        Assert.Equal(original.Dimension, clone.Dimension);
        Assert.Equal(original.Zone, clone.Zone);
        Assert.Equal(original.Delay, clone.Delay);
        Assert.Equal(original.Duration, clone.Duration);
        Assert.Equal(original.ClearDimension, clone.ClearDimension);
        Assert.Equal(original.WardenIntel, clone.WardenIntel);
        Assert.Equal(original.CustomSubObjectiveHeader, clone.CustomSubObjectiveHeader);
        Assert.Equal(original.CustomSubObjective, clone.CustomSubObjective);
        Assert.Equal(original.SoundID, clone.SoundID);
        Assert.Equal(original.SoundSubtitle, clone.SoundSubtitle);
        Assert.Equal(original.FogSetting, clone.FogSetting);
        Assert.Equal(original.FogTransitionDuration, clone.FogTransitionDuration);
        Assert.Equal(original.EnemyID, clone.EnemyID);
        Assert.Equal(original.Count, clone.Count);
        Assert.Equal(original.Enabled, clone.Enabled);
        Assert.Equal(original.WorldEventObjectFilter, clone.WorldEventObjectFilter);
        Assert.Equal(1.0, clone.Position.X);
        Assert.Equal(2.0, clone.Position.Y);
        Assert.Equal(3.0, clone.Position.Z);
        Assert.Equal((uint)1001, clone.EnemyWaveData.WaveRoleStandard);
        Assert.Equal(8.0, clone.EnemyWaveData.PauseBeforeStart);
    }

    [Fact]
    public void LevelLayoutViewModel_DoorEvents_AddAndRemoveCommandsWork()
    {
        var vm = new LevelLayoutViewModel();
        var door = new PlacedDoorNode { IsSecurityDoor = true, IsConnected = true };
        vm.OpenEditDoorDialog(door);

        Assert.Empty(door.EventsOnPortalWarp);
        vm.AddEventOnPortalWarp();
        Assert.Single(door.EventsOnPortalWarp);
        vm.RemoveEventOnPortalWarp(door.EventsOnPortalWarp[0]);
        Assert.Empty(door.EventsOnPortalWarp);

        vm.AddEventOnApproachDoor();
        Assert.Single(door.EventsOnApproachDoor);

        vm.AddEventOnUnlockDoor();
        Assert.Single(door.EventsOnUnlockDoor);

        vm.AddEventOnOpenDoor();
        Assert.Single(door.EventsOnOpenDoor);

        vm.AddEventOnDoorScanStart();
        Assert.Single(door.EventsOnDoorScanStart);

        vm.AddEventOnDoorScanDone();
        Assert.Single(door.EventsOnDoorScanDone);

        vm.AddEventOnBossDeath();
        Assert.Single(door.EventsOnBossDeath);

        vm.AddEventOnTrigger();
        Assert.Single(door.EventsOnTrigger);

        // Test RemoveWardenEvent generic helper
        var openEvent = door.EventsOnOpenDoor[0];
        vm.RemoveWardenEvent(openEvent);
        Assert.Empty(door.EventsOnOpenDoor);
    }

    [Fact]
    public void LevelLayoutGridState_ExportAndImport_PreservesAllEightEventLists()
    {
        var gridState = new LevelLayoutGridState();
        var geo = new PlacedGeomorphNode
        {
            Id = "geo-events",
            PrefabPath = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab"
        };
        var door = new PlacedDoorNode
        {
            Id = "door-events",
            Geomorph = geo,
            IsSecurityDoor = true,
            IsConnected = true
        };

        door.EventsOnPortalWarp.Add(new WardenEvent { Type = EventType.DimensionWarpTeam, ClearDimension = true });
        door.EventsOnApproachDoor.Add(new WardenEvent { Type = EventType.PlaySound, SoundID = 101 });
        door.EventsOnUnlockDoor.Add(new WardenEvent { Type = EventType.UnlockSecurityDoor, Delay = 2.0 });
        door.EventsOnOpenDoor.Add(new WardenEvent { Type = EventType.ActivateChainedPuzzle, ChainPuzzle = 456, UseStaticBioscanPoints = true });
        door.EventsOnDoorScanStart.Add(new WardenEvent { Type = EventType.SetFogSetting, FogSetting = 12, FogTransitionDuration = 5 });
        door.EventsOnDoorScanDone.Add(new WardenEvent
        {
            Type = EventType.SpawnEnemyWave,
            EnemyWaveData = new GenericWaveSettings
            {
                WaveRoleStandard = 33,
                WaveRoleWeakling = 11,
                WaveRoleSpecial = 22,
                WaveRoleMiniBoss = 44,
                WaveRoleBoss = 55,
                PauseBeforeStart = 10,
                PauseBetweenGroups = 5,
                WavePauseMin_AtCost = 15,
                WavePauseMax_AtCost = 25,
                WavePauseMin = 8,
                WavePauseMax = 18,
                FilterType = WaveFilterType.Include,
                FilterWeakling = true,
                FilterStandard = true,
                FilterSpecial = false,
                FilterMiniBoss = false,
                FilterBoss = false,
                ChanceToRandomizeSpawnDirectionPerWave = 0.5,
                ChanceToRandomizeSpawnDirectionPerGroup = 0.25,
                OverrideWaveSpawnType = true,
                SurvivalWaveSpawnType = SurvivalWaveSpawnType.InSuppliedCourseNodeZone,
                PopulationPointsTotal = 100,
                PopulationPointsPerWaveStart = 20,
                PopulationPointsPerWaveEnd = 40,
                PopulationPointsMinPerGroup = 5,
                PopulationPointsPerGroupStart = 10,
                PopulationPointsPerGroupEnd = 20,
                PopulationRampOverTime = 60
            }
        });
        door.EventsOnBossDeath.Add(new WardenEvent { Type = EventType.ForceInstantWin });
        door.EventsOnTrigger.Add(new WardenEvent { Type = EventType.LightsInZone, Duration = 20.0, Position = new Vector3Data(10, 20, 30) });

        geo.Doors.Add(door);
        gridState.PlacedGeomorphs.Add(geo);
        gridState.PlacedDoors.Add(door);

        var exported = gridState.ExportStateData();
        var newGridState = new LevelLayoutGridState();
        newGridState.ImportStateData(exported);

        var importedDoor = newGridState.PlacedDoors.FirstOrDefault(d => d.Id == "door-events");
        Assert.NotNull(importedDoor);

        Assert.Single(importedDoor.EventsOnPortalWarp);
        Assert.Equal(EventType.DimensionWarpTeam, importedDoor.EventsOnPortalWarp[0].Type);
        Assert.True(importedDoor.EventsOnPortalWarp[0].ClearDimension);

        Assert.Single(importedDoor.EventsOnApproachDoor);
        Assert.Equal(EventType.PlaySound, importedDoor.EventsOnApproachDoor[0].Type);
        Assert.Equal((uint)101, importedDoor.EventsOnApproachDoor[0].SoundID);

        Assert.Single(importedDoor.EventsOnUnlockDoor);
        Assert.Equal(EventType.UnlockSecurityDoor, importedDoor.EventsOnUnlockDoor[0].Type);
        Assert.Equal(2.0, importedDoor.EventsOnUnlockDoor[0].Delay);

        Assert.Single(importedDoor.EventsOnOpenDoor);
        Assert.Equal(EventType.ActivateChainedPuzzle, importedDoor.EventsOnOpenDoor[0].Type);
        Assert.Equal((uint)456, importedDoor.EventsOnOpenDoor[0].ChainPuzzle);
        Assert.True(importedDoor.EventsOnOpenDoor[0].UseStaticBioscanPoints);

        Assert.Single(importedDoor.EventsOnDoorScanStart);
        Assert.Equal(EventType.SetFogSetting, importedDoor.EventsOnDoorScanStart[0].Type);
        Assert.Equal((uint)12, importedDoor.EventsOnDoorScanStart[0].FogSetting);
        Assert.Equal(5, importedDoor.EventsOnDoorScanStart[0].FogTransitionDuration);

        Assert.Single(importedDoor.EventsOnDoorScanDone);
        Assert.Equal(EventType.SpawnEnemyWave, importedDoor.EventsOnDoorScanDone[0].Type);
        Assert.Equal((uint)33, importedDoor.EventsOnDoorScanDone[0].EnemyWaveData.WaveRoleStandard);
        Assert.Equal((uint)11, importedDoor.EventsOnDoorScanDone[0].EnemyWaveData.WaveRoleWeakling);
        Assert.Equal(WaveFilterType.Include, importedDoor.EventsOnDoorScanDone[0].EnemyWaveData.FilterType);
        Assert.True(importedDoor.EventsOnDoorScanDone[0].EnemyWaveData.FilterWeakling);
        Assert.True(importedDoor.EventsOnDoorScanDone[0].EnemyWaveData.OverrideWaveSpawnType);
        Assert.Equal(SurvivalWaveSpawnType.InSuppliedCourseNodeZone, importedDoor.EventsOnDoorScanDone[0].EnemyWaveData.SurvivalWaveSpawnType);
        Assert.Equal(100.0, importedDoor.EventsOnDoorScanDone[0].EnemyWaveData.PopulationPointsTotal);
        Assert.Equal(60.0, importedDoor.EventsOnDoorScanDone[0].EnemyWaveData.PopulationRampOverTime);

        Assert.Single(importedDoor.EventsOnBossDeath);
        Assert.Equal(EventType.ForceInstantWin, importedDoor.EventsOnBossDeath[0].Type);

        Assert.Single(importedDoor.EventsOnTrigger);
        Assert.Equal(EventType.LightsInZone, importedDoor.EventsOnTrigger[0].Type);
        Assert.Equal(20.0, importedDoor.EventsOnTrigger[0].Duration);
        Assert.Equal(10.0, importedDoor.EventsOnTrigger[0].Position.X);
    }

    [Fact]
    public void WardenEvent_SoundId_CanBeSetDirectlyAsInteger()
    {
        var evt = new WardenEvent
        {
            Type = EventType.PlaySound,
            SoundID = 123456,
            SoundSubtitle = "Alarm Sound"
        };

        Assert.Equal((uint)123456, evt.SoundID);
        Assert.Equal("Alarm Sound", evt.SoundSubtitle);

        var clone = evt.Clone();
        Assert.Equal((uint)123456, clone.SoundID);
        Assert.Equal("Alarm Sound", clone.SoundSubtitle);
    }

    [Fact]
    public void WardenEvent_AvailableZones_ReflectsDimensionAndLayerSelection()
    {
        var vm = new LevelLayoutViewModel();
        var level = new LevelLayoutBlock { Name = "Test Level", PersistentId = 100 };
        level.Dimensions.Add(new DimensionLayoutBlock { DimensionIndex = "Dimension_1", Name = "Dimension One" });
        vm.Levels.Add(level);
        vm.SelectedLevel = level;

        var evt = new WardenEvent
        {
            Dimension = "Reality",
            Layer = SectorType.Main,
            Zone = 0
        };

        var realityMainZones = evt.AvailableZones.ToList();
        Assert.Contains(realityMainZones, z => z.ZoneIndex == 0);

        // When changing layer to Secondary
        bool zonesNotified = false;
        evt.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(WardenEvent.AvailableZones))
            {
                zonesNotified = true;
            }
        };

        evt.Layer = SectorType.Secondary;
        Assert.True(zonesNotified);

        // When changing dimension to custom dimension
        zonesNotified = false;
        evt.Dimension = "Dimension_1";
        Assert.True(zonesNotified);

        var dimZones = evt.AvailableZones.ToList();
        Assert.Contains(dimZones, z => z.ZoneIndex == 0);

        // When changing Zone, AvailableZones should NOT be notified (prevents ComboBox resetting selection)
        zonesNotified = false;
        evt.Zone = 5;
        Assert.False(zonesNotified);
        Assert.Equal(5, evt.Zone);
    }

    [Fact]
    public void LevelLayoutViewModel_SectorObjectiveEvents_AddAndRemoveCommandsWork()
    {
        var vm = new LevelLayoutViewModel();
        var sector = new SectorSettings();
        vm.EditingSectorSettings = sector;

        // EventsOnActivation
        Assert.Empty(sector.EventsOnActivation);
        vm.AddEventOnActivation();
        Assert.Single(sector.EventsOnActivation);
        vm.RemoveEventOnActivation(sector.EventsOnActivation[0]);
        Assert.Empty(sector.EventsOnActivation);

        // EventsOnSequenceStart
        Assert.Empty(sector.EventsOnSequenceStart);
        vm.AddEventOnSequenceStart();
        Assert.Single(sector.EventsOnSequenceStart);
        vm.RemoveEventOnSequenceStart(sector.EventsOnSequenceStart[0]);
        Assert.Empty(sector.EventsOnSequenceStart);

        // EventsOnSequenceDone
        Assert.Empty(sector.EventsOnSequenceDone);
        vm.AddEventOnSequenceDone();
        Assert.Single(sector.EventsOnSequenceDone);
        vm.RemoveEventOnSequenceDone(sector.EventsOnSequenceDone[0]);
        Assert.Empty(sector.EventsOnSequenceDone);

        // EventsOnSequenceFail
        Assert.Empty(sector.EventsOnSequenceFail);
        vm.AddEventOnSequenceFail();
        Assert.Single(sector.EventsOnSequenceFail);
        vm.RemoveEventOnSequenceFail(sector.EventsOnSequenceFail[0]);
        Assert.Empty(sector.EventsOnSequenceFail);

        // EventsOnElevatorLand
        Assert.Empty(sector.EventsOnElevatorLand);
        vm.AddEventOnElevatorLand();
        Assert.Single(sector.EventsOnElevatorLand);
        vm.RemoveEventOnElevatorLand(sector.EventsOnElevatorLand[0]);
        Assert.Empty(sector.EventsOnElevatorLand);

        // EventsOnGotoWin
        Assert.Empty(sector.EventsOnGotoWin);
        vm.AddEventOnGotoWin();
        Assert.Single(sector.EventsOnGotoWin);
        vm.RemoveEventOnGotoWin(sector.EventsOnGotoWin[0]);
        Assert.Empty(sector.EventsOnGotoWin);

        // EventsOnActivate
        Assert.Empty(sector.EventsOnActivate);
        vm.AddEventOnActivate();
        Assert.Single(sector.EventsOnActivate);
        vm.RemoveEventOnActivate(sector.EventsOnActivate[0]);
        Assert.Empty(sector.EventsOnActivate);

        // Generic RemoveWardenEvent helper
        vm.AddEventOnGotoWin();
        var gotoWinEv = sector.EventsOnGotoWin[0];
        vm.RemoveWardenEvent(gotoWinEv);
        Assert.Empty(sector.EventsOnGotoWin);
    }

    [Fact]
    public void ZoneIndexing_StartsAtZeroPerSector_AndIncrementsPerSector()
    {
        var vm = new LevelLayoutViewModel();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        var elevator = vm.GridState.PlacedGeomorphs[0];
        // 1. Elevator is in Main sector, Zone 0
        Assert.Equal(SectorType.Main, elevator.GetRoomSector(0));
        Assert.Equal(0, elevator.GetRoomZone(0));

        // 2. Expand North with Security Door -> Main Sector, Zone 1
        var northDoor = vm.GridState.PlacedDoors.First(d => d.Geomorph == elevator && d.Direction == "Forwards");
        var geoMain1 = vm.GridState.ExpandFromDoor(northDoor, elevatorPrefab, DoorType.SecurityDoor);
        Assert.NotNull(geoMain1);
        Assert.Equal(SectorType.Main, geoMain1.GetRoomSector(0));
        Assert.Equal(1, geoMain1.GetRoomZone(0));

        // 3. Expand East with Secondary Door from Main Zone 0 -> Secondary Sector, Zone 0 (resets to 0!)
        var eastDoor = vm.GridState.PlacedDoors.First(d => d.Geomorph == elevator && d.Direction == "Right");
        var geoSec0 = vm.GridState.ExpandFromDoor(eastDoor, elevatorPrefab, DoorType.SecondaryDoor);
        Assert.NotNull(geoSec0);
        Assert.Equal(SectorType.Secondary, geoSec0.GetRoomSector(0));
        Assert.Equal(0, geoSec0.GetRoomZone(0));

        // 4. Expand North from Secondary Zone 0 with Security Door -> Secondary Sector, Zone 1
        var secNorthDoor = vm.GridState.PlacedDoors.First(d => d.Geomorph == geoSec0 && d.Direction == "Forwards");
        var geoSec1 = vm.GridState.ExpandFromDoor(secNorthDoor, elevatorPrefab, DoorType.SecurityDoor);
        Assert.NotNull(geoSec1);
        Assert.Equal(SectorType.Secondary, geoSec1.GetRoomSector(0));
        Assert.Equal(1, geoSec1.GetRoomZone(0));

        // 5. Expand West with Overload Door from Main Zone 0 -> Overload Sector, Zone 0 (resets to 0!)
        var westDoor = vm.GridState.PlacedDoors.First(d => d.Geomorph == elevator && d.Direction == "Left");
        var geoOver0 = vm.GridState.ExpandFromDoor(westDoor, elevatorPrefab, DoorType.OverloadDoor);
        Assert.NotNull(geoOver0);
        Assert.Equal(SectorType.Overload, geoOver0.GetRoomSector(0));
        Assert.Equal(0, geoOver0.GetRoomZone(0));

        // 6. Expand North from Overload Zone 0 with Security Door -> Overload Sector, Zone 1
        var overNorthDoor = vm.GridState.PlacedDoors.First(d => d.Geomorph == geoOver0 && d.Direction == "Forwards");
        var geoOver1 = vm.GridState.ExpandFromDoor(overNorthDoor, elevatorPrefab, DoorType.SecurityDoor);
        Assert.NotNull(geoOver1);
        Assert.Equal(SectorType.Overload, geoOver1.GetRoomSector(0));
        Assert.Equal(1, geoOver1.GetRoomZone(0));

        // Check zones for each sector
        Assert.Equal(new List<int> { 0, 1 }, vm.GridState.GetZonesForSector(SectorType.Main));
        Assert.Equal(new List<int> { 0, 1 }, vm.GridState.GetZonesForSector(SectorType.Secondary));
        Assert.Equal(new List<int> { 0, 1 }, vm.GridState.GetZonesForSector(SectorType.Overload));
    }

    [Fact]
    public void ZoneIndexing_NewerNearbyZoneDoesNotRenumberOlderZone()
    {
        var grid = new LevelLayoutGridState();
        string prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        grid.InitializeStartingTile(prefab, 0, 0);
        var root = grid.PlacedGeomorphs[0];
        var north = grid.ExpandFromDoor(grid.PlacedDoors.First(d => d.Geomorph == root && d.Direction == "Forwards"), prefab, DoorType.RoomDoor)!;
        var middle = grid.ExpandFromDoor(grid.PlacedDoors.First(d => d.Geomorph == north && d.Direction == "Forwards"), prefab, DoorType.RoomDoor)!;
        var older = grid.ExpandFromDoor(grid.PlacedDoors.First(d => d.Geomorph == middle && d.Direction == "Forwards"), prefab, DoorType.SecurityDoor)!;
        Assert.Equal(1, older.GetRoomZone(0));
        var newer = grid.ExpandFromDoor(grid.PlacedDoors.First(d => d.Geomorph == north && d.Direction == "Right"), prefab, DoorType.SecurityDoor)!;
        Assert.Equal(1, older.GetRoomZone(0));
        Assert.Equal(2, newer.GetRoomZone(0));
    }

    [Fact]
    public void ZoneIndexing_WhenZoneDeleted_OtherZonesShiftDownwardWithNoGaps()
    {
        var vm = new LevelLayoutViewModel();
        string elevatorPrefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        vm.GridState.InitializeStartingTile(elevatorPrefab, 0, 0);

        var elevator = vm.GridState.PlacedGeomorphs[0]; // Main, Zone 0

        // Expand North with Security Door -> Main, Zone 1
        var northDoor = vm.GridState.PlacedDoors.First(d => d.Geomorph == elevator && d.Direction == "Forwards");
        var geoZone1 = vm.GridState.ExpandFromDoor(northDoor, elevatorPrefab, DoorType.SecurityDoor);
        Assert.NotNull(geoZone1);
        Assert.Equal(1, geoZone1.GetRoomZone(0));

        // Configure zone settings for Zone 1 and Zone 2
        var zs1 = vm.GridState.GetOrCreateZoneSettings(SectorType.Main, 1);
        zs1.MedKitUses = 11;

        // Expand North again from Zone 1 with Security Door -> Main, Zone 2
        var northDoor2 = vm.GridState.PlacedDoors.First(d => d.Geomorph == geoZone1 && d.Direction == "Forwards");
        var geoZone2 = vm.GridState.ExpandFromDoor(northDoor2, elevatorPrefab, DoorType.SecurityDoor);
        Assert.NotNull(geoZone2);
        Assert.Equal(2, geoZone2.GetRoomZone(0));

        var zs2 = vm.GridState.GetOrCreateZoneSettings(SectorType.Main, 2);
        zs2.MedKitUses = 22;

        Assert.Equal(new List<int> { 0, 1, 2 }, vm.GridState.GetZonesForSector(SectorType.Main));

        // Delete geoZone1 (which also removes geoZone2 or disconnects it)
        // Let's test toggling the security door between Zone 0 and Zone 1 so Zone 0 and Zone 1 merge:
        vm.GridState.ToggleSecurityDoor(northDoor);

        // Now elevator (0,0) and geoZone1 (0,-1) are in Zone 0!
        // geoZone2 (0,-2) was Zone 2, now shifts downward to Zone 1!
        Assert.Equal(0, elevator.GetRoomZone(0));
        Assert.Equal(0, geoZone1.GetRoomZone(0));
        Assert.Equal(1, geoZone2.GetRoomZone(0));

        // There are no gaps: zones in Main Sector are 0 and 1!
        Assert.Equal(new List<int> { 0, 1 }, vm.GridState.GetZonesForSector(SectorType.Main));

        // ZoneSettings for what was Zone 2 should now be at Zone 1 (MedKitUses == 22)
        var shiftedZs1 = vm.GridState.GetOrCreateZoneSettings(SectorType.Main, 1);
        Assert.Equal(22, shiftedZs1.MedKitUses);
    }
}
