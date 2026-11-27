using System;
using UnityEngine;

namespace DreamIsland.Animals
{
    public enum AnimalSpecies
    {
        Chicken = 0,
        Rabbit = 1
    }

    /// <summary>
    /// Immutable-at-runtime ScriptableObject defining an island animal species, feed rule, and daily product.
    /// </summary>
    [CreateAssetMenu(fileName = "Animal_", menuName = "Dream Island/Data/Animal Definition")]
    public sealed class AnimalDefinition : ScriptableObject
    {
        [SerializeField] private string m_AnimalId = string.Empty;
        [SerializeField] private string m_DisplayName = string.Empty;
        [SerializeField] private AnimalSpecies m_Species = AnimalSpecies.Chicken;
        [SerializeField] private string m_FeedItemId = "res_animal_feed";
        [SerializeField] private string m_ProductItemId = string.Empty;
        [SerializeField] private int m_ProductAmount = 1;
        [SerializeField] private float m_MoveSpeed = 1.05f;
        [SerializeField] private Sprite[] m_Frames = Array.Empty<Sprite>();

        public string AnimalId => m_AnimalId;
        public string DisplayName => m_DisplayName;
        public AnimalSpecies Species => m_Species;
        public string FeedItemId => m_FeedItemId;
        public string ProductItemId => m_ProductItemId;
        public int ProductAmount => Mathf.Max(1, m_ProductAmount);
        public float MoveSpeed => Mathf.Max(0.2f, m_MoveSpeed);
        public Sprite[] Frames => m_Frames;

        public void Configure(
            string animalId,
            string displayName,
            AnimalSpecies species,
            string feedItemId,
            string productItemId,
            int productAmount,
            float moveSpeed,
            Sprite[] frames)
        {
            m_AnimalId = animalId != null ? animalId.Trim() : string.Empty;
            m_DisplayName = displayName ?? string.Empty;
            m_Species = species;
            m_FeedItemId = feedItemId != null ? feedItemId.Trim() : string.Empty;
            m_ProductItemId = productItemId != null ? productItemId.Trim() : string.Empty;
            m_ProductAmount = Mathf.Max(1, productAmount);
            m_MoveSpeed = Mathf.Max(0.2f, moveSpeed);
            m_Frames = frames ?? Array.Empty<Sprite>();
        }
    }
}
