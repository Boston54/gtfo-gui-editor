using GTFO_GUIEditor.Models;
using GTFO_GUIEditor.ViewModels;

namespace GTFO_GUIEditor.Tests;

public class ElevatorExpansionTests
{
    [Theory]
    [InlineData(DoorType.SecurityDoor)]
    [InlineData(DoorType.MainDoor)]
    [InlineData(DoorType.SecondaryDoor)]
    [InlineData(DoorType.OverloadDoor)]
    public void SpawnTile_RejectsAllSecurityDoorTypes(DoorType type)
    {
        var vm = new LevelLayoutViewModel();
        const string prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/Digsite/geo_64x64_mining_dig_site_AS_01.prefab";
        vm.GridState.InitializeStartingTile(prefab, 0, 0);
        var internalDoor = vm.GridState.PlacedDoors.First(d => d.IsInternal);
        vm.OpenRoomExpansionDialog(internalDoor);
        Assert.False(vm.CanExpandRoomWithSecurityDoor);
        Assert.False(vm.CanExpandRoomWithSecondaryDoor);
        Assert.False(vm.CanExpandRoomWithOverloadDoor);
        vm.SelectedRoomExpansionDoorType = type;
        Assert.False(vm.ConfirmRoomExpansion());
        Assert.False(internalDoor.IsConnected);

        var externalDoor = vm.GridState.PlacedDoors.First(d => !d.IsInternal);
        vm.OpenDoorExpansionDialog(externalDoor);
        Assert.False(vm.CanExpandWithSecurityDoor);
        Assert.False(vm.CanExpandWithSecondaryDoor);
        Assert.False(vm.CanExpandWithOverloadDoor);
        vm.SelectedExpansionDoorType = type;
        Assert.False(vm.ConfirmDoorExpansion());
        Assert.False(externalDoor.IsConnected);
    }
    [Fact]
    public void ConfirmDoorExpansion_RejectsSecurityDoorFromElevator()
    {
        var vm = new LevelLayoutViewModel();
        const string prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        vm.GridState.InitializeStartingTile(prefab, 0, 0);
        var door = vm.GridState.PlacedDoors.First();
        vm.OpenDoorExpansionDialog(door);
        Assert.False(vm.CanExpandWithSecurityDoor);
        vm.SelectedExpansionDoorType = DoorType.SecurityDoor;

        Assert.False(vm.ConfirmDoorExpansion());
        Assert.Single(vm.GridState.PlacedGeomorphs);
        Assert.False(door.IsSecurityDoor);
        Assert.Contains("elevator", vm.ExpansionErrorMessage, StringComparison.OrdinalIgnoreCase);

        vm.SelectedExpansionDoorType = DoorType.RoomDoor;
        Assert.True(vm.ConfirmDoorExpansion());
        Assert.True(door.IsConnected);
        Assert.False(door.IsSecurityDoor);
    }

    [Theory]
    [InlineData(DoorType.SecurityDoor)]
    [InlineData(DoorType.MainDoor)]
    [InlineData(DoorType.SecondaryDoor)]
    [InlineData(DoorType.OverloadDoor)]
    public void SecurityDoor_IsAvailableAfterExpandingFromElevatorWithRoomDoor(DoorType type)
    {
        var vm = new LevelLayoutViewModel();
        const string prefab = "Assets/AssetPrefabs/Complex/Mining/Geomorphs/geo_32x32_elevator_shaft_dig_site_04.prefab";
        vm.GridState.InitializeStartingTile(prefab, 0, 0);
        var elevatorDoor = vm.GridState.PlacedDoors.First(d => d.Direction == "Forwards");
        var next = vm.GridState.ExpandFromDoor(elevatorDoor, prefab, DoorType.RoomDoor);
        Assert.NotNull(next);
        Assert.False(elevatorDoor.IsSecurityDoor);

        var nextDoor = vm.GridState.PlacedDoors.First(d => d.Geomorph == next && d.Direction == "Forwards");
        vm.OpenDoorExpansionDialog(nextDoor);
        Assert.True(vm.CanExpandWithSecurityDoor);
        vm.SelectedExpansionDoorType = type;
        Assert.True(vm.ConfirmDoorExpansion());
        Assert.True(nextDoor.IsZoneBoundary);
    }
}
