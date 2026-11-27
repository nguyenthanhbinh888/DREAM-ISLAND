using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamIsland.Building
{
    /// <summary>
    /// Tracks occupied grid cells for multi-tile furniture instances with atomic register/remove.
    /// </summary>
    public sealed class GridOccupancyService
    {
        private readonly Dictionary<Vector2Int, string> _cellToInstanceId = new Dictionary<Vector2Int, string>();
        private readonly Dictionary<string, PlacedObjectState> _instances = new Dictionary<string, PlacedObjectState>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<Vector2Int>> _instanceCells = new Dictionary<string, List<Vector2Int>>(StringComparer.Ordinal);

        public int Count => _instances.Count;

        public bool IsCellOccupied(Vector2Int cell) => _cellToInstanceId.ContainsKey(cell);

        public bool AreCellsFree(IReadOnlyList<Vector2Int> cells, string ignoreInstanceId = null)
        {
            if (cells == null || cells.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < cells.Count; i++)
            {
                if (_cellToInstanceId.TryGetValue(cells[i], out string occupantId) &&
                    !string.Equals(occupantId, ignoreInstanceId, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        public bool TryRegister(PlacedObjectState state, IReadOnlyList<Vector2Int> cells)
        {
            if (state == null || string.IsNullOrWhiteSpace(state.InstanceId) || _instances.ContainsKey(state.InstanceId))
            {
                return false;
            }

            if (!AreCellsFree(cells))
            {
                return false;
            }

            var storedCells = new List<Vector2Int>(cells.Count);
            for (int i = 0; i < cells.Count; i++)
            {
                _cellToInstanceId[cells[i]] = state.InstanceId;
                storedCells.Add(cells[i]);
            }

            _instances[state.InstanceId] = state.Clone();
            _instanceCells[state.InstanceId] = storedCells;
            return true;
        }

        public bool TryRemoveById(string instanceId, out PlacedObjectState removed)
        {
            if (string.IsNullOrWhiteSpace(instanceId) || !_instances.TryGetValue(instanceId, out PlacedObjectState existing))
            {
                removed = null;
                return false;
            }

            removed = existing.Clone();
            if (_instanceCells.TryGetValue(instanceId, out List<Vector2Int> cells))
            {
                for (int i = 0; i < cells.Count; i++)
                {
                    _cellToInstanceId.Remove(cells[i]);
                }
                _instanceCells.Remove(instanceId);
            }

            _instances.Remove(instanceId);
            return true;
        }

        public bool TryRemoveAtCell(Vector2Int cell, out PlacedObjectState removed)
        {
            if (!_cellToInstanceId.TryGetValue(cell, out string instanceId))
            {
                removed = null;
                return false;
            }

            return TryRemoveById(instanceId, out removed);
        }

        public bool TryGetAtCell(Vector2Int cell, out PlacedObjectState state)
        {
            if (_cellToInstanceId.TryGetValue(cell, out string instanceId) &&
                _instances.TryGetValue(instanceId, out PlacedObjectState existing))
            {
                state = existing.Clone();
                return true;
            }

            state = null;
            return false;
        }

        public List<PlacedObjectState> GetAllStates()
        {
            var list = new List<PlacedObjectState>(_instances.Count);
            foreach (PlacedObjectState state in _instances.Values)
            {
                list.Add(state.Clone());
            }

            return list;
        }

        public void Clear()
        {
            _cellToInstanceId.Clear();
            _instances.Clear();
            _instanceCells.Clear();
        }
    }
}
