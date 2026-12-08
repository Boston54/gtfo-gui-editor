using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using GTFO_GUIEditor.Services;

namespace GTFO_GUIEditor.Models;

public class LevelLayoutGridState : INotifyPropertyChanged
{
    private int _gridSize = 40;
    private double _cellDimension = 64.0;
    private double _altitudeOffset = 6.0;
    private ObservableCollection<PlacedGeomorphNode> _placedGeomorphs = new();
    private ObservableCollection<PlacedDoorNode> _placedDoors = new();
    private ObservableCollection<PlacedRoomNode> _placedRooms = new();
    private ObservableCollection<PlacedTriggerNode> _placedTriggers = new();
    private PlacedTriggerNode _dragPreviewTrigger = new();
    private bool _isDraggingTriggerPreview;
    private string _hoverCoordinatesText = string.Empty;
    private bool _hasHoverCoordinates;
    private PlacedRoomNode? _hoveredRoom;
    private double _zoom = 4.0;
    private double _panX = 400.0;
    private double _panY = 300.0;
    private double _viewportWidth = 800;
    private double _viewportHeight = 600;
    private string _currentStartingPrefab = string.Empty;
    private int _nextZoneIndex = 1;
    private readonly Dictionary<(SectorType Sector, int ZoneIndex), ZoneSettings> _zoneSettings = new();

    public LevelLayoutGridState()
    {
        _placedDoors.CollectionChanged += PlacedDoors_CollectionChanged;
    }

    public ZoneSettings GetOrCreateZoneSettings(SectorType sector, int zoneIndex)
    {
        if (!_zoneSettings.TryGetValue((sector, zoneIndex), out var settings))
        {
            settings = new ZoneSettings { Sector = sector, ZoneIndex = zoneIndex };
            _zoneSettings[(sector, zoneIndex)] = settings;
        }

        return settings;
    }

    public ZoneSettings GetOrCreateZoneSettings(int zoneIndex)
    {
        var sector = GetSectorForZone(zoneIndex);
        return GetOrCreateZoneSettings(sector, zoneIndex);
    }

    public ZoneSettings? GetZoneSettings(SectorType sector, int zoneIndex)
    {
        return _zoneSettings.TryGetValue((sector, zoneIndex), out var settings) ? settings : null;
    }

    public IReadOnlyDictionary<(SectorType Sector, int ZoneIndex), ZoneSettings> ZoneSettingsMap => _zoneSettings;

    private void PlacedDoors_CollectionChanged(object? sender,
        System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset)
        {
            // Reset occurred
        }
        else
        {
            if (e.NewItems != null)
            {
                foreach (PlacedDoorNode door in e.NewItems)
                {
                    door.PropertyChanged += OnDoorPropertyChanged;
                }
            }

            if (e.OldItems != null)
            {
                foreach (PlacedDoorNode door in e.OldItems)
                {
                    door.PropertyChanged -= OnDoorPropertyChanged;
                }
            }
        }

