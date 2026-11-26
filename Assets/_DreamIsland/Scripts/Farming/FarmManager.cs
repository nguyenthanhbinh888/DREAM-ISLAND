using System.Collections.Generic;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.Farming
{
    /// <summary>
    /// Scene coordinator syncing FarmingService events onto placed FarmPlot visuals.
    /// </summary>
    public sealed class FarmManager : MonoBehaviour
    {
        [SerializeField] private CropDatabase m_CropDatabase;
        [SerializeField] private FarmPlot[] m_Plots = System.Array.Empty<FarmPlot>();

        private readonly Dictionary<Vector2Int, FarmPlot> _plotLookup = new Dictionary<Vector2Int, FarmPlot>();
        private FarmingService _farmingService;

        public CropDatabase CropDatabase => m_CropDatabase;
        public FarmingService FarmingService => _farmingService;

        public void Configure(CropDatabase cropDatabase, FarmPlot[] plots)
        {
            m_CropDatabase = cropDatabase;
            m_Plots = plots ?? System.Array.Empty<FarmPlot>();
        }

        public FarmingService Initialize(InventoryService inventoryService)
        {
            if (m_Plots == null || m_Plots.Length == 0)
            {
                m_Plots = GetComponentsInChildren<FarmPlot>(includeInactive: true);
            }

            _plotLookup.Clear();
            var arableCells = new List<Vector2Int>(m_Plots.Length);
            for (int i = 0; i < m_Plots.Length; i++)
            {
                FarmPlot plot = m_Plots[i];
                if (plot == null) continue;
                _plotLookup[plot.Cell] = plot;
                arableCells.Add(plot.Cell);
            }

            Unsubscribe();
            _farmingService = new FarmingService(
                m_CropDatabase != null ? (ICropCatalog)m_CropDatabase : new InMemoryCropCatalog(),
                inventoryService,
                arableCells);

            for (int i = 0; i < m_Plots.Length; i++)
            {
                if (m_Plots[i] != null)
                {
                    m_Plots[i].SetDependencies(_farmingService, m_CropDatabase);
                }
            }

            Subscribe();
            RefreshAllPlots();
            return _farmingService;
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled || _farmingService == null)
            {
                return;
            }

            _farmingService.PlotChanged -= OnPlotChanged;
            _farmingService.PlotChanged += OnPlotChanged;
            _farmingService.AllPlotsChanged -= RefreshAllPlots;
            _farmingService.AllPlotsChanged += RefreshAllPlots;
        }

        private void Unsubscribe()
        {
            if (_farmingService == null)
            {
                return;
            }

            _farmingService.PlotChanged -= OnPlotChanged;
            _farmingService.AllPlotsChanged -= RefreshAllPlots;
        }

        private void OnPlotChanged(Vector2Int cell)
        {
            if (_plotLookup.TryGetValue(cell, out FarmPlot plot) && plot != null)
            {
                plot.RefreshVisual();
            }
        }

        private void RefreshAllPlots()
        {
            for (int i = 0; i < m_Plots.Length; i++)
            {
                if (m_Plots[i] != null)
                {
                    m_Plots[i].RefreshVisual();
                }
            }
        }
    }
}
