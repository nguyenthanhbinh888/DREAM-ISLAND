using System.Linq;
using DreamIsland.Editor;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace DreamIsland.Tests.EditMode
{
    public class M1FoundationTests
    {
        [Test]
        public void Physics2DGravity_IsZeroForTopDown()
        {
            Assert.That(Physics2D.gravity, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void SortingLayers_ContainAllRequiredLayersInOrder()
        {
            string[] actual = SortingLayer.layers.Select(l => l.name).ToArray();
            Assert.That(actual, Is.EqualTo(DreamIslandProjectSetup.RequiredSortingLayers));
        }

        [Test]
        public void UserLayersAndTags_AreConfigured()
        {
            foreach (var (index, name) in DreamIslandProjectSetup.RequiredUserLayers)
            {
                Assert.That(LayerMask.LayerToName(index), Is.EqualTo(name));
            }
        }

        [Test]
        public void Renderer2D_UsesCustomAxisYSorting()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>("Assets/Settings/Renderer2D.asset");
            Assert.IsNotNull(renderer);

            var serialized = new SerializedObject(renderer);
            Assert.That(serialized.FindProperty("m_TransparencySortMode").intValue,
                Is.EqualTo((int)TransparencySortMode.CustomAxis));
            Assert.That(serialized.FindProperty("m_TransparencySortAxis").vector3Value,
                Is.EqualTo(new Vector3(0f, 1f, 0f)));
        }

        [Test]
        public void VietnameseFontAsset_IsDefaultAndContainsFullVietnameseGlyphs()
        {
            var regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DreamIslandProjectSetup.RegularFontAssetPath);
            Assert.IsNotNull(regular, "Inter-Regular SDF font asset must exist.");
            Assert.That(TMP_Settings.defaultFontAsset, Is.EqualTo(regular));

            const string vietnameseSample = "Chào mừng đến với Đảo Mơ! Ă Â Đ Ê Ô Ơ Ư ắ ằ ẳ ẵ ặ ế ề ể ễ ệ ớ ờ ở ỡ ợ ứ ừ ử ữ ự";
            bool hasAll = regular.HasCharacters(vietnameseSample, out var missing);
            Assert.IsTrue(hasAll, $"Missing Vietnamese chars: {(missing != null ? string.Join(",", missing) : "none")}");
        }

        [Test]
        public void PlayerSprites_AndTiles_AreSlicedWith32PpuPointFilter()
        {
            var playerSprites = AssetDatabase.LoadAllAssetsAtPath("Assets/_DreamIsland/Art/Characters/spr_char_player_prototype.png")
                .OfType<Sprite>()
                .ToArray();
            Assert.That(playerSprites.Length, Is.EqualTo(16));
            Assert.That(playerSprites[0].pixelsPerUnit, Is.EqualTo(32f));
            Assert.That(playerSprites[0].texture.filterMode, Is.EqualTo(FilterMode.Point));

            string[] expectedTiles =
            {
                "tile_deep_water", "tile_shallow_water", "tile_grass", "tile_flowers",
                "tile_sand", "tile_dirt_path", "tile_wood_deck", "tile_fence",
                "tile_rock", "tile_bush", "tile_pebbles"
            };
            foreach (string tileName in expectedTiles)
            {
                var tile = AssetDatabase.LoadAssetAtPath<Tile>($"{DreamIslandProjectSetup.TilesFolder}/{tileName}.asset");
                Assert.IsNotNull(tile, $"Missing tile asset {tileName}");
                Assert.IsNotNull(tile.sprite, $"Tile {tileName} missing sprite");
            }
        }
    }
}
