using System.Collections.Generic;
using DreamIsland.Farming;
using DreamIsland.World;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DreamIsland.Building
{
    /// <summary>
    /// Unity scene query adapter implementing IPlacementEnvironment against Tilemaps,
    /// unlocked regions, FarmZone, Obstacles, and Player colliders.
    /// </summary>
    public sealed class ScenePlacementEnvironment : IPlacementEnvironment
    {
        private readonly Tilemap _waterMap;
        private readonly Tilemap _groundMap;
        private readonly Tilemap _obstacleMap;
        private readonly FarmingService _farmingService;
        private readonly AreaGate _meadowGate;
        private readonly Transform _playerTransform;
        private readonly int _obstaclesLayerMask;
        private readonly int _playerLayerMask;
        private readonly HashSet<Vector2Int> _protectedCells = new HashSet<Vector2Int>();
        private readonly Collider2D[] _overlapBuffer = new Collider2D[16];

        public ScenePlacementEnvironment(
            Tilemap waterMap,
            Tilemap groundMap,
            Tilemap obstacleMap,
            FarmingService farmingService,
            AreaGate meadowGate,
            Transform playerTransform)
        {
            _waterMap = waterMap;
            _groundMap = groundMap;
            _obstacleMap = obstacleMap;
            _farmingService = farmingService;
            _meadowGate = meadowGate;
            _playerTransform = playerTransform;
            _obstaclesLayerMask = LayerMask.GetMask("Obstacles");
            _playerLayerMask = LayerMask.GetMask("Player");

            // Protect Cottage doorway, spawn tile, and bridge access tiles
            _protectedCells.Add(new Vector2Int(0, 2));
            _protectedCells.Add(new Vector2Int(0, -1));
            _protectedCells.Add(new Vector2Int(9, -1));
            _protectedCells.Add(new Vector2Int(13, -1));
        }

        public bool IsWithinBounds(Vector2Int cell)
        {
            bool inHomeCove = cell.x >= -10 && cell.x <= 9 && cell.y >= -6 && cell.y <= 6;
            if (inHomeCove)
            {
                return true;
            }

            bool meadowUnlocked = _meadowGate != null && _meadowGate.IsUnlocked;
            bool inMeadowFarm = meadowUnlocked && cell.x >= 13 && cell.x <= 22 && cell.y >= -5 && cell.y <= 5;
            return inMeadowFarm;
        }

        public bool IsForbiddenTerrain(Vector2Int cell)
        {
            var gridCell = new Vector3Int(cell.x, cell.y, 0);

            if (_waterMap != null && _waterMap.HasTile(gridCell))
            {
                return true;
            }

            if (_obstacleMap != null && _obstacleMap.HasTile(gridCell))
            {
                return true;
            }

            if (_groundMap != null && !_groundMap.HasTile(gridCell))
            {
                return true;
            }

            if (_protectedCells.Contains(cell))
            {
                return true;
            }

            if (_farmingService != null && _farmingService.IsArableCell(cell))
            {
                return true;
            }

            Vector2 center = GridCoordinateService.CellToWorldCenter(cell);
            if (_obstaclesLayerMask != 0)
            {
                int hitCount = Physics2D.OverlapBox(
                    center,
                    new Vector2(0.72f, 0.72f),
                    0f,
                    new ContactFilter2D { useLayerMask = true, layerMask = _obstaclesLayerMask, useTriggers = false },
                    _overlapBuffer);

                for (int i = 0; i < hitCount; i++)
                {
                    Collider2D col = _overlapBuffer[i];
                    if (col == null) continue;

                    // Ignore PlacedFurniture own colliders so GridOccupancyService accurately reports CellOccupied
                    if (col.GetComponentInParent<PlacedFurniture>() != null)
                    {
                        continue;
                    }

                    return true;
                }
            }

            return false;
        }

        public bool DoesOverlapPlayer(Vector2Int cell)
        {
            if (_playerTransform == null)
            {
                return false;
            }

            Vector2 center = GridCoordinateService.CellToWorldCenter(cell);
            if (Vector2.Distance(_playerTransform.position, center) < 0.72f)
            {
                return true;
            }

            if (_playerLayerMask != 0)
            {
                int hits = Physics2D.OverlapBox(
                    center,
                    new Vector2(0.80f, 0.80f),
                    0f,
                    new ContactFilter2D { useLayerMask = true, layerMask = _playerLayerMask, useTriggers = true },
                    _overlapBuffer);
                if (hits > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
