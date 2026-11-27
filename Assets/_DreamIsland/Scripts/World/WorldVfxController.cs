using DreamIsland.Animals;
using DreamIsland.Building;
using DreamIsland.Crafting;
using DreamIsland.Farming;
using DreamIsland.Fishing;
using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.World
{
    /// <summary>
    /// Lightweight non-colliding particle burst VFX coordinator on the OverheadVFX sorting layer.
    /// </summary>
    public sealed class WorldVfxController : MonoBehaviour
    {
        private static readonly Color TillColor = new Color(0.62f, 0.43f, 0.28f, 0.95f);
        private static readonly Color WaterColor = new Color(0.42f, 0.80f, 0.96f, 0.95f);
        private static readonly Color HarvestColor = new Color(0.96f, 0.84f, 0.34f, 0.95f);
        private static readonly Color WoodColor = new Color(0.55f, 0.80f, 0.42f, 0.95f);
        private static readonly Color StoneColor = new Color(0.72f, 0.74f, 0.78f, 0.95f);
        private static readonly Color PlaceColor = new Color(1.00f, 0.93f, 0.66f, 0.95f);
        private static readonly Color UnlockColor = new Color(0.48f, 0.90f, 0.72f, 0.95f);

        [SerializeField] private ParticleSystem m_BurstParticles;

        private FarmingService _farmingService;
        private PlacementService _placementService;
        private AreaGate _meadowGate;
        private ResourceNode[] _resourceNodes = System.Array.Empty<ResourceNode>();
        private FishingService _fishingService;
        private CraftingService _craftingService;
        private AnimalService _animalService;
        private Transform _playerTransform;

        public int EmittedBurstCount { get; private set; }
        public Color LastBurstColor { get; private set; }

        public void Configure(ParticleSystem burstParticles)
        {
            m_BurstParticles = burstParticles;
        }

        public void SetDependencies(
            FarmingService farmingService,
            PlacementService placementService,
            AreaGate meadowGate,
            ResourceNode[] resourceNodes,
            Transform playerTransform)
        {
            Unbind();
            _farmingService = farmingService;
            _placementService = placementService;
            _meadowGate = meadowGate;
            _resourceNodes = resourceNodes ?? System.Array.Empty<ResourceNode>();
            _playerTransform = playerTransform;
            Bind();
        }

        public void SetM6Services(
            FishingService fishingService,
            CraftingService craftingService,
            AnimalService animalService)
        {
            Unbind();
            _fishingService = fishingService;
            _craftingService = craftingService;
            _animalService = animalService;
            Bind();
        }

        private void Awake()
        {
            if (m_BurstParticles == null)
            {
                m_BurstParticles = GetComponentInChildren<ParticleSystem>(includeInactive: true);
            }
        }

        private void OnEnable()
        {
            Bind();
        }

        private void OnDisable()
        {
            Unbind();
        }

        public void EmitBurst(Vector3 worldPos, Color tint, int count = 8)
        {
            EmittedBurstCount++;
            LastBurstColor = tint;

            if (m_BurstParticles == null)
            {
                return;
            }

            m_BurstParticles.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            var main = m_BurstParticles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(tint);
            m_BurstParticles.Emit(Mathf.Clamp(count, 1, 24));
        }

        private void Bind()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_farmingService != null)
            {
                _farmingService.PlotTilled -= HandlePlotTilled;
                _farmingService.PlotTilled += HandlePlotTilled;
                _farmingService.PlotWatered -= HandlePlotWatered;
                _farmingService.PlotWatered += HandlePlotWatered;
                _farmingService.CropHarvested -= HandleCropHarvested;
                _farmingService.CropHarvested += HandleCropHarvested;
            }

            if (_placementService != null)
            {
                _placementService.ObjectPlaced -= HandleObjectPlaced;
                _placementService.ObjectPlaced += HandleObjectPlaced;
            }

            if (_meadowGate != null)
            {
                _meadowGate.AreaUnlocked -= HandleAreaUnlocked;
                _meadowGate.AreaUnlocked += HandleAreaUnlocked;
            }

            if (_resourceNodes != null)
            {
                for (int i = 0; i < _resourceNodes.Length; i++)
                {
                    if (_resourceNodes[i] != null)
                    {
                        _resourceNodes[i].NodeDepleted -= HandleResourceNodeDepleted;
                        _resourceNodes[i].NodeDepleted += HandleResourceNodeDepleted;
                    }
                }
            }

            if (_fishingService != null)
            {
                _fishingService.FishCaught -= HandleFishCaught;
                _fishingService.FishCaught += HandleFishCaught;
            }

            if (_craftingService != null)
            {
                _craftingService.ItemCrafted -= HandleItemCrafted;
                _craftingService.ItemCrafted += HandleItemCrafted;
            }

            if (_animalService != null)
            {
                _animalService.AnimalCared -= HandleAnimalCared;
                _animalService.AnimalCared += HandleAnimalCared;
            }
        }

        private void Unbind()
        {
            if (_farmingService != null)
            {
                _farmingService.PlotTilled -= HandlePlotTilled;
                _farmingService.PlotWatered -= HandlePlotWatered;
                _farmingService.CropHarvested -= HandleCropHarvested;
            }

            if (_placementService != null)
            {
                _placementService.ObjectPlaced -= HandleObjectPlaced;
            }

            if (_meadowGate != null)
            {
                _meadowGate.AreaUnlocked -= HandleAreaUnlocked;
            }

            if (_resourceNodes != null)
            {
                for (int i = 0; i < _resourceNodes.Length; i++)
                {
                    if (_resourceNodes[i] != null)
                    {
                        _resourceNodes[i].NodeDepleted -= HandleResourceNodeDepleted;
                    }
                }
            }

            if (_fishingService != null) _fishingService.FishCaught -= HandleFishCaught;
            if (_craftingService != null) _craftingService.ItemCrafted -= HandleItemCrafted;
            if (_animalService != null) _animalService.AnimalCared -= HandleAnimalCared;
        }

        private void HandlePlotTilled(Vector2Int cell)
        {
            EmitBurst(GridCoordinateService.CellToWorldCenter(cell), TillColor, 7);
        }

        private void HandlePlotWatered(Vector2Int cell)
        {
            EmitBurst(GridCoordinateService.CellToWorldCenter(cell), WaterColor, 9);
        }

        private void HandleCropHarvested(string _, int __)
        {
            Vector3 pos = _playerTransform != null ? _playerTransform.position + Vector3.up * 0.25f : Vector3.zero;
            EmitBurst(pos, HarvestColor, 10);
        }

        private void HandleObjectPlaced(PlacedObjectState state)
        {
            if (state == null) return;
            EmitBurst(GridCoordinateService.CellToWorldCenter(state.OriginCell), PlaceColor, 8);
        }

        private void HandleAreaUnlocked(string _)
        {
            Vector3 pos = _meadowGate != null ? _meadowGate.transform.position : Vector3.zero;
            EmitBurst(pos, UnlockColor, 14);
        }

        private void HandleResourceNodeDepleted(ResourceNode node)
        {
            if (node == null) return;
            Color tint = node.RequiredTool == ToolType.Pickaxe ? StoneColor : WoodColor;
            EmitBurst(node.transform.position, tint, 10);
        }

        private void HandleFishCaught(FishCatalogInfo _, int __)
        {
            Vector3 pos = _playerTransform != null ? _playerTransform.position + Vector3.up * 0.25f : Vector3.zero;
            EmitBurst(pos, WaterColor, 12);
        }

        private void HandleItemCrafted(string _, string __, int ___)
        {
            Vector3 pos = _playerTransform != null ? _playerTransform.position + Vector3.up * 0.35f : Vector3.zero;
            EmitBurst(pos, PlaceColor, 10);
        }

        private void HandleAnimalCared(string _, string __)
        {
            Vector3 pos = _playerTransform != null ? _playerTransform.position + Vector3.up * 0.25f : Vector3.zero;
            EmitBurst(pos, HarvestColor, 8);
        }
    }
}