        NotifyLegendProperties();
    }

    private void OnDoorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PlacedDoorNode.IsSecurityDoor) ||
            e.PropertyName == nameof(PlacedDoorNode.IsMainDoor) ||
            e.PropertyName == nameof(PlacedDoorNode.IsSecondaryDoor) ||
            e.PropertyName == nameof(PlacedDoorNode.IsOverloadDoor) ||
            e.PropertyName == nameof(PlacedDoorNode.IsConnected) ||
            e.PropertyName == nameof(PlacedDoorNode.IsBlocked) ||
            e.PropertyName == nameof(PlacedDoorNode.DoorBrush) ||
            e.PropertyName == nameof(PlacedDoorNode.DoorType))
        {
            NotifyLegendProperties();
        }
    }

    private void NotifyLegendProperties()
    {
        OnPropertyChanged(nameof(HasSecondaryDoor));
        OnPropertyChanged(nameof(HasOverloadDoor));
        OnPropertyChanged(nameof(HasUnexpandedDoors));
        OnPropertyChanged(nameof(HasConnectedDoors));
        OnPropertyChanged(nameof(HasSecurityDoors));
        OnPropertyChanged(nameof(HasMainDoors));
        OnPropertyChanged(nameof(HasSecondaryDoors));
        OnPropertyChanged(nameof(HasOverloadDoors));
        OnPropertyChanged(nameof(HasBlockedDoors));
    }

    public void RefreshDoorBrushes()
    {
        foreach (var door in PlacedDoors)
        {
            door.NotifyBrushChanged();
        }
        NotifyLegendProperties();
    }

    public void RefreshRoomBrushes()
    {
        foreach (var room in PlacedRooms)
        {
            room.UpdateFillBrush();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool HasSecondaryDoor => PlacedDoors.Any(d => d.IsSecondaryDoor);
    public bool HasOverloadDoor => PlacedDoors.Any(d => d.IsOverloadDoor);

    public bool HasUnexpandedDoors => PlacedDoors.Any(d => !d.IsBlocked && !d.IsZoneBoundary && !d.IsConnected);
    public bool HasConnectedDoors => PlacedDoors.Any(d => !d.IsBlocked && !d.IsZoneBoundary && d.IsConnected);
    public bool HasSecurityDoors => PlacedDoors.Any(d => !d.IsBlocked && d.IsSecurityDoor);
    public bool HasMainDoors => PlacedDoors.Any(d => !d.IsBlocked && d.IsMainDoor);
    public bool HasSecondaryDoors => PlacedDoors.Any(d => !d.IsBlocked && d.IsSecondaryDoor);
    public bool HasOverloadDoors => PlacedDoors.Any(d => !d.IsBlocked && d.IsOverloadDoor);
    public bool HasBlockedDoors => PlacedDoors.Any(d => d.IsBlocked);

    public int GetNextZoneForSector(SectorType sector)
    {
        var zones = PlacedRooms
            .Where(r => r.Sector == sector)
            .Select(r => r.Zone)
            .Distinct()
            .ToList();

        if (zones.Count == 0)
        {
            return 0;
        }

        return zones.Max() + 1;
    }

    public int GetNextZoneId(SectorType sector = SectorType.Main) => GetNextZoneForSector(sector);
    public void ResetZoneIdCounter() => _nextZoneIndex = 1;

    public int GridSize
    {
        get => _gridSize;
        set
        {
            int val = Math.Max(1, value);
            if (SetField(ref _gridSize, val))
            {
                OnPropertyChanged(nameof(TotalWorldSize));
                OnPropertyChanged(nameof(WorldGridWidth));
                OnPropertyChanged(nameof(WorldGridHeight));
                OnPropertyChanged(nameof(WorldGridLeft));
                OnPropertyChanged(nameof(WorldGridTop));
                OnPropertyChanged(nameof(HasGridSizeWarning));
                OnPropertyChanged(nameof(GridSizeWarningMessage));
            }
        }
    }

    public double CellDimension
    {
        get => _cellDimension;
        set
        {
            double val = value > 0 ? value : 64.0;
            if (SetField(ref _cellDimension, val))
            {
                OnPropertyChanged(nameof(TotalWorldSize));
                OnPropertyChanged(nameof(WorldGridWidth));
                OnPropertyChanged(nameof(WorldGridHeight));
                OnPropertyChanged(nameof(WorldGridLeft));
                OnPropertyChanged(nameof(WorldGridTop));
                foreach (var geo in PlacedGeomorphs)
                {
                    geo.CellDimension = val;
                }
            }
        }
    }

    public double AltitudeOffset
    {
        get => _altitudeOffset;
        set
        {
            double val = value > 0 ? value : 6.0;
            if (SetField(ref _altitudeOffset, val))
            {
                foreach (var geo in PlacedGeomorphs)
                {
                    geo.AltitudeOffset = val;
                }
            }
        }
    }

    public double TotalWorldSize => GridSize * CellDimension;
    public double WorldGridWidth => GridSize * CellDimension;
    public double WorldGridHeight => GridSize * CellDimension;
    public double WorldGridLeft => MinGridCoord * CellDimension;
    public double WorldGridTop => MinGridCoord * CellDimension;

    public int MinGridCoord => -(GridSize / 2);
    public int MaxGridCoord => GridSize % 2 == 0 ? (GridSize / 2 - 1) : (GridSize / 2);

    public (int width, int height, int minX, int maxX, int minY, int maxY) GetLayoutBounds()
    {
        if (PlacedGeomorphs.Count == 0)
        {
            return (0, 0, 0, 0, 0, 0);
        }

        int minX = int.MaxValue;
        int maxX = int.MinValue;
        int minY = int.MaxValue;
        int maxY = int.MinValue;

        foreach (var geo in PlacedGeomorphs)
        {
            int geoMinX = geo.GridX;
            int geoMaxX = geo.GridX + geo.WidthInCells - 1;
            int geoMinY = geo.GridY;
            int geoMaxY = geo.GridY + geo.HeightInCells - 1;

            if (geoMinX < minX) minX = geoMinX;
            if (geoMaxX > maxX) maxX = geoMaxX;
            if (geoMinY < minY) minY = geoMinY;
            if (geoMaxY > maxY) maxY = geoMaxY;
        }

        int width = maxX - minX + 1;
        int height = maxY - minY + 1;
        return (width, height, minX, maxX, minY, maxY);
    }

    public bool CheckIfLayoutExceedsGrid(int gridSize)
    {
        if (PlacedGeomorphs.Count == 0) return false;
        var (width, height, minX, maxX, minY, maxY) = GetLayoutBounds();

        int minCoord = -(gridSize / 2);
        int maxCoord = gridSize % 2 == 0 ? (gridSize / 2 - 1) : (gridSize / 2);

        return width > gridSize || height > gridSize ||
               minX < minCoord || maxX > maxCoord ||
               minY < minCoord || maxY > maxCoord;
    }

    public bool HasGridSizeWarning => CheckIfLayoutExceedsGrid(GridSize);

    public string GridSizeWarningMessage
    {
        get
        {
            var (width, height, _, _, _, _) = GetLayoutBounds();
            return
                $"Warning: Current level layout dimensions ({width}x{height} cells) exceed the grid size ({GridSize}x{GridSize}). Increase the grid size in the Complex Resource Set.";
        }
    }

    public ObservableCollection<PlacedGeomorphNode> PlacedGeomorphs
    {
        get => _placedGeomorphs;
        set => SetField(ref _placedGeomorphs, value);
    }

    public ObservableCollection<PlacedDoorNode> PlacedDoors
    {
        get => _placedDoors;
        set => SetField(ref _placedDoors, value);
    }

    public ObservableCollection<PlacedRoomNode> PlacedRooms
    {
        get => _placedRooms;
        set
        {
            if (SetField(ref _placedRooms, value))
            {
                UpdateRoomNumbers();
            }
        }
    }

    public ObservableCollection<PlacedTriggerNode> PlacedTriggers
    {
        get => _placedTriggers;
        set => SetField(ref _placedTriggers, value);
    }

    public PlacedTriggerNode DragPreviewTrigger
    {
        get => _dragPreviewTrigger;
        set => SetField(ref _dragPreviewTrigger, value);
    }

    public bool IsDraggingTriggerPreview
    {
        get => _isDraggingTriggerPreview;
        set => SetField(ref _isDraggingTriggerPreview, value);
    }

    public string HoverCoordinatesText
    {
        get => _hoverCoordinatesText;
        set => SetField(ref _hoverCoordinatesText, value);
    }

    public bool HasHoverCoordinates
    {
        get => _hasHoverCoordinates;
        set => SetField(ref _hasHoverCoordinates, value);
    }

    public void UpdateHoverCoordinates(double x, double y, double z)
    {
        HoverCoordinatesText = $"X: {x:F2}  Y: {y:F2}  Z: {z:F2}";
        HasHoverCoordinates = true;
    }

    public void ClearHoverCoordinates()
    {
        HasHoverCoordinates = false;
    }

    public void UpdateRoomNumbers()
    {
        var zoneCounters = new Dictionary<(SectorType, int), int>();
        foreach (var room in _placedRooms)
        {
            var key = (room.Sector, room.Zone);
            if (!zoneCounters.TryGetValue(key, out int nextNum))
            {
                nextNum = 0;
            }

            room.RoomNumber = nextNum;
            zoneCounters[key] = nextNum + 1;
        }
    }

    public PlacedRoomNode? HoveredRoom
    {
        get => _hoveredRoom;
        set
        {
            if (_hoveredRoom == value) return;
            _hoveredRoom = value;
            UpdateRoomHighlightStates();
            OnPropertyChanged(nameof(HoveredRoom));
        }
    }

    public void UpdateRoomHighlightStates()
    {
        var activeSector = _hoveredRoom?.Sector;
        int? activeZone = _hoveredRoom?.Zone;
        foreach (var room in _placedRooms)
        {
            bool isHovered = room == _hoveredRoom;
            bool isZoneHighlighted = !isHovered && activeZone.HasValue && activeSector.HasValue && room.Sector == activeSector.Value && room.Zone == activeZone.Value;
            room.SetHighlightState(isHovered, isZoneHighlighted);
        }
    }

    public double Zoom
    {
        get => _zoom;
        set
        {
            double clamped = Math.Clamp(value, 0.1, 20.0);
            if (SetField(ref _zoom, clamped))
            {
                OnPropertyChanged(nameof(ZoomPercentage));
            }
        }
    }

    public string ZoomPercentage => $"{Math.Round(Zoom * 100)}%";

    public double PanX
    {
        get => _panX;
        set => SetField(ref _panX, value);
    }

    public double PanY
    {
        get => _panY;
        set => SetField(ref _panY, value);
    }

    public string CurrentStartingPrefab
    {
        get => _currentStartingPrefab;
        set => SetField(ref _currentStartingPrefab, value);
    }

    public double ViewportWidth
    {
        get => _viewportWidth;
        set => SetField(ref _viewportWidth, value);
    }

    public double ViewportHeight
    {
        get => _viewportHeight;
        set => SetField(ref _viewportHeight, value);
    }

    public void Pan(double deltaX, double deltaY)
    {
        PanX += deltaX;
        PanY += deltaY;
    }

    public void ZoomIn(double? centerX = null, double? centerY = null)
    {
        ZoomAt(1.0, centerX ?? (ViewportWidth / 2.0), centerY ?? (ViewportHeight / 2.0));
    }

    public void ZoomOut(double? centerX = null, double? centerY = null)
    {
        ZoomAt(-1.0, centerX ?? (ViewportWidth / 2.0), centerY ?? (ViewportHeight / 2.0));
    }

    public void ZoomAt(double deltaWheel, double mouseX, double mouseY)
    {
        double oldZoom = Zoom;
        double zoomFactor = deltaWheel > 0 ? 1.15 : (1.0 / 1.15);
        double newZoom = Math.Clamp(oldZoom * zoomFactor, 0.1, 20.0);

        if (Math.Abs(newZoom - oldZoom) < 0.0001) return;

        // Zoom relative to mouse position:
        // mouseX = PanX + worldX * oldZoom => worldX = (mouseX - PanX) / oldZoom
        // newPanX = mouseX - worldX * newZoom = mouseX - (mouseX - PanX) * (newZoom / oldZoom)
        PanX = mouseX - (mouseX - PanX) * (newZoom / oldZoom);
        PanY = mouseY - (mouseY - PanY) * (newZoom / oldZoom);
        Zoom = newZoom;
    }

    public void ResetView(double viewportWidth = 800, double viewportHeight = 600)
    {
        ViewportWidth = viewportWidth;
        ViewportHeight = viewportHeight;
        Zoom = 4.0;

        // Center on starting elevator tile (or cell 0,0 center if no geomorph placed yet)
        double targetWorldX = 0.5 * CellDimension;
        double targetWorldY = 0.5 * CellDimension;

        if (PlacedGeomorphs.Count > 0)
        {
            targetWorldX = PlacedGeomorphs[0].WorldX;
            targetWorldY = PlacedGeomorphs[0].WorldY;
        }

        PanX = (viewportWidth / 2.0) - (targetWorldX * Zoom);
        PanY = (viewportHeight / 2.0) - (targetWorldY * Zoom);
    }

    public void Clear()
    {
        foreach (var door in PlacedDoors)
        {
            door.PropertyChanged -= OnDoorPropertyChanged;
        }

        HoveredRoom = null;
        PlacedGeomorphs.Clear();
        PlacedDoors.Clear();
        PlacedRooms.Clear();
        PlacedTriggers.Clear();
        UpdateRoomNumbers();
        OnPropertyChanged(nameof(HasGridSizeWarning));
        OnPropertyChanged(nameof(GridSizeWarningMessage));
    }

    public void InitializeStartingTile(string? startingPrefab, int gridX = 0, int gridY = 0)
    {
        Clear();
        ResetZoneIdCounter();
        CurrentStartingPrefab = startingPrefab ?? string.Empty;

        if (string.IsNullOrWhiteSpace(startingPrefab))
        {
            OnPropertyChanged(nameof(HasGridSizeWarning));
            OnPropertyChanged(nameof(GridSizeWarningMessage));
            return;
        }

        var geoNode = CreateGeomorphNode(startingPrefab, gridX, gridY);
        geoNode.SetRoomSector(0, SectorType.Main);
        geoNode.SetRoomZone(0, 0);
        PlacedGeomorphs.Add(geoNode);

        foreach (var room in geoNode.Rooms)
        {
            if (!PlacedRooms.Contains(room))
            {
                PlacedRooms.Add(room);
            }
        }

        foreach (var door in geoNode.Doors)
        {
            PlacedDoors.Add(door);
        }

        RecalculateSecurityDoorConstraints();

        OnPropertyChanged(nameof(HasGridSizeWarning));
        OnPropertyChanged(nameof(GridSizeWarningMessage));
    }

    public PlacedGeomorphNode? GetGeomorphAt(int cellX, int cellY)
    {
        return PlacedGeomorphs.FirstOrDefault(g => g.OccupiesCell(cellX, cellY));
    }

    public PlacedRoomNode? GetRoomAt(double worldX, double worldY)
    {
        PlacedRoomNode? bestRoom = null;
        double minArea = double.MaxValue;

        foreach (var room in PlacedRooms)
        {
            if (room.IsVisible && room.ContainsWorldPoint(worldX, worldY))
            {
                if (room.Area < minArea)
                {
                    minArea = room.Area;
                    bestRoom = room;
                }
            }
        }

        return bestRoom;
    }

    public PlacedRoomNode? GetRoomForPoint(double posX, double posY)
    {
        double worldX = posX + 32.0;
        double worldY = 32.0 - posY;

        // 1. Check if point is directly on top of a room's navmesh
        var directRoom = GetRoomAt(worldX, worldY);
        if (directRoom != null)
        {
            return directRoom;
        }

        // 2. Fallback: find the closest room by distance to bounding box
        PlacedRoomNode? closestRoom = null;
        double minDistanceSq = double.MaxValue;

        foreach (var room in PlacedRooms.Where(r => r.IsVisible))
        {
            double clampedX = Math.Clamp(worldX, room.BoundsMinX, room.BoundsMaxX);
            double clampedY = Math.Clamp(worldY, room.BoundsMinY, room.BoundsMaxY);
            double dx = worldX - clampedX;
            double dy = worldY - clampedY;
            double distSq = dx * dx + dy * dy;

            if (distSq < minDistanceSq)
            {
                minDistanceSq = distSq;
                closestRoom = room;
            }
        }

        return closestRoom;
    }

    public (SectorType Sector, int Zone, int AreaIndex) GetZoneForPoint(double posX, double posY)
    {
        var room = GetRoomForPoint(posX, posY);
        if (room != null)
        {
            return (room.Sector, room.Zone, room.AreaIndex);
        }

        return (SectorType.Main, 0, 0);
    }

    public double GetHeightAt(double worldX, double worldY)
    {
        double? bestHeight = null;
        double minArea = double.MaxValue;

        foreach (var room in PlacedRooms)
        {
            if (!room.IsVisible) continue;
            double? h = room.GetHeightAtWorldPoint(worldX, worldY);
            if (h.HasValue)
            {
                if (room.Area < minArea)
                {
                    minArea = room.Area;
                    bestHeight = h.Value;
                }
            }
        }

        if (bestHeight.HasValue)
        {
            return bestHeight.Value;
        }

        var fallbackRoom = GetRoomAt(worldX, worldY);
        if (fallbackRoom != null)
        {
            return fallbackRoom.TotalHeight;
        }

        int cellX = (int)Math.Floor(worldX / CellDimension);
        int cellY = (int)Math.Floor(worldY / CellDimension);
        var geo = GetGeomorphAt(cellX, cellY);
        if (geo != null)
        {
            return geo.AltitudeOffsetValue;
        }

        return 0.0;
    }

    public static (double RotatedX, double RotatedY) RotateLocalOffset(double x, double y, double angleDegrees)
    {
        double normAngle = ((angleDegrees % 360) + 360) % 360;
        if (Math.Abs(normAngle - 0) < 0.1) return (x == 0 ? 0 : x, y == 0 ? 0 : y);
        if (Math.Abs(normAngle - 90) < 0.1) return (-y == 0 ? 0 : -y, x == 0 ? 0 : x);
        if (Math.Abs(normAngle - 180) < 0.1) return (-x == 0 ? 0 : -x, -y == 0 ? 0 : -y);
        if (Math.Abs(normAngle - 270) < 0.1) return (y == 0 ? 0 : y, -x == 0 ? 0 : -x);

        double rad = normAngle * Math.PI / 180.0;
        double cos = Math.Cos(rad);
        double sin = Math.Sin(rad);
        double rx = x * cos - y * sin;
        double ry = x * sin + y * cos;
        return (rx == 0 ? 0 : rx, ry == 0 ? 0 : ry);
    }

    public static string RotateDirection(string direction, double angleDegrees)
    {
        if (string.IsNullOrWhiteSpace(direction) || direction == "InZoneArea")
        {
            return direction;
        }

        double normAngle = ((angleDegrees % 360) + 360) % 360;
        int steps = (int)Math.Round(normAngle / 90.0) % 4;
        if (steps == 0) return direction;

        string[] order = { "Forwards", "Right", "Backwards", "Left" };
        int idx = Array.IndexOf(order, direction);
        if (idx >= 0)
        {
            return order[(idx + steps) % 4];
        }

        return direction;
    }

    public List<double> GetValidRotationsForGeomorph(PlacedDoorNode? sourceDoor, string? geomorphPrefab)
    {
        var validRotations = new List<double>();
        if (sourceDoor == null || string.IsNullOrWhiteSpace(geomorphPrefab))
        {
            return validRotations;
        }

        var metadata = GeomorphMetadataService.GetMetadata(geomorphPrefab);
        if (metadata?.AreaDatas == null || metadata.AreaDatas.Count == 0)
        {
            validRotations.Add(0.0);
            return validRotations;
        }

        var (targetX, targetY, _) = GetExpansionTargetCell(sourceDoor);

        int baseWidth = 1;
        int baseHeight = 1;
        string lowerPath = geomorphPrefab.ToLowerInvariant();
        if (lowerPath.Contains("128x128") || lowerPath.Contains("2x2"))
        {
            baseWidth = 2;
            baseHeight = 2;
        }
        else if (lowerPath.Contains("128x64") || lowerPath.Contains("2x1"))
        {
            baseWidth = 2;
            baseHeight = 1;
        }
        else if (lowerPath.Contains("64x128") || lowerPath.Contains("1x2"))
        {
            baseWidth = 1;
            baseHeight = 2;
        }

        double[] candidateAngles = { 0.0, 90.0, 180.0, 270.0 };
        foreach (double angle in candidateAngles)
        {
            double normAngle = ((angle % 360) + 360) % 360;
            int widthInCells = (Math.Abs(normAngle - 90) < 0.1 || Math.Abs(normAngle - 270) < 0.1)
                ? baseHeight
                : baseWidth;
            int heightInCells = (Math.Abs(normAngle - 90) < 0.1 || Math.Abs(normAngle - 270) < 0.1)
                ? baseWidth
                : baseHeight;

            double tempWorldLeft = targetX * CellDimension;
            double tempWorldTop = targetY * CellDimension;
            double tempWorldCenterX = tempWorldLeft + (widthInCells * CellDimension) / 2.0;
            double tempWorldCenterY = tempWorldTop + (heightInCells * CellDimension) / 2.0;

            bool hasMatchingDoor = false;
            foreach (var ad in metadata.AreaDatas)
            {
                if (ad.ExpanderDatas == null) continue;
                foreach (var exp in ad.ExpanderDatas)
                {
                    if (exp.AreaTo < 0) // External expander
                    {
                        var (localX, localY) =
                            RotateLocalOffset(exp.ExpanderPosition.X, -exp.ExpanderPosition.Z, angle);
                        double expWorldX = tempWorldCenterX + localX;
                        double expWorldY = tempWorldCenterY + localY;
                        double dist = Math.Sqrt(Math.Pow(expWorldX - sourceDoor.WorldX, 2) +
                                                Math.Pow(expWorldY - sourceDoor.WorldY, 2));
                        if (dist < 10.0)
                        {
                            hasMatchingDoor = true;
                            break;
                        }
                    }
                }

                if (hasMatchingDoor) break;
            }

            if (hasMatchingDoor)
            {
                validRotations.Add(angle);
            }
        }

        return validRotations;
    }

    public (int targetX, int targetY, string directionName) GetExpansionTargetCell(PlacedDoorNode door)
    {
        var geo = door.Geomorph;
        string dir = door.Direction?.ToLowerInvariant() ?? string.Empty;

        if (dir.Contains("forward") || dir.Contains("north"))
        {
            return (geo.GridX, geo.GridY - 1, "North (Forwards)");
        }

        if (dir.Contains("backward") || dir.Contains("south"))
        {
            return (geo.GridX, geo.GridY + geo.HeightInCells, "South (Backwards)");
        }

        if (dir.Contains("left") || dir.Contains("west"))
        {
            return (geo.GridX - 1, geo.GridY, "West (Left)");
        }

        if (dir.Contains("right") || dir.Contains("east"))
        {
            return (geo.GridX + geo.WidthInCells, geo.GridY, "East (Right)");
        }

        // Coordinate-based fallback relative to geomorph center
        if (door.LocalY <= -20)
        {
            return (geo.GridX, geo.GridY - 1, "North (Forwards)");
        }

        if (door.LocalY >= 20)
        {
            return (geo.GridX, geo.GridY + geo.HeightInCells, "South (Backwards)");
        }

        if (door.LocalX <= -20)
        {
            return (geo.GridX - 1, geo.GridY, "West (Left)");
        }

        if (door.LocalX >= 20)
        {
            return (geo.GridX + geo.WidthInCells, geo.GridY, "East (Right)");
        }

        return (geo.GridX, geo.GridY - 1, "North (Forwards)");
    }

    public PlacedGeomorphNode? ExpandFromDoor(PlacedDoorNode sourceDoor, string geomorphPrefab, bool isSecurityDoor)
    {
        return ExpandFromDoor(sourceDoor, geomorphPrefab, isSecurityDoor ? DoorType.SecurityDoor : DoorType.RoomDoor);
    }

    public PlacedGeomorphNode? ExpandFromDoor(PlacedDoorNode sourceDoor, string geomorphPrefab,
        DoorType doorType = DoorType.RoomDoor, double? rotationAngle = null, GeomorphAltitude? altitude = null,
        uint? lighting = null)
    {
        if (sourceDoor.IsInternal) return null;

        var (targetX, targetY, _) = GetExpansionTargetCell(sourceDoor);
        int minCoord = -(GridSize / 2);
        int maxCoord = GridSize % 2 == 0 ? (GridSize / 2 - 1) : (GridSize / 2);
        if (targetX < minCoord || targetX > maxCoord || targetY < minCoord || targetY > maxCoord)
        {
            return null;
        }

        // Determine actual rotation angle to apply
        double actualRotation = 0.0;
        if (rotationAngle.HasValue)
        {
            actualRotation = rotationAngle.Value;
        }
        else
        {
            var validRotations = GetValidRotationsForGeomorph(sourceDoor, geomorphPrefab);
            actualRotation = validRotations.Count > 0 ? validRotations[0] : 0.0;
        }

        int baseWidth = 1;
        int baseHeight = 1;
        string lowerPath = geomorphPrefab.ToLowerInvariant();
        if (lowerPath.Contains("128x128") || lowerPath.Contains("2x2"))
        {
            baseWidth = 2;
            baseHeight = 2;
        }
        else if (lowerPath.Contains("128x64") || lowerPath.Contains("2x1"))
        {
            baseWidth = 2;
            baseHeight = 1;
        }
        else if (lowerPath.Contains("64x128") || lowerPath.Contains("1x2"))
        {
            baseWidth = 1;
            baseHeight = 2;
        }

        double normAngle = ((actualRotation % 360) + 360) % 360;
        int widthInCells = (Math.Abs(normAngle - 90) < 0.1 || Math.Abs(normAngle - 270) < 0.1) ? baseHeight : baseWidth;
        int heightInCells = (Math.Abs(normAngle - 90) < 0.1 || Math.Abs(normAngle - 270) < 0.1)
            ? baseWidth
            : baseHeight;

        for (int cx = targetX; cx < targetX + widthInCells; cx++)
        {
            for (int cy = targetY; cy < targetY + heightInCells; cy++)
            {
                if (cx < minCoord || cx > maxCoord || cy < minCoord || cy > maxCoord) return null;
                if (GetGeomorphAt(cx, cy) != null) return null;
            }
        }

        SectorType sourceSector = sourceDoor.Geomorph?.GetRoomSector(sourceDoor.AreaFrom) ?? SectorType.Main;
        int sourceZone = sourceDoor.Geomorph?.GetRoomZone(sourceDoor.AreaFrom) ?? 0;

        SectorType targetSector = sourceSector;
        if (doorType == DoorType.SecondaryDoor || sourceDoor.IsSecondaryDoor)
        {
            targetSector = SectorType.Secondary;
        }
        else if (doorType == DoorType.OverloadDoor || sourceDoor.IsOverloadDoor)
        {
            targetSector = SectorType.Overload;
        }

        bool isZoneBoundary = (doorType != DoorType.RoomDoor || targetSector != sourceSector);
        int targetZone = isZoneBoundary ? GetNextZoneForSector(targetSector) : sourceZone;

        // Find which area in the new geomorph connects to sourceDoor
        var metadata = GeomorphMetadataService.GetMetadata(geomorphPrefab) ?? new GeomorphMetadata
        {
            GeoAssetLink = geomorphPrefab
        };

        int connectingArea = 0;
        double bestDist = double.MaxValue;

        double tempWorldLeft = targetX * CellDimension;
        double tempWorldTop = targetY * CellDimension;
        double tempWorldCenterX = tempWorldLeft + (widthInCells * CellDimension) / 2.0;
        double tempWorldCenterY = tempWorldTop + (heightInCells * CellDimension) / 2.0;

        if (metadata.AreaDatas != null)
        {
            for (int a = 0; a < metadata.AreaDatas.Count; a++)
            {
                var ad = metadata.AreaDatas[a];
                if (ad.ExpanderDatas == null) continue;

                foreach (var exp in ad.ExpanderDatas)
                {
                    if (exp.AreaTo < 0) // External expander
                    {
                        var (localX, localY) = RotateLocalOffset(exp.ExpanderPosition.X, -exp.ExpanderPosition.Z,
                            actualRotation);
                        double expWorldX = tempWorldCenterX + localX;
                        double expWorldY = tempWorldCenterY + localY;
                        double dist = Math.Sqrt(Math.Pow(expWorldX - sourceDoor.WorldX, 2) +
                                                Math.Pow(expWorldY - sourceDoor.WorldY, 2));
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            connectingArea = a;
                        }
                    }
                }
            }
        }

        GeomorphAltitude actualAltitude = altitude ?? sourceDoor.Altitude;
        uint actualLighting = lighting ?? 0;
        var newGeo = CreateGeomorphNode(geomorphPrefab, targetX, targetY, initialAreaIndex: connectingArea,
            rotationAngle: actualRotation, altitude: actualAltitude, lighting: actualLighting);
        newGeo.SetRoomSector(connectingArea, targetSector);
        newGeo.SetRoomZone(connectingArea, targetZone);
        if (isZoneBoundary && actualLighting > 0)
        {
            GetOrCreateZoneSettings(targetSector, targetZone).Lighting = actualLighting;
        }

        PlacedGeomorphs.Add(newGeo);

        foreach (var room in newGeo.Rooms)
        {
            if (!PlacedRooms.Contains(room))
            {
                PlacedRooms.Add(room);
            }
        }

        foreach (var door in newGeo.Doors)
        {
            PlacedDoors.Add(door);
        }

        ConnectAdjacentDoors(newGeo, sourceDoor, doorType);
        RecalculateSecurityDoorConstraints();

        OnPropertyChanged(nameof(HasGridSizeWarning));
        OnPropertyChanged(nameof(GridSizeWarningMessage));
        OnPropertyChanged(nameof(HasSecondaryDoor));
        OnPropertyChanged(nameof(HasOverloadDoor));

        return newGeo;
    }

    public int GenerateRoomFromDoor(PlacedDoorNode roomDoor, bool isSecurityDoor)
    {
        return GenerateRoomFromDoor(roomDoor, isSecurityDoor ? DoorType.SecurityDoor : DoorType.RoomDoor);
    }

    public int GenerateRoomFromDoor(PlacedDoorNode roomDoor, DoorType doorType = DoorType.RoomDoor,
        uint? lighting = null)
    {
        if (!roomDoor.IsInternal || roomDoor.Geomorph == null) return -1;

        var geo = roomDoor.Geomorph;
        int targetArea = -1;
        int sourceArea = -1;

        if (!geo.IsRoomGenerated(roomDoor.AreaFrom) && geo.IsRoomGenerated(roomDoor.AreaTo))
        {
            targetArea = roomDoor.AreaFrom;
            sourceArea = roomDoor.AreaTo;
        }
        else if (!geo.IsRoomGenerated(roomDoor.AreaTo) && geo.IsRoomGenerated(roomDoor.AreaFrom))
        {
            targetArea = roomDoor.AreaTo;
            sourceArea = roomDoor.AreaFrom;
        }

        if (targetArea >= 0 && sourceArea >= 0)
        {
            SectorType sourceSector = geo.GetRoomSector(sourceArea);
            int sourceZone = geo.GetRoomZone(sourceArea);

            SectorType targetSector = sourceSector;
            if (doorType == DoorType.SecondaryDoor || roomDoor.IsSecondaryDoor)
            {
                targetSector = SectorType.Secondary;
            }
            else if (doorType == DoorType.OverloadDoor || roomDoor.IsOverloadDoor)
            {
                targetSector = SectorType.Overload;
            }

            bool isZoneBoundary = (doorType != DoorType.RoomDoor || roomDoor.IsZoneBoundary || targetSector != sourceSector);
            int targetZone = isZoneBoundary ? GetNextZoneForSector(targetSector) : sourceZone;
            geo.SetRoomSector(targetArea, targetSector);
            geo.SetRoomZone(targetArea, targetZone);
            if (isZoneBoundary && lighting.HasValue && lighting.Value > 0)
            {
                GetOrCreateZoneSettings(targetSector, targetZone).Lighting = lighting.Value;
            }

            var newDoors = GenerateDoorsForRoom(geo, targetArea);
            foreach (var door in newDoors)
            {
                PlacedDoors.Add(door);
            }
        }

        if (geo.IsRoomGenerated(roomDoor.AreaFrom) && geo.IsRoomGenerated(roomDoor.AreaTo))
        {
            roomDoor.IsConnected = true;
        }

        if (doorType != DoorType.RoomDoor)
        {
            roomDoor.DoorType = doorType;
        }

        RecalculateSecurityDoorConstraints();
        OnPropertyChanged(nameof(HasSecondaryDoor));
        OnPropertyChanged(nameof(HasOverloadDoor));
        return targetArea;
    }

    public void ToggleSecurityDoor(PlacedDoorNode door)
    {
        door.IsSecurityDoor = !door.IsSecurityDoor;
        if (door.ConnectedDoor != null)
        {
            door.ConnectedDoor.IsSecurityDoor = door.IsSecurityDoor;
        }

        RecalculateSecurityDoorConstraints();
        OnPropertyChanged(nameof(HasSecondaryDoor));
        OnPropertyChanged(nameof(HasOverloadDoor));
    }

    public void ConnectAdjacentDoors(PlacedGeomorphNode newGeo, PlacedDoorNode? sourceDoor = null,
        bool isSecurityDoor = false)
    {
        ConnectAdjacentDoors(newGeo, sourceDoor, isSecurityDoor ? DoorType.SecurityDoor : DoorType.RoomDoor);
    }

    public void ConnectAdjacentDoors(PlacedGeomorphNode newGeo, PlacedDoorNode? sourceDoor = null,
        DoorType doorType = DoorType.RoomDoor)
    {
        if (sourceDoor != null)
        {
            sourceDoor.IsConnected = true;
            if (doorType != DoorType.RoomDoor)
            {
                sourceDoor.DoorType = doorType;
            }

            // Find matching facing door on newGeo
            PlacedDoorNode? matchingDoor = null;
            double bestDist = double.MaxValue;

            foreach (var door in newGeo.Doors.Where(d => !d.IsInternal))
            {
                double dist = Math.Sqrt(Math.Pow(door.WorldX - sourceDoor.WorldX, 2) +
                                        Math.Pow(door.WorldY - sourceDoor.WorldY, 2));
                if (dist < bestDist)
                {
                    bestDist = dist;
                    matchingDoor = door;
                }
            }

            if (matchingDoor != null && bestDist < 10.0)
            {
                matchingDoor.IsConnected = true;
                matchingDoor.ConnectedDoor = sourceDoor;
                sourceDoor.ConnectedDoor = matchingDoor;
                if (doorType != DoorType.RoomDoor)
                {
                    matchingDoor.DoorType = doorType;
                }
            }
        }

        // Also connect any other facing external doors between newGeo and other placed geomorphs
        foreach (var door in newGeo.Doors.Where(d => !d.IsInternal && d.ConnectedDoor == null))
        {
            foreach (var otherDoor in PlacedDoors.Where(d =>
                         !d.IsInternal && d.Geomorph != newGeo && d.ConnectedDoor == null))
            {
                double dist = Math.Sqrt(Math.Pow(door.WorldX - otherDoor.WorldX, 2) +
                                        Math.Pow(door.WorldY - otherDoor.WorldY, 2));
                if (dist < 4.0)
                {
                    door.ConnectedDoor = otherDoor;
                    otherDoor.ConnectedDoor = door;
                    break;
                }
            }
        }
    }

    public void RecalculateSecurityDoorConstraints()
    {
        if (PlacedGeomorphs.Count == 0) return;

        var rootGeo = PlacedGeomorphs[0];

        // Pre-pair any facing external doors that are close to each other
        foreach (var d in PlacedDoors.Where(d => !d.IsInternal))
        {
            if (d.ConnectedDoor != null) continue;
            var other = PlacedDoors.FirstOrDefault(od =>
                !od.IsInternal &&
                od.Geomorph != d.Geomorph &&
                od.ConnectedDoor == null &&
                Math.Sqrt(Math.Pow(d.WorldX - od.WorldX, 2) + Math.Pow(d.WorldY - od.WorldY, 2)) < 4.0);

            if (other != null)
            {
                d.ConnectedDoor = other;
                other.ConnectedDoor = d;
            }
        }

        // Traverse layout from root (Starting elevator room 0) using BFS to assign Sector and Zone IDs to all generated rooms
        var roomZones = new Dictionary<(string geoId, int areaIdx), int>();
        var roomSectors = new Dictionary<(string geoId, int areaIdx), SectorType>();
        var visited = new HashSet<(string geoId, int areaIdx)>();
        var primaryZoneConnections = new Dictionary<string, (PlacedDoorNode d1, PlacedDoorNode? d2)>();

        var nextZonePerSector = new Dictionary<SectorType, int>
        {
            [SectorType.Main] = 1,
            [SectorType.Secondary] = 0,
            [SectorType.Overload] = 0
        };

        var queue = new Queue<((PlacedGeomorphNode geo, int areaIdx) room, SectorType sector, int zone)>();

        var rootRoom = (rootGeo, 0);
        visited.Add((rootGeo.Id, 0));
        roomZones[(rootGeo.Id, 0)] = 0;
        roomSectors[(rootGeo.Id, 0)] = SectorType.Main;
        queue.Enqueue((rootRoom, SectorType.Main, 0));

        while (queue.Count > 0)
        {
            var (curr, currSector, currZone) = queue.Dequeue();

            // Internal door connections from PlacedDoors (only follow connected doors or zone boundaries)
            foreach (var d in PlacedDoors.Where(d =>
                         d.IsInternal && d.Geomorph == curr.geo && (d.IsConnected || d.IsZoneBoundary)))
            {
                int neighborArea = -1;
                if (d.AreaFrom == curr.areaIdx)
                {
                    neighborArea = d.AreaTo;
                }
                else if (d.AreaTo == curr.areaIdx)
                {
                    neighborArea = d.AreaFrom;
                }

                if (neighborArea >= 0 && curr.geo.IsRoomGenerated(neighborArea))
                {
                    var neighborKey = (curr.geo.Id, neighborArea);
                    if (visited.Add(neighborKey))
                    {
                        SectorType nextSector = currSector;
                        if (d.IsSecondaryDoor || d.DoorType == DoorType.SecondaryDoor) nextSector = SectorType.Secondary;
                        else if (d.IsOverloadDoor || d.DoorType == DoorType.OverloadDoor) nextSector = SectorType.Overload;

                        int targetZone;
                        if (d.IsZoneBoundary || nextSector != currSector)
                        {
                            targetZone = nextZonePerSector[nextSector]++;
                            string pairKey = GetZonePairKey(currSector, currZone, nextSector, targetZone);
                            if (!primaryZoneConnections.ContainsKey(pairKey))
                            {
                                primaryZoneConnections[pairKey] = (d, null);
                            }
                        }
                        else
                        {
                            targetZone = currZone;
                        }

                        roomZones[neighborKey] = targetZone;
                        roomSectors[neighborKey] = nextSector;
                        queue.Enqueue(((curr.geo, neighborArea), nextSector, targetZone));
                    }
                }
            }

            // External connected doors to other geomorphs from PlacedDoors (only follow connected doors or zone boundaries)
            foreach (var d in PlacedDoors.Where(d =>
                         !d.IsInternal && d.Geomorph == curr.geo && d.AreaFrom == curr.areaIdx &&
                         d.ConnectedDoor != null &&
                         (d.IsConnected || d.IsZoneBoundary || d.ConnectedDoor.IsZoneBoundary)))
            {
                var otherDoor = d.ConnectedDoor!;
                var otherGeo = otherDoor.Geomorph;
                if (otherGeo != null && otherGeo.IsRoomGenerated(otherDoor.AreaFrom))
                {
                    var neighborKey = (otherGeo.Id, otherDoor.AreaFrom);
                    if (visited.Add(neighborKey))
                    {
                        SectorType nextSector = currSector;
                        if (d.IsSecondaryDoor || otherDoor.IsSecondaryDoor || d.DoorType == DoorType.SecondaryDoor ||
                            otherDoor.DoorType == DoorType.SecondaryDoor) nextSector = SectorType.Secondary;
                        else if (d.IsOverloadDoor || otherDoor.IsOverloadDoor || d.DoorType == DoorType.OverloadDoor ||
                                 otherDoor.DoorType == DoorType.OverloadDoor) nextSector = SectorType.Overload;

                        int targetZone;
                        if (d.IsZoneBoundary || otherDoor.IsZoneBoundary || nextSector != currSector)
                        {
                            targetZone = nextZonePerSector[nextSector]++;
                            string pairKey = GetZonePairKey(currSector, currZone, nextSector, targetZone);
                            if (!primaryZoneConnections.ContainsKey(pairKey))
                            {
                                primaryZoneConnections[pairKey] = (d, otherDoor);
                            }
                        }
                        else
                        {
                            targetZone = currZone;
                        }

                        roomZones[neighborKey] = targetZone;
                        roomSectors[neighborKey] = nextSector;
                        queue.Enqueue(((otherGeo, otherDoor.AreaFrom), nextSector, targetZone));
                    }
                }
            }
        }

        // Handle any disconnected rooms (if any)
        foreach (var geo in PlacedGeomorphs)
        {
            foreach (var area in geo.GeneratedRooms)
            {
                var key = (geo.Id, area);
                if (!visited.Contains(key))
                {
                    SectorType startSector = geo.GetRoomSector(area);
                    int startZone = geo.GetRoomZone(area);
                    visited.Add(key);
                    roomZones[key] = startZone;
                    roomSectors[key] = startSector;
                    queue.Enqueue(((geo, area), startSector, startZone));

                    while (queue.Count > 0)
                    {
                        var (curr, currSector, currZone) = queue.Dequeue();

                        // Internal door connections
                        foreach (var d in PlacedDoors.Where(d =>
                                     d.IsInternal && d.Geomorph == curr.geo && (d.IsConnected || d.IsZoneBoundary)))
                        {
                            int neighborArea = -1;
                            if (d.AreaFrom == curr.areaIdx) neighborArea = d.AreaTo;
                            else if (d.AreaTo == curr.areaIdx) neighborArea = d.AreaFrom;

                            if (neighborArea >= 0 && curr.geo.IsRoomGenerated(neighborArea))
                            {
                                var neighborKey = (curr.geo.Id, neighborArea);
                                if (visited.Add(neighborKey))
                                {
                                    SectorType nextSector = currSector;
                                    if (d.IsSecondaryDoor || d.DoorType == DoorType.SecondaryDoor) nextSector = SectorType.Secondary;
                                    else if (d.IsOverloadDoor || d.DoorType == DoorType.OverloadDoor) nextSector = SectorType.Overload;

                                    int targetZone = (d.IsZoneBoundary || nextSector != currSector)
                                        ? nextZonePerSector[nextSector]++
                                        : currZone;
                                    roomZones[neighborKey] = targetZone;
                                    roomSectors[neighborKey] = nextSector;
                                    queue.Enqueue(((curr.geo, neighborArea), nextSector, targetZone));
                                }
                            }
                        }

                        // External door connections
                        foreach (var d in PlacedDoors.Where(d =>
                                     !d.IsInternal && d.Geomorph == curr.geo && d.AreaFrom == curr.areaIdx &&
                                     d.ConnectedDoor != null &&
                                     (d.IsConnected || d.IsZoneBoundary || d.ConnectedDoor.IsZoneBoundary)))
                        {
                            var otherDoor = d.ConnectedDoor!;
                            var otherGeo = otherDoor.Geomorph;
                            if (otherGeo != null && otherGeo.IsRoomGenerated(otherDoor.AreaFrom))
                            {
                                var neighborKey = (otherGeo.Id, otherDoor.AreaFrom);
                                if (visited.Add(neighborKey))
                                {
                                    SectorType nextSector = currSector;
                                    if (d.IsSecondaryDoor || otherDoor.IsSecondaryDoor || d.DoorType == DoorType.SecondaryDoor ||
                                        otherDoor.DoorType == DoorType.SecondaryDoor) nextSector = SectorType.Secondary;
                                    else if (d.IsOverloadDoor || otherDoor.IsOverloadDoor || d.DoorType == DoorType.OverloadDoor ||
                                             otherDoor.DoorType == DoorType.OverloadDoor) nextSector = SectorType.Overload;

                                    int targetZone = (d.IsZoneBoundary || otherDoor.IsZoneBoundary || nextSector != currSector)
                                        ? nextZonePerSector[nextSector]++
                                        : currZone;
                                    roomZones[neighborKey] = targetZone;
                                    roomSectors[neighborKey] = nextSector;
                                    queue.Enqueue(((otherGeo, otherDoor.AreaFrom), nextSector, targetZone));
                                }
                            }
                        }
                    }
                }
            }
        }

        // The traversal identifies connected zones, but its order is spatial rather than creation order.
        // Sort those zones by their previous indices before compacting them within each sector.
        var oldZones = PlacedGeomorphs
            .SelectMany(geo => geo.GeneratedRooms.Select(area => new
            {
                Key = (geo.Id, area),
                Sector = geo.GetRoomSector(area),
                Zone = geo.GetRoomZone(area)
            }))
            .Where(room => roomZones.ContainsKey(room.Key))
            .ToList();
        if (!oldZones.Any(room => room.Key == (rootGeo.Id, 0)))
        {
            oldZones.Add(new { Key = (rootGeo.Id, 0), Sector = SectorType.Main, Zone = 0 });
        }
        var orderedZones = oldZones
            .GroupBy(room => (Sector: roomSectors[room.Key], Zone: roomZones[room.Key]))
            .GroupBy(group => group.Key.Sector);
        var traversalRemap = new Dictionary<(SectorType Sector, int Zone), int>();
        foreach (var sectorGroups in orderedZones)
        {
            int index = 0;
            foreach (var group in sectorGroups
                         .OrderBy(g => g.Key.Sector == SectorType.Main && g.Key.Zone == 0 ? -1 :
                             g.Where(r => r.Sector == g.Key.Sector).Select(r => r.Zone).DefaultIfEmpty(int.MaxValue).Min())
                         .ThenBy(g => g.Key.Zone))
            {
                traversalRemap[group.Key] = index++;
            }
        }

        var remappedConnections = new Dictionary<string, (PlacedDoorNode d1, PlacedDoorNode? d2)>();
        foreach (var pair in primaryZoneConnections.Values)
        {
            var first = pair.d1;
            var second = pair.d2;
            var firstKey = (first.Geomorph!.Id, first.AreaFrom);
            var secondKey = second != null
                ? (second.Geomorph!.Id, second.AreaFrom)
                : (first.Geomorph.Id, first.AreaTo);
            if (!roomZones.ContainsKey(firstKey) || !roomZones.ContainsKey(secondKey)) continue;
            var firstSector = roomSectors[firstKey];
            var secondSector = roomSectors[secondKey];
            var key = GetZonePairKey(firstSector, traversalRemap[(firstSector, roomZones[firstKey])],
                secondSector, traversalRemap[(secondSector, roomZones[secondKey])]);
            remappedConnections[key] = pair;
        }
        primaryZoneConnections = remappedConnections;
        foreach (var key in roomZones.Keys.ToList())
        {
            roomZones[key] = traversalRemap[(roomSectors[key], roomZones[key])];
        }

        var zoneRemap = new Dictionary<(SectorType Sector, int Zone), (SectorType Sector, int Zone)>();
        foreach (var geo in PlacedGeomorphs)
        {
            foreach (var area in geo.GeneratedRooms)
            {
                var key = (geo.Id, area);
                if (roomZones.TryGetValue(key, out int z))
                {
                    var newSector = roomSectors[key];
                    var oldSector = geo.GetRoomSector(area);
                    var oldZone = geo.GetRoomZone(area);
                    zoneRemap[(oldSector, oldZone)] = (newSector, z);

                    geo.SetRoomSector(area, newSector);
                    geo.SetRoomZone(area, z);
                }
            }
        }

        if (zoneRemap.Count > 0)
        {
            // Remap _zoneSettings
            var remappedZoneSettings = new Dictionary<(SectorType, int), ZoneSettings>();
            foreach (var kvp in _zoneSettings)
            {
                if (zoneRemap.TryGetValue(kvp.Key, out var newKey))
                {
                    var zs = kvp.Value;
                    zs.Sector = newKey.Sector;
                    zs.ZoneIndex = newKey.Zone;
                    remappedZoneSettings[newKey] = zs;
                }
            }
            _zoneSettings.Clear();
            foreach (var kvp in remappedZoneSettings)
            {
                _zoneSettings[kvp.Key] = kvp.Value;
            }

            // Remap door terminal and progression puzzle candidate zones
            foreach (var door in PlacedDoors)
            {
                if (door.TurnOffAlarmOnTerminal && door.Geomorph != null)
                {
                    var doorSec = door.Geomorph.GetRoomSector(door.AreaFrom);
                    if (zoneRemap.TryGetValue((doorSec, door.TerminalZone), out var newTz))
                    {
                        door.TerminalZone = newTz.Zone;
                    }
                }

                foreach (var cz in door.ProgressionPuzzleCandidateZones)
                {
                    SectorType candSec = cz.DimensionIndex switch
                    {
                        "Secondary" or "SecondaryLayer" => SectorType.Secondary,
                        "Third" or "ThirdLayer" or "Overload" or "OverloadLayer" => SectorType.Overload,
                        _ => SectorType.Main
                    };
                    if (zoneRemap.TryGetValue((candSec, cz.Zone), out var newCz))
                    {
                        cz.Zone = newCz.Zone;
                    }
                }
            }
        }

        _nextZoneIndex = Math.Max(_nextZoneIndex, nextZonePerSector.Values.Max());

        // Validate all internal doors
        var internalGroups = PlacedDoors
            .Where(d => d.IsInternal && d.Geomorph != null)
            .GroupBy(d => $"{d.Geomorph.Id}_{Math.Min(d.AreaFrom, d.AreaTo)}_{Math.Max(d.AreaFrom, d.AreaTo)}");

        foreach (var group in internalGroups)
        {
            var first = group.First();
            var geo = first.Geomorph;
            bool isBothGenerated = geo.IsRoomGenerated(first.AreaFrom) && geo.IsRoomGenerated(first.AreaTo);

            var secDoor = group.FirstOrDefault(d => d.IsZoneBoundary);

            if (secDoor != null)
            {
                // If a security door exists between these areas, alternate parallel doors are always blocked
                foreach (var d in group)
                {
                    if (d == secDoor)
                    {
                        d.IsBlocked = false;
                        d.IsConnected = isBothGenerated;
                    }
                    else
                    {
                        d.IsBlocked = true;
                        d.IsConnected = false;
                    }
                }
            }
            else if (!isBothGenerated)
            {
                // If one of the rooms is not yet generated, internal doors remain open as expansion opportunities
                foreach (var d in group)
                {
                    d.IsBlocked = false;
                    d.IsConnected = false;
                }
            }
            else
            {
                var s1 = geo.GetRoomSector(first.AreaFrom);
                var s2 = geo.GetRoomSector(first.AreaTo);
                int z1 = geo.GetRoomZone(first.AreaFrom);
                int z2 = geo.GetRoomZone(first.AreaTo);

                if (s1 == s2 && z1 == z2)
                {
                    foreach (var d in group)
                    {
                        d.IsBlocked = false;
                        d.IsConnected = true;
                    }
                }
                else
                {
                    // Different zones: check if one of the doors is the primary security / zone boundary door
                    string pairKey = GetZonePairKey(s1, z1, s2, z2);
                    primaryZoneConnections.TryGetValue(pairKey, out var primaryPair);

                    var primarySecDoor = group.FirstOrDefault(d => d == primaryPair.d1 || d == primaryPair.d2);
                    if (primarySecDoor != null)
                    {
                        var primaryDoorType = primarySecDoor.DoorType != DoorType.RoomDoor
                            ? primarySecDoor.DoorType
                            : DoorType.SecurityDoor;
                        foreach (var d in group)
                        {
                            if (d == primarySecDoor)
                            {
                                d.IsBlocked = false;
                                d.IsConnected = true;
                                d.DoorType = primaryDoorType;
                            }
                            else
                            {
                                d.IsBlocked = true;
                                d.IsConnected = false;
                            }
                        }
                    }
                    else
                    {
                        // Both generated, different zones without being the primary zone connection -> blocked
                        foreach (var d in group)
                        {
                            d.IsBlocked = true;
                            d.IsConnected = false;
                        }
                    }
                }
            }
        }

        // Validate all external doors
        var externalGroups = PlacedDoors
            .Where(d => !d.IsInternal && d.Geomorph != null)
            .GroupBy(d =>
            {
                if (d.ConnectedDoor?.Geomorph != null)
                {
                    string k1 = $"{d.Geomorph.Id}:{d.AreaFrom}";
                    string k2 = $"{d.ConnectedDoor.Geomorph.Id}:{d.ConnectedDoor.AreaFrom}";
                    return string.CompareOrdinal(k1, k2) < 0 ? $"{k1}__{k2}" : $"{k2}__{k1}";
                }

                return d.Id;
            });

        foreach (var group in externalGroups)
        {
            var first = group.First();
            if (first.ConnectedDoor?.Geomorph == null)
            {
                foreach (var d in group)
                {
                    d.IsConnected = false;
                    d.IsBlocked = false;
                }

                continue;
            }

            var otherDoor = first.ConnectedDoor;
            var geo1 = first.Geomorph;
            var geo2 = otherDoor.Geomorph!;

            bool isBothGenerated = geo1.IsRoomGenerated(first.AreaFrom) && geo2.IsRoomGenerated(otherDoor.AreaFrom);

            var secDoor = group.FirstOrDefault(d => d.IsZoneBoundary || (d.ConnectedDoor?.IsZoneBoundary ?? false));
            if (secDoor != null)
            {
                var partner = secDoor.ConnectedDoor;
                var primaryDoorType = secDoor.DoorType != DoorType.RoomDoor
                    ? secDoor.DoorType
                    : (partner?.DoorType ?? DoorType.SecurityDoor);
                if (primaryDoorType == DoorType.RoomDoor) primaryDoorType = DoorType.SecurityDoor;

                foreach (var d in group)
                {
                    if (d == secDoor || d == partner)
                    {
                        d.IsBlocked = false;
                        d.IsConnected = isBothGenerated;
                        d.DoorType = primaryDoorType;
                    }
                    else
                    {
                        d.IsBlocked = true;
                        d.IsConnected = false;
                    }
                }
            }
            else if (!isBothGenerated)
            {
                foreach (var d in group)
                {
                    d.IsConnected = false;
                    d.IsBlocked = false;
                }
            }
            else
            {
                var s1 = geo1.GetRoomSector(first.AreaFrom);
                var s2 = geo2.GetRoomSector(otherDoor.AreaFrom);
                int z1 = geo1.GetRoomZone(first.AreaFrom);
                int z2 = geo2.GetRoomZone(otherDoor.AreaFrom);

                if (s1 == s2 && z1 == z2)
                {
                    foreach (var d in group)
                    {
                        d.IsBlocked = false;
                        d.IsConnected = true;
                    }
                }
                else
                {
                    // Different zones: only the single primary security door can connect them
                    string pairKey = GetZonePairKey(s1, z1, s2, z2);
                    primaryZoneConnections.TryGetValue(pairKey, out var primaryPair);

                    var primarySecDoor = group.FirstOrDefault(d =>
                        d == primaryPair.d1 || d == primaryPair.d2 || (d.ConnectedDoor != null &&
                                                                       (d.ConnectedDoor == primaryPair.d1 ||
                                                                        d.ConnectedDoor == primaryPair.d2)));

                    if (primarySecDoor != null)
                    {
                        var partner = primarySecDoor.ConnectedDoor;
                        var primaryDoorType = primarySecDoor.DoorType != DoorType.RoomDoor
                            ? primarySecDoor.DoorType
                            : (partner?.DoorType ?? DoorType.SecurityDoor);
                        if (primaryDoorType == DoorType.RoomDoor) primaryDoorType = DoorType.SecurityDoor;

                        foreach (var d in group)
                        {
                            if (d == primarySecDoor || d == partner)
                            {
                                d.IsBlocked = false;
                                d.IsConnected = true;
                                d.DoorType = primaryDoorType;
                            }
                            else
                            {
                                d.IsBlocked = true;
                                d.IsConnected = false;
                            }
                        }
                    }
                    else
                    {
                        // Not the primary security door between these zones -> block all
                        foreach (var d in group)
                        {
                            d.IsBlocked = true;
                            d.IsConnected = false;
                        }
                    }
                }
            }
        }
    }

    private static string GetZonePairKey(SectorType s1, int z1, SectorType s2, int z2)
    {
        if (s1 < s2 || (s1 == s2 && z1 <= z2))
        {
            return $"{s1}_{z1}_{s2}_{z2}";
        }
        return $"{s2}_{z2}_{s1}_{z1}";
    }

    private static string GetZonePairKey(int z1, int z2)
    {
        return z1 < z2 ? $"{z1}_{z2}" : $"{z2}_{z1}";
    }

    public List<PlacedDoorNode> GenerateDoorsForRoom(PlacedGeomorphNode geoNode, int areaIdx)
    {
        var newDoors = new List<PlacedDoorNode>();
        geoNode.GenerateRoom(areaIdx);
        CreateRoomNode(geoNode, areaIdx);

        if (geoNode.Metadata?.AreaDatas == null || areaIdx < 0 || areaIdx >= geoNode.Metadata.AreaDatas.Count)
        {
            return newDoors;
        }

        var areaData = geoNode.Metadata.AreaDatas[areaIdx];
        if (areaData.ExpanderDatas == null) return newDoors;

        for (int expIdx = 0; expIdx < areaData.ExpanderDatas.Count; expIdx++)
        {
            var exp = areaData.ExpanderDatas[expIdx];
            var (localX, localY) =
                RotateLocalOffset(exp.ExpanderPosition.X, -exp.ExpanderPosition.Z, geoNode.RotationAngle);
            double rotatedAngle = Math.Round(((exp.YAngle + geoNode.RotationAngle) % 360 + 360) % 360, 4);
            if (Math.Abs(rotatedAngle - 360.0) < 0.0001) rotatedAngle = 0.0;
            string rotatedDirection = RotateDirection(exp.Direction, geoNode.RotationAngle);

            if (exp.AreaTo >= 0)
            {
                // Internal doorway connecting areaIdx and exp.AreaTo
                int minArea = Math.Min(areaIdx, exp.AreaTo);
                int maxArea = Math.Max(areaIdx, exp.AreaTo);

                // Check if door already exists on geoNode.Doors
                var existingDoor = geoNode.Doors.FirstOrDefault(d =>
                    d.IsInternal &&
                    d.AreaFrom == minArea &&
                    d.AreaTo == maxArea &&
                    Math.Abs(d.LocalX - localX) < 10.0 &&
                    Math.Abs(d.LocalY - localY) < 10.0);

                if (existingDoor != null)
                {
                    // If both areas are now generated, mark as connected (if same zone or valid security door)
                    if (geoNode.IsRoomGenerated(minArea) && geoNode.IsRoomGenerated(maxArea))
                    {
                        var s1 = geoNode.GetRoomSector(minArea);
                        var s2 = geoNode.GetRoomSector(maxArea);
                        int z1 = geoNode.GetRoomZone(minArea);
                        int z2 = geoNode.GetRoomZone(maxArea);
                        if ((s1 == s2 && z1 == z2) || existingDoor.IsZoneBoundary)
                        {
                            existingDoor.IsConnected = true;
                            existingDoor.IsBlocked = false;
                        }
                        else
                        {
                            existingDoor.IsConnected = false;
                            existingDoor.IsBlocked = true;
                        }
                    }
                }
                else
                {
                    bool isBothGenerated = geoNode.IsRoomGenerated(minArea) && geoNode.IsRoomGenerated(maxArea);
                    bool isConnected = false;
                    bool isBlocked = false;

                    if (isBothGenerated)
                    {
                        var s1 = geoNode.GetRoomSector(minArea);
                        var s2 = geoNode.GetRoomSector(maxArea);
                        int z1 = geoNode.GetRoomZone(minArea);
                        int z2 = geoNode.GetRoomZone(maxArea);
                        if (s1 == s2 && z1 == z2)
                        {
                            isConnected = true;
                        }
                        else
                        {
                            isBlocked = true;
                        }
                    }

                    var doorNode = new PlacedDoorNode
                    {
                        Geomorph = geoNode,
                        ExpanderIndex = expIdx,
                        AreaFrom = minArea,
                        AreaTo = maxArea,
                        Altitude = geoNode.Altitude,
                        LocalX = localX,
                        LocalY = localY,
                        WorldX = geoNode.WorldX + localX,
                        WorldY = geoNode.WorldY + localY,
                        Direction = rotatedDirection,
                        RotationAngle = rotatedAngle,
                        IsConnected = isConnected,
                        IsBlocked = isBlocked
                    };
                    geoNode.Doors.Add(doorNode);
                    newDoors.Add(doorNode);
                }
            }
            else
            {
                // External doorway / connector
                var existingDoor = geoNode.Doors.FirstOrDefault(d =>
                    !d.IsInternal &&
                    d.AreaFrom == areaIdx &&
                    Math.Abs(d.LocalX - localX) < 1.0 &&
                    Math.Abs(d.LocalY - localY) < 1.0);

                if (existingDoor == null)
                {
                    var doorNode = new PlacedDoorNode
                    {
                        Geomorph = geoNode,
                        ExpanderIndex = expIdx,
                        AreaFrom = areaIdx,
                        AreaTo = -1,
                        Altitude = geoNode.Altitude,
                        LocalX = localX,
                        LocalY = localY,
                        WorldX = geoNode.WorldX + localX,
                        WorldY = geoNode.WorldY + localY,
                        Direction = rotatedDirection,
                        RotationAngle = rotatedAngle
                    };
                    geoNode.Doors.Add(doorNode);
                    newDoors.Add(doorNode);
                }
            }
        }

        return newDoors;
    }

    public PlacedRoomNode? CreateRoomNode(PlacedGeomorphNode geoNode, int areaIdx)
    {
        var existingRoom = geoNode.Rooms.FirstOrDefault(r => r.AreaIndex == areaIdx);
        if (existingRoom != null)
        {
            if (!PlacedRooms.Contains(existingRoom))
            {
                PlacedRooms.Add(existingRoom);
            }

            return existingRoom;
        }

        var areaData = geoNode.Metadata?.AreaDatas != null && areaIdx >= 0 && areaIdx < geoNode.Metadata.AreaDatas.Count
            ? geoNode.Metadata.AreaDatas[areaIdx]
            : null;

        int zone = geoNode.GetRoomZone(areaIdx);
        SectorType sector = geoNode.GetRoomSector(areaIdx);
        var mesh = areaData?.Mesh;
        double meshHeight = RoomSvgService.CalculateMeshHeight(mesh);
        double totalHeight = geoNode.AltitudeOffsetValue + meshHeight;
        var (svgContent, svgPathData, geometry) =
            RoomSvgService.LoadRoomSvg(mesh, totalHeight, geoNode.AltitudeOffsetValue, geoNode.RotationAngle);
        var (triangles, bounds, area) = RoomSvgService.Extract2DTriangles(mesh, geoNode.RotationAngle);
        var heightLayers = RoomSvgService.BuildHeightLayers(triangles, geoNode.AltitudeOffsetValue, false, false);

        var roomNode = new PlacedRoomNode
        {
            Geomorph = geoNode,
            AreaIndex = areaIdx,
            Sector = sector,
            Zone = zone,
            MeshHeight = meshHeight,
            WorldX = geoNode.WorldX,
            WorldY = geoNode.WorldY,
            SvgContent = svgContent,
            SvgPathData = svgPathData,
            Geometry = geometry,
            Triangles2D = triangles,
            HeightLayers = heightLayers,
            BoundsMinX = bounds.MinX,
            BoundsMinY = bounds.MinY,
            BoundsMaxX = bounds.MaxX,
            BoundsMaxY = bounds.MaxY,
            Area = area,
            Enemies = geoNode.GetRoomEnemies(areaIdx)
        };
        roomNode.UpdateFillBrush();

        geoNode.Rooms.Add(roomNode);
        if (!PlacedRooms.Contains(roomNode))
        {
            PlacedRooms.Add(roomNode);
        }

        UpdateRoomNumbers();

        return roomNode;
    }

    public PlacedGeomorphNode CreateGeomorphNode(string prefabPath, int gridX, int gridY, int initialAreaIndex = 0,
        double rotationAngle = 0.0, GeomorphAltitude altitude = GeomorphAltitude.Mid, uint lighting = 0)
    {
        var metadata = GeomorphMetadataService.GetMetadata(prefabPath) ?? new GeomorphMetadata
        {
            GeoAssetLink = prefabPath
        };

        var geoNode = new PlacedGeomorphNode
        {
            PrefabPath = prefabPath,
            GridX = gridX,
            GridY = gridY,
            CellDimension = CellDimension,
            Altitude = altitude,
            AltitudeOffset = AltitudeOffset,
            Lighting = lighting,
            Metadata = metadata,
            DisplayName = Path.GetFileNameWithoutExtension(prefabPath),
            RotationAngle = rotationAngle
        };

        int baseWidth = 1;
        int baseHeight = 1;
        string lowerPath = prefabPath.ToLowerInvariant();
        if (lowerPath.Contains("128x128") || lowerPath.Contains("2x2"))
        {
            baseWidth = 2;
            baseHeight = 2;
        }
        else if (lowerPath.Contains("128x64") || lowerPath.Contains("2x1"))
        {
            baseWidth = 2;
            baseHeight = 1;
        }
        else if (lowerPath.Contains("64x128") || lowerPath.Contains("1x2"))
        {
            baseWidth = 1;
            baseHeight = 2;
        }
        else
        {
            baseWidth = 1;
            baseHeight = 1;
        }

        double normAngle = ((rotationAngle % 360) + 360) % 360;
        if (Math.Abs(normAngle - 90) < 0.1 || Math.Abs(normAngle - 270) < 0.1)
        {
            geoNode.WidthInCells = baseHeight;
            geoNode.HeightInCells = baseWidth;
        }
        else
        {
            geoNode.WidthInCells = baseWidth;
            geoNode.HeightInCells = baseHeight;
        }

        geoNode.UpdateWorldPosition();

        if (initialAreaIndex >= 0)
        {
            GenerateDoorsForRoom(geoNode, initialAreaIndex);
        }

        return geoNode;
    }

    public List<PlacedGeomorphNode> GetDisconnectedGeomorphsOnDelete(PlacedGeomorphNode targetGeo)
    {
        if (PlacedGeomorphs.Count == 0) return new List<PlacedGeomorphNode>();
        var rootGeo = PlacedGeomorphs[0];
        if (targetGeo == rootGeo)
        {
            return PlacedGeomorphs.Where(g => g != targetGeo).ToList();
        }

        var reachableRooms = new HashSet<(PlacedGeomorphNode geo, int area)>();
        var queue = new Queue<(PlacedGeomorphNode geo, int area)>();

        if (rootGeo.IsRoomGenerated(0))
        {
            reachableRooms.Add((rootGeo, 0));
            queue.Enqueue((rootGeo, 0));
        }

        while (queue.Count > 0)
        {
            var (currGeo, currArea) = queue.Dequeue();

            // 1. Internal doors within currGeo
            foreach (var d in PlacedDoors.Where(d => d.IsInternal && d.Geomorph == currGeo && d.IsConnected))
            {
                int neighborArea = -1;
                if (d.AreaFrom == currArea) neighborArea = d.AreaTo;
                else if (d.AreaTo == currArea) neighborArea = d.AreaFrom;

                if (neighborArea >= 0 && currGeo.IsRoomGenerated(neighborArea))
                {
                    var neighbor = (currGeo, neighborArea);
                    if (reachableRooms.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            // 2. External doors to other geomorphs
            foreach (var d in PlacedDoors.Where(d =>
                         !d.IsInternal && d.Geomorph == currGeo && d.AreaFrom == currArea && d.IsConnected &&
                         d.ConnectedDoor != null))
            {
                var otherDoor = d.ConnectedDoor!;
                var otherGeo = otherDoor.Geomorph;
                if (otherGeo != null && otherGeo != targetGeo && otherGeo.IsRoomGenerated(otherDoor.AreaFrom))
                {
                    var neighbor = (otherGeo, otherDoor.AreaFrom);
                    if (reachableRooms.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }
        }

        var reachableGeomorphs = reachableRooms.Select(r => r.geo).ToHashSet();
        return PlacedGeomorphs.Where(g => g != targetGeo && !reachableGeomorphs.Contains(g)).ToList();
    }

    public Dictionary<int, SectorType> GetZoneSectorMap()
    {
        var map = new Dictionary<int, SectorType>();
        foreach (var room in PlacedRooms)
        {
            map[room.Zone] = room.Sector;
        }

        if (map.Count == 0)
        {
            map[0] = SectorType.Main;
        }

        return map;
    }

    public SectorType GetSectorForZone(int zoneIndex)
    {
        var room = PlacedRooms.FirstOrDefault(r => r.Zone == zoneIndex);
        return room?.Sector ?? SectorType.Main;
    }

    public List<int> GetZonesForSector(SectorType sector)
    {
        var list = PlacedRooms
            .Where(r => r.Sector == sector)
            .Select(r => r.Zone)
            .Distinct()
            .OrderBy(z => z)
            .ToList();

        if (list.Count == 0 && sector == SectorType.Main && PlacedGeomorphs.Count > 0)
        {
            list.Add(0);
        }

        return list;
    }

    public bool ZoneHasGenClusterTile(SectorType sector, int zoneIndex, ComplexType? complexType = null)
    {
        var geosInZone = PlacedGeomorphs
            .Where(g => (g.RoomZones != null && g.GeneratedRooms.Any(a => g.GetRoomSector(a) == sector && g.GetRoomZone(a) == zoneIndex)) ||
                        g.Rooms.Any(r => r.Sector == sector && r.Zone == zoneIndex))
            .Concat(PlacedRooms.Where(r => r.Sector == sector && r.Zone == zoneIndex && r.Geomorph != null).Select(r => r.Geomorph!))
            .Distinct();

        foreach (var geo in geosInZone)
        {
            if (GeomorphService.IsGenClusterTile(geo.PrefabPath, complexType))
            {
                return true;
            }
        }

        return false;
    }

    public bool ZoneHasGenClusterTile(int zoneIndex, ComplexType? complexType = null)
    {
        return ZoneHasGenClusterTile(GetSectorForZone(zoneIndex), zoneIndex, complexType);
    }

    public bool ZoneHasGenClusterTile(int zoneIndex, string? complexName)
    {
        ComplexType? complexType = null;
        if (!string.IsNullOrEmpty(complexName) && Enum.TryParse<ComplexType>(complexName, true, out var ct))
        {
            complexType = ct;
        }

        return ZoneHasGenClusterTile(zoneIndex, complexType);
    }

    public List<PlacedGeomorphNode> DeleteGeomorph(PlacedGeomorphNode targetGeo)
    {
        if (!PlacedGeomorphs.Contains(targetGeo)) return new List<PlacedGeomorphNode>();

        var disconnected = GetDisconnectedGeomorphsOnDelete(targetGeo);
        var toDelete = new List<PlacedGeomorphNode> { targetGeo };
        toDelete.AddRange(disconnected);
        var toDeleteSet = toDelete.ToHashSet();

        foreach (var geo in toDelete)
        {
            foreach (var door in geo.Doors.ToList())
            {
                if (door.ConnectedDoor != null)
                {
                    var other = door.ConnectedDoor;
                    door.ConnectedDoor = null;
                    door.IsConnected = false;
                    if (other.Geomorph != null && !toDeleteSet.Contains(other.Geomorph))
                    {
                        other.ConnectedDoor = null;
                        other.IsConnected = false;
                        other.IsSecurityDoor = false;
                        other.IsMainDoor = false;
                        other.IsSecondaryDoor = false;
                        other.IsOverloadDoor = false;
                    }
                }

                PlacedDoors.Remove(door);
            }

            foreach (var room in geo.Rooms.ToList())
            {
                PlacedRooms.Remove(room);
            }

            PlacedGeomorphs.Remove(geo);
        }

        UpdateRoomNumbers();

        if (HoveredRoom != null && !PlacedRooms.Contains(HoveredRoom))
        {
            HoveredRoom = null;
        }

        if (PlacedGeomorphs.Count > 0)
        {
            RecalculateSecurityDoorConstraints();
            UpdateRoomHighlightStates();
        }

        OnPropertyChanged(nameof(HasGridSizeWarning));
        OnPropertyChanged(nameof(GridSizeWarningMessage));
        OnPropertyChanged(nameof(HasSecondaryDoor));
        OnPropertyChanged(nameof(HasOverloadDoor));

        return toDelete;
    }

    public (List<PlacedRoomNode> DisconnectedRooms, List<PlacedGeomorphNode> DisconnectedGeomorphs)
        GetDisconnectedRoomsOnDelete(PlacedRoomNode targetRoom)
    {
        if (PlacedGeomorphs.Count == 0 || targetRoom.Geomorph == null)
            return (new List<PlacedRoomNode>(), new List<PlacedGeomorphNode>());

        var rootGeo = PlacedGeomorphs[0];
        if (targetRoom.Geomorph == rootGeo && targetRoom.AreaIndex == 0)
        {
            var otherRooms = PlacedRooms.Where(r => r != targetRoom).ToList();
            var allGeos = PlacedGeomorphs.ToList();
            return (otherRooms, allGeos);
        }

        var reachableRooms = new HashSet<(PlacedGeomorphNode geo, int area)>();
        var queue = new Queue<(PlacedGeomorphNode geo, int area)>();

        if (rootGeo.IsRoomGenerated(0))
        {
            reachableRooms.Add((rootGeo, 0));
            queue.Enqueue((rootGeo, 0));
        }

        while (queue.Count > 0)
        {
            var (currGeo, currArea) = queue.Dequeue();

            // 1. Internal doors
            foreach (var d in PlacedDoors.Where(d => d.IsInternal && d.Geomorph == currGeo && d.IsConnected))
            {
                int neighborArea = -1;
                if (d.AreaFrom == currArea) neighborArea = d.AreaTo;
                else if (d.AreaTo == currArea) neighborArea = d.AreaFrom;

                if (neighborArea >= 0 && currGeo.IsRoomGenerated(neighborArea))
                {
                    var neighbor = (currGeo, neighborArea);
                    if (neighbor != (targetRoom.Geomorph, targetRoom.AreaIndex))
                    {
                        if (reachableRooms.Add(neighbor))
                        {
                            queue.Enqueue(neighbor);
                        }
                    }
                }
            }

            // 2. External doors
            foreach (var d in PlacedDoors.Where(d =>
                         !d.IsInternal && d.Geomorph == currGeo && d.AreaFrom == currArea && d.IsConnected &&
                         d.ConnectedDoor != null))
            {
                var otherDoor = d.ConnectedDoor!;
                var otherGeo = otherDoor.Geomorph;
                if (otherGeo != null && otherGeo.IsRoomGenerated(otherDoor.AreaFrom))
                {
                    var neighbor = (otherGeo, otherDoor.AreaFrom);
                    if (neighbor != (targetRoom.Geomorph, targetRoom.AreaIndex))
                    {
                        if (reachableRooms.Add(neighbor))
                        {
                            queue.Enqueue(neighbor);
                        }
                    }
                }
            }
        }

        var disconnectedRooms = PlacedRooms
            .Where(r => r != targetRoom && !reachableRooms.Contains((r.Geomorph!, r.AreaIndex))).ToList();
        var reachableGeomorphs = reachableRooms.Select(r => r.geo).ToHashSet();
        var disconnectedGeomorphs = PlacedGeomorphs.Where(g => !reachableGeomorphs.Contains(g)).ToList();

        return (disconnectedRooms, disconnectedGeomorphs);
    }

    public (List<PlacedRoomNode> DeletedRooms, List<PlacedGeomorphNode> DeletedGeomorphs) DeleteRoom(
        PlacedRoomNode targetRoom)
    {
        if (!PlacedRooms.Contains(targetRoom) || targetRoom.Geomorph == null)
            return (new List<PlacedRoomNode>(), new List<PlacedGeomorphNode>());

        var (disconnectedRooms, disconnectedGeos) = GetDisconnectedRoomsOnDelete(targetRoom);
        var allRoomsToDelete = new List<PlacedRoomNode> { targetRoom };
        allRoomsToDelete.AddRange(disconnectedRooms);

        foreach (var room in allRoomsToDelete)
        {
            var geo = room.Geomorph;
            if (geo != null)
            {
                geo.UngenerateRoom(room.AreaIndex);

                // Handle internal doors involving this room
                foreach (var d in geo.Doors
                             .Where(d => d.IsInternal && (d.AreaFrom == room.AreaIndex || d.AreaTo == room.AreaIndex))
                             .ToList())
                {
                    int otherArea = (d.AreaFrom == room.AreaIndex) ? d.AreaTo : d.AreaFrom;
                    if (geo.IsRoomGenerated(otherArea))
                    {
                        // The other area is still generated; keep the door as an unexpanded internal doorway
                        d.IsConnected = false;
                        d.IsSecurityDoor = false;
                        d.IsMainDoor = false;
                        d.IsSecondaryDoor = false;
                        d.IsOverloadDoor = false;
                        d.IsBlocked = false;
                    }
                    else
                    {
                        // Neither area is generated anymore; remove the orphaned internal door
                        if (d.ConnectedDoor != null)
                        {
                            var other = d.ConnectedDoor;
                            other.ConnectedDoor = null;
                            other.IsConnected = false;
                            other.IsSecurityDoor = false;
                            other.IsMainDoor = false;
                            other.IsSecondaryDoor = false;
                            other.IsOverloadDoor = false;
                            d.ConnectedDoor = null;
                        }

                        d.IsConnected = false;
                        geo.Doors.Remove(d);
                        PlacedDoors.Remove(d);
                    }
                }

                // Handle external doors belonging to this room
                foreach (var d in geo.Doors.Where(d => !d.IsInternal && d.AreaFrom == room.AreaIndex).ToList())
                {
                    if (d.ConnectedDoor != null)
                    {
                        var other = d.ConnectedDoor;
                        other.ConnectedDoor = null;
                        other.IsConnected = false;
                        other.IsSecurityDoor = false;
                        other.IsMainDoor = false;
                        other.IsSecondaryDoor = false;
                        other.IsOverloadDoor = false;
                        d.ConnectedDoor = null;
                    }

                    d.IsConnected = false;
                    geo.Doors.Remove(d);
                    PlacedDoors.Remove(d);
                }
            }

            PlacedRooms.Remove(room);
        }

        UpdateRoomNumbers();

        var deletedGeomorphs = new List<PlacedGeomorphNode>();
        foreach (var geo in PlacedGeomorphs.ToList())
        {
            if (geo.GeneratedRooms.Count == 0)
            {
                deletedGeomorphs.Add(geo);
                foreach (var door in geo.Doors.ToList())
                {
                    if (door.ConnectedDoor != null)
                    {
                        var other = door.ConnectedDoor;
                        other.ConnectedDoor = null;
                        other.IsConnected = false;
                        other.IsSecurityDoor = false;
                        other.IsMainDoor = false;
                        other.IsSecondaryDoor = false;
                        other.IsOverloadDoor = false;
                        door.ConnectedDoor = null;
                    }

                    door.IsConnected = false;
                    geo.Doors.Remove(door);
                    PlacedDoors.Remove(door);
                }

                PlacedGeomorphs.Remove(geo);
            }
        }

        if (HoveredRoom != null && !PlacedRooms.Contains(HoveredRoom))
        {
            HoveredRoom = null;
        }

        if (PlacedGeomorphs.Count > 0)
        {
            RecalculateSecurityDoorConstraints();
            UpdateRoomHighlightStates();
        }

        OnPropertyChanged(nameof(HasGridSizeWarning));
        OnPropertyChanged(nameof(GridSizeWarningMessage));
        OnPropertyChanged(nameof(HasSecondaryDoor));
        OnPropertyChanged(nameof(HasOverloadDoor));

        return (allRoomsToDelete, deletedGeomorphs);
    }

    public LevelLayoutGridState Clone()
    {
        var clone = new LevelLayoutGridState();
        var data = ExportStateData();
        clone.ImportStateData(data);
        return clone;
    }

    public LevelLayoutGridStateData ExportStateData()
    {
        var data = new LevelLayoutGridStateData
        {
            GridSize = GridSize,
            CellDimension = CellDimension,
            AltitudeOffset = AltitudeOffset,
            Zoom = Zoom,
            PanX = PanX,
            PanY = PanY,
            CurrentStartingPrefab = CurrentStartingPrefab,
            NextZoneIndex = _nextZoneIndex
        };

        foreach (var geo in PlacedGeomorphs)
        {
            data.PlacedGeomorphs.Add(new PlacedGeomorphNodeData
            {
                Id = geo.Id,
                PrefabPath = geo.PrefabPath,
                DisplayName = geo.DisplayName,
                GridX = geo.GridX,
                GridY = geo.GridY,
                RotationAngle = geo.RotationAngle,
                Altitude = geo.Altitude,
                AltitudeOffset = geo.AltitudeOffset,
                Lighting = geo.Lighting,
                GeneratedRooms = geo.GeneratedRooms.ToList(),
                RoomZones = new Dictionary<int, int>(geo.RoomZones),
                RoomSectors = new Dictionary<int, SectorType>(geo.RoomSectors),
                RoomEnemies = geo.RoomEnemies.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value.Select(e => e.ToData()).ToList())
            });
        }

        foreach (var door in PlacedDoors)
        {
            data.PlacedDoors.Add(new PlacedDoorNodeData
            {
                Id = door.Id,
                GeomorphId = door.Geomorph?.Id ?? string.Empty,
                ExpanderIndex = door.ExpanderIndex,
                AreaFrom = door.AreaFrom,
                AreaTo = door.AreaTo,
                LocalX = door.LocalX,
                LocalY = door.LocalY,
                WorldX = door.WorldX,
                WorldY = door.WorldY,
                Direction = door.Direction,
                RotationAngle = door.RotationAngle,
                Altitude = door.Altitude,
                IsSecurityDoor = door.IsSecurityDoor,
                IsMainDoor = door.IsMainDoor,
                IsSecondaryDoor = door.IsSecondaryDoor,
                IsOverloadDoor = door.IsOverloadDoor,
                IsConnected = door.IsConnected,
                IsBlocked = door.IsBlocked,
                ConnectedDoorId = door.ConnectedDoor?.Id,
                ChainedPuzzleToSolve = door.ChainedPuzzleToSolve,
                AliasOverride = door.AliasOverride,
                AliasPrefixShortOverride = door.AliasPrefixShortOverride,
                PlugPrefab = door.PlugPrefab,
                TurnOffAlarmOnTerminal = door.TurnOffAlarmOnTerminal,
                TerminalZone = door.TerminalZone,
                TerminalIndex = door.TerminalIndex,
                IsApexDoor = door.IsApexDoor,
                HasBloodDoor = door.HasBloodDoor,
                ProgressionPuzzleToEnter = door.ProgressionPuzzleToEnter,
                ProgressionPuzzleCustomText = door.ProgressionPuzzleCustomText,
                ProgressionPuzzlePlacementCount = door.ProgressionPuzzlePlacementCount,
                ProgressionPuzzleCandidateZones = door.ProgressionPuzzleCandidateZones.Select(c => c.Clone()).ToList(),
                EnemyGroupInArea = door.EnemyGroupInArea.Select(e => e.Clone()).ToList(),
                EnemyGroupInFrontOfDoor = door.EnemyGroupInFrontOfDoor.Select(e => e.Clone()).ToList(),
                EventsOnPortalWarp = door.EventsOnPortalWarp.Select(e => e.Clone()).ToList(),
                EventsOnApproachDoor = door.EventsOnApproachDoor.Select(e => e.Clone()).ToList(),
                EventsOnUnlockDoor = door.EventsOnUnlockDoor.Select(e => e.Clone()).ToList(),
                EventsOnOpenDoor = door.EventsOnOpenDoor.Select(e => e.Clone()).ToList(),
                EventsOnDoorScanStart = door.EventsOnDoorScanStart.Select(e => e.Clone()).ToList(),
                EventsOnDoorScanDone = door.EventsOnDoorScanDone.Select(e => e.Clone()).ToList(),
                EventsOnBossDeath = door.EventsOnBossDeath.Select(e => e.Clone()).ToList(),
                EventsOnTrigger = door.EventsOnTrigger.Select(e => e.Clone()).ToList(),
                EventsOnTerminalDeactivateAlarm = door.EventsOnTerminalDeactivateAlarm.Select(e => e.Clone()).ToList()
            });
        }

        foreach (var trigger in PlacedTriggers)
        {
            data.PlacedTriggers.Add(trigger.ToData());
        }

        foreach (var kvp in _zoneSettings)
        {
            var zs = kvp.Value;
            data.ZoneSettings.Add(new ZoneSettingsData
            {
                Sector = zs.Sector,
                ZoneIndex = zs.ZoneIndex,
                Lighting = zs.Lighting,
                ConsumableDistributionInZone = zs.ConsumableDistributionInZone,
                SubSeed = zs.SubSeed,
                MarkerSubSeed = zs.MarkerSubSeed,
                LightingSubSeed = zs.LightingSubSeed,
                DcScanSeed = zs.DcScanSeed,
                PlayScannerVoiceAudio = zs.PlayScannerVoiceAudio,
                EnemySpawningInZone = zs.EnemySpawningInZone.Select(e => e.Clone()).ToList(),
                EnemyRespawning = zs.EnemyRespawning,
                RequireOtherZone = zs.RequireOtherZone,
                RoomDistance = zs.RoomDistance,
                TimeInterval = zs.TimeInterval,
                CountMultiplier = zs.CountMultiplier,
                ExcludeList = zs.ExcludeList.Select(e => e.Clone()).ToList(),
                MedKitUses = zs.MedKitUses,
                MedKitPlacementStart = zs.MedKitPlacementStart,
                MedKitPlacementMiddle = zs.MedKitPlacementMiddle,
                MedKitPlacementEnd = zs.MedKitPlacementEnd,
                AmmoKitUses = zs.AmmoKitUses,
                AmmoKitPlacementStart = zs.AmmoKitPlacementStart,
                AmmoKitPlacementMiddle = zs.AmmoKitPlacementMiddle,
                AmmoKitPlacementEnd = zs.AmmoKitPlacementEnd,
                ToolKitUses = zs.ToolKitUses,
                ToolKitPlacementStart = zs.ToolKitPlacementStart,
                ToolKitPlacementMiddle = zs.ToolKitPlacementMiddle,
                ToolKitPlacementEnd = zs.ToolKitPlacementEnd,
                DisinfectKitUses = zs.DisinfectKitUses,
                DisinfectKitPlacementStart = zs.DisinfectKitPlacementStart,
                DisinfectKitPlacementMiddle = zs.DisinfectKitPlacementMiddle,
                DisinfectKitPlacementEnd = zs.DisinfectKitPlacementEnd,
                ContainsDC = zs.ContainsDC,
                ContainsGenCluster = zs.ContainsGenCluster,
                PowerCells = zs.PowerCells,
                FogTurbines = zs.FogTurbines,
                DcOpensSecondary = zs.DcOpensSecondary,
                DcOpensOverload = zs.DcOpensOverload,
                DcOpenedMainDoorIds = zs.DcOpenedMainDoorIds.ToList(),
                HSUClusters = zs.HSUClusters,
                CorpseClusters = zs.CorpseClusters,
                ResourceContainerClusters = zs.ResourceContainerClusters,
                CorpsesInZone = zs.CorpsesInZone,
                GroundSpawnersInZone = zs.GroundSpawnersInZone,
                HSUsInZone = zs.HSUsInZone,
                DeconUnitsInZone = zs.DeconUnitsInZone,
                BigPickupDistributionInZone = zs.BigPickupDistributionInZone.Select(b => b.Clone()).ToList(),
                DisinfectionStationPlacements = zs.DisinfectionStationPlacements.Select(d => d.Clone()).ToList(),
                TerminalPlacements = zs.TerminalPlacements.Select(t => t.Clone()).ToList()
            });
        }

        return data;
    }

    public void ImportStateData(LevelLayoutGridStateData? data)
    {
        Clear();
        _zoneSettings.Clear();

        if (data == null)
        {
            ResetZoneIdCounter();
            return;
        }

        GridSize = data.GridSize > 0 ? data.GridSize : 40;
        CellDimension = data.CellDimension > 0 ? data.CellDimension : 64.0;
        AltitudeOffset = data.AltitudeOffset > 0 ? data.AltitudeOffset : 6.0;
        Zoom = data.Zoom > 0 ? data.Zoom : 4.0;
        PanX = data.PanX;
        PanY = data.PanY;
        CurrentStartingPrefab = data.CurrentStartingPrefab ?? string.Empty;
        _nextZoneIndex = data.NextZoneIndex > 0 ? data.NextZoneIndex : 1;

        if (data.ZoneSettings != null)
        {
            foreach (var zsData in data.ZoneSettings)
            {
                var zs = GetOrCreateZoneSettings(zsData.Sector, zsData.ZoneIndex);
                zs.Lighting = zsData.Lighting;
                zs.ConsumableDistributionInZone = zsData.ConsumableDistributionInZone;
                zs.SubSeed = zsData.SubSeed;
                zs.MarkerSubSeed = zsData.MarkerSubSeed;
                zs.LightingSubSeed = zsData.LightingSubSeed;
                zs.DcScanSeed = zsData.DcScanSeed;
                zs.PlayScannerVoiceAudio = zsData.PlayScannerVoiceAudio;
                zs.EnemySpawningInZone.Clear();
                if (zsData.EnemySpawningInZone != null)
                {
                    foreach (var item in zsData.EnemySpawningInZone)
                        zs.EnemySpawningInZone.Add(item.Clone());
                }

                zs.EnemyRespawning = zsData.EnemyRespawning;
                zs.RequireOtherZone = zsData.RequireOtherZone;
                zs.RoomDistance = zsData.RoomDistance;
                zs.TimeInterval = zsData.TimeInterval;
                zs.CountMultiplier = zsData.CountMultiplier;
                zs.ExcludeList.Clear();
                if (zsData.ExcludeList != null)
                {
                    foreach (var item in zsData.ExcludeList)
                        zs.ExcludeList.Add(item.Clone());
                }

                zs.MedKitUses = zsData.MedKitUses;
                zs.MedKitPlacementStart = zsData.MedKitPlacementStart;
                zs.MedKitPlacementMiddle = zsData.MedKitPlacementMiddle;
                zs.MedKitPlacementEnd = zsData.MedKitPlacementEnd;
                zs.AmmoKitUses = zsData.AmmoKitUses;
                zs.AmmoKitPlacementStart = zsData.AmmoKitPlacementStart;
                zs.AmmoKitPlacementMiddle = zsData.AmmoKitPlacementMiddle;
                zs.AmmoKitPlacementEnd = zsData.AmmoKitPlacementEnd;
                zs.ToolKitUses = zsData.ToolKitUses;
                zs.ToolKitPlacementStart = zsData.ToolKitPlacementStart;
                zs.ToolKitPlacementMiddle = zsData.ToolKitPlacementMiddle;
                zs.ToolKitPlacementEnd = zsData.ToolKitPlacementEnd;
                zs.DisinfectKitUses = zsData.DisinfectKitUses;
                zs.DisinfectKitPlacementStart = zsData.DisinfectKitPlacementStart;
                zs.DisinfectKitPlacementMiddle = zsData.DisinfectKitPlacementMiddle;
                zs.DisinfectKitPlacementEnd = zsData.DisinfectKitPlacementEnd;
                zs.ContainsDC = zsData.ContainsDC;
                zs.ContainsGenCluster = zsData.ContainsGenCluster;
                zs.PowerCells = zsData.PowerCells;
                zs.FogTurbines = zsData.FogTurbines;
                zs.DcOpensSecondary = zsData.DcOpensSecondary;
                zs.DcOpensOverload = zsData.DcOpensOverload;
                zs.DcOpenedMainDoorIds.Clear();
                if (zsData.DcOpenedMainDoorIds != null)
                {
                    foreach (var id in zsData.DcOpenedMainDoorIds)
                    {
                        zs.DcOpenedMainDoorIds.Add(id);
                    }
                }

                zs.HSUClusters = zsData.HSUClusters;
                zs.CorpseClusters = zsData.CorpseClusters;
                zs.ResourceContainerClusters = zsData.ResourceContainerClusters;
                zs.CorpsesInZone = zsData.CorpsesInZone;
                zs.GroundSpawnersInZone = zsData.GroundSpawnersInZone;
                zs.HSUsInZone = zsData.HSUsInZone;
                zs.DeconUnitsInZone = zsData.DeconUnitsInZone;
                zs.BigPickupDistributionInZone.Clear();
                if (zsData.BigPickupDistributionInZone != null)
                {
                    foreach (var item in zsData.BigPickupDistributionInZone)
                        zs.BigPickupDistributionInZone.Add(item.Clone());
                }

                zs.DisinfectionStationPlacements.Clear();
                if (zsData.DisinfectionStationPlacements != null)
                {
                    foreach (var item in zsData.DisinfectionStationPlacements)
                        zs.DisinfectionStationPlacements.Add(item.Clone());
                }

                zs.TerminalPlacements.Clear();
                if (zsData.TerminalPlacements != null)
                {
                    foreach (var item in zsData.TerminalPlacements)
                        zs.TerminalPlacements.Add(item.Clone());
                }
            }
        }

        var geoMap = new Dictionary<string, PlacedGeomorphNode>();
        if (data.PlacedGeomorphs != null)
        {
            foreach (var gData in data.PlacedGeomorphs)
            {
                var metadata = GeomorphMetadataService.GetMetadata(gData.PrefabPath) ?? new GeomorphMetadata
                {
                    GeoAssetLink = gData.PrefabPath ?? string.Empty
                };

                var geoNode = new PlacedGeomorphNode
                {
                    Id = string.IsNullOrEmpty(gData.Id) ? Guid.NewGuid().ToString() : gData.Id,
                    PrefabPath = gData.PrefabPath ?? string.Empty,
                    GridX = gData.GridX,
                    GridY = gData.GridY,
                    CellDimension = CellDimension,
                    Altitude = gData.Altitude,
                    AltitudeOffset = gData.AltitudeOffset > 0 ? gData.AltitudeOffset : AltitudeOffset,
                    Lighting = gData.Lighting,
                    Metadata = metadata,
                    DisplayName = string.IsNullOrEmpty(gData.DisplayName)
                        ? Path.GetFileNameWithoutExtension(gData.PrefabPath ?? string.Empty)
                        : gData.DisplayName,
                    RotationAngle = gData.RotationAngle
                };

                int baseWidth = 1;
                int baseHeight = 1;
                string lowerPath = geoNode.PrefabPath.ToLowerInvariant();
                if (lowerPath.Contains("128x128") || lowerPath.Contains("2x2"))
                {
                    baseWidth = 2;
                    baseHeight = 2;
                }
                else if (lowerPath.Contains("128x64") || lowerPath.Contains("2x1"))
                {
                    baseWidth = 2;
                    baseHeight = 1;
                }
                else if (lowerPath.Contains("64x128") || lowerPath.Contains("1x2"))
                {
                    baseWidth = 1;
                    baseHeight = 2;
                }

                double normAngle = ((geoNode.RotationAngle % 360) + 360) % 360;
                if (Math.Abs(normAngle - 90) < 0.1 || Math.Abs(normAngle - 270) < 0.1)
                {
                    geoNode.WidthInCells = baseHeight;
                    geoNode.HeightInCells = baseWidth;
                }
                else
                {
                    geoNode.WidthInCells = baseWidth;
                    geoNode.HeightInCells = baseHeight;
                }

                geoNode.UpdateWorldPosition();

                if (gData.RoomEnemies != null)
                {
                    foreach (var kvp in gData.RoomEnemies)
                    {
                        geoNode.SetRoomEnemies(kvp.Key, kvp.Value.Select(d => RoomEnemySpawningItem.FromData(d)));
                    }
                }

                if (gData.GeneratedRooms != null)
                {
                    foreach (int areaIndex in gData.GeneratedRooms)
                    {
                        geoNode.GenerateRoom(areaIndex);
                        int zone = 0;
                        if (gData.RoomZones != null && gData.RoomZones.TryGetValue(areaIndex, out int z))
                        {
                            zone = z;
                        }

                        SectorType sector = SectorType.Main;
                        if (gData.RoomSectors != null && gData.RoomSectors.TryGetValue(areaIndex, out var sec))
                        {
                            sector = sec;
                        }

                        geoNode.SetRoomSector(areaIndex, sector);
                        geoNode.SetRoomZone(areaIndex, zone);
                        CreateRoomNode(geoNode, areaIndex);
                    }
                }

                PlacedGeomorphs.Add(geoNode);
                geoMap[geoNode.Id] = geoNode;
            }
        }

        var doorMap = new Dictionary<string, PlacedDoorNode>();
        if (data.PlacedDoors != null)
        {
            foreach (var dData in data.PlacedDoors)
            {
                if (!geoMap.TryGetValue(dData.GeomorphId, out var geoNode))
                {
                    continue;
                }

                var doorNode = new PlacedDoorNode
                {
                    Id = string.IsNullOrEmpty(dData.Id) ? Guid.NewGuid().ToString() : dData.Id,
                    Geomorph = geoNode,
                    ExpanderIndex = dData.ExpanderIndex,
                    AreaFrom = dData.AreaFrom,
                    AreaTo = dData.AreaTo,
                    LocalX = dData.LocalX,
                    LocalY = dData.LocalY,
                    WorldX = dData.WorldX,
                    WorldY = dData.WorldY,
                    Direction = dData.Direction ?? string.Empty,
                    RotationAngle = dData.RotationAngle,
                    Altitude = dData.Altitude,
                    IsSecurityDoor = dData.IsSecurityDoor,
                    IsMainDoor = dData.IsMainDoor,
                    IsSecondaryDoor = dData.IsSecondaryDoor,
                    IsOverloadDoor = dData.IsOverloadDoor,
                    IsConnected = dData.IsConnected,
                    IsBlocked = dData.IsBlocked,
                    ChainedPuzzleToSolve = dData.ChainedPuzzleToSolve,
                    AliasOverride = dData.AliasOverride,
                    AliasPrefixShortOverride = dData.AliasPrefixShortOverride ?? string.Empty,
                    PlugPrefab = dData.PlugPrefab,
                    TurnOffAlarmOnTerminal = dData.TurnOffAlarmOnTerminal,
                    TerminalZone = dData.TerminalZone,
                    TerminalIndex = dData.TerminalIndex,
                    IsApexDoor = dData.IsApexDoor,
                    HasBloodDoor = dData.HasBloodDoor,
                    ProgressionPuzzleToEnter = dData.ProgressionPuzzleToEnter,
                    ProgressionPuzzleCustomText = dData.ProgressionPuzzleCustomText ?? string.Empty,
                    ProgressionPuzzlePlacementCount = dData.ProgressionPuzzlePlacementCount > 0
                        ? dData.ProgressionPuzzlePlacementCount
                        : 1,
                    ProgressionPuzzleCandidateZones = new ObservableCollection<CandidateZonePlacement>(
                        dData.ProgressionPuzzleCandidateZones?.Select(c => c.Clone()) ??
                        Enumerable.Empty<CandidateZonePlacement>()),
                    EnemyGroupInArea = new ObservableCollection<EnemyGroupItem>(
                        dData.EnemyGroupInArea?.Select(e => e.Clone()) ?? Enumerable.Empty<EnemyGroupItem>()),
                    EnemyGroupInFrontOfDoor = new ObservableCollection<EnemyGroupItem>(
                        dData.EnemyGroupInFrontOfDoor?.Select(e => e.Clone()) ?? Enumerable.Empty<EnemyGroupItem>()),
                    EventsOnPortalWarp = new ObservableCollection<WardenEvent>(
                        dData.EventsOnPortalWarp?.Select(e => e.Clone()) ?? Enumerable.Empty<WardenEvent>()),
                    EventsOnApproachDoor = new ObservableCollection<WardenEvent>(
                        dData.EventsOnApproachDoor?.Select(e => e.Clone()) ?? Enumerable.Empty<WardenEvent>()),
                    EventsOnUnlockDoor = new ObservableCollection<WardenEvent>(
                        dData.EventsOnUnlockDoor?.Select(e => e.Clone()) ?? Enumerable.Empty<WardenEvent>()),
                    EventsOnOpenDoor = new ObservableCollection<WardenEvent>(
                        dData.EventsOnOpenDoor?.Select(e => e.Clone()) ?? Enumerable.Empty<WardenEvent>()),
                    EventsOnDoorScanStart = new ObservableCollection<WardenEvent>(
                        dData.EventsOnDoorScanStart?.Select(e => e.Clone()) ?? Enumerable.Empty<WardenEvent>()),
                    EventsOnDoorScanDone = new ObservableCollection<WardenEvent>(
                        dData.EventsOnDoorScanDone?.Select(e => e.Clone()) ?? Enumerable.Empty<WardenEvent>()),
                    EventsOnBossDeath = new ObservableCollection<WardenEvent>(
                        dData.EventsOnBossDeath?.Select(e => e.Clone()) ?? Enumerable.Empty<WardenEvent>()),
                    EventsOnTrigger = new ObservableCollection<WardenEvent>(
                        dData.EventsOnTrigger?.Select(e => e.Clone()) ?? Enumerable.Empty<WardenEvent>()),
                    EventsOnTerminalDeactivateAlarm = new ObservableCollection<WardenEvent>(
                        dData.EventsOnTerminalDeactivateAlarm?.Select(e => e.Clone()) ?? Enumerable.Empty<WardenEvent>())
                };

                geoNode.Doors.Add(doorNode);
                PlacedDoors.Add(doorNode);
                doorMap[doorNode.Id] = doorNode;
            }

            foreach (var dData in data.PlacedDoors)
            {
                if (!string.IsNullOrEmpty(dData.ConnectedDoorId) &&
                    doorMap.TryGetValue(dData.Id, out var door) &&
                    doorMap.TryGetValue(dData.ConnectedDoorId, out var connectedDoor))
                {
                    door.ConnectedDoor = connectedDoor;
                }
            }
        }

        PlacedTriggers.Clear();
        if (data.PlacedTriggers != null)
        {
            foreach (var tData in data.PlacedTriggers)
            {
                PlacedTriggers.Add(PlacedTriggerNode.FromData(tData));
            }
        }

        UpdateRoomNumbers();

        if (PlacedGeomorphs.Count > 0)
        {
            RecalculateSecurityDoorConstraints();
            UpdateRoomHighlightStates();
        }

        OnPropertyChanged(nameof(HasGridSizeWarning));
        OnPropertyChanged(nameof(GridSizeWarningMessage));
        OnPropertyChanged(nameof(HasSecondaryDoor));
        OnPropertyChanged(nameof(HasOverloadDoor));
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}