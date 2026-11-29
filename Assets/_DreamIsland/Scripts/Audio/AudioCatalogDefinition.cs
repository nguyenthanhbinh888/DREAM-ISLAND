using UnityEngine;

namespace DreamIsland.Audio
{
    public enum SoundCueId
    {
        UiClick = 0,
        ToolSwing = 1,
        FarmTill = 2,
        FarmWater = 3,
        Harvest = 4,
        ShopCoin = 5,
        QuestComplete = 6,
        FishSplash = 7,
        CraftComplete = 8,
        Footstep = 9,
        NpcChime = 10
    }

    /// <summary>
    /// ScriptableObject catalog storing licensed/self-created BGM, Ambience, and SFX AudioClips.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioCatalog", menuName = "Dream Island/Data/Audio Catalog")]
    public sealed class AudioCatalogDefinition : ScriptableObject
    {
        [Header("Background Music & Ambience")]
        [SerializeField] private AudioClip m_BgmMorning;
        [SerializeField] private AudioClip m_AmbienceShore;

        [Header("Gameplay & UI SFX")]
        [SerializeField] private AudioClip m_UiClick;
        [SerializeField] private AudioClip m_ToolSwing;
        [SerializeField] private AudioClip m_FarmTill;
        [SerializeField] private AudioClip m_FarmWater;
        [SerializeField] private AudioClip m_Harvest;
        [SerializeField] private AudioClip m_ShopCoin;
        [SerializeField] private AudioClip m_QuestComplete;
        [SerializeField] private AudioClip m_FishSplash;
        [SerializeField] private AudioClip m_CraftComplete;
        [SerializeField] private AudioClip m_Footstep;
        [SerializeField] private AudioClip m_NpcChime;

        public AudioClip BgmMorning => m_BgmMorning;
        public AudioClip AmbienceShore => m_AmbienceShore;

        public void Configure(
            AudioClip bgmMorning,
            AudioClip ambienceShore,
            AudioClip uiClick,
            AudioClip toolSwing,
            AudioClip farmTill,
            AudioClip farmWater,
            AudioClip harvest,
            AudioClip shopCoin,
            AudioClip questComplete,
            AudioClip fishSplash = null,
            AudioClip craftComplete = null,
            AudioClip footstep = null,
            AudioClip npcChime = null)
        {
            m_BgmMorning = bgmMorning;
            m_AmbienceShore = ambienceShore;
            m_UiClick = uiClick;
            m_ToolSwing = toolSwing;
            m_FarmTill = farmTill;
            m_FarmWater = farmWater;
            m_Harvest = harvest;
            m_ShopCoin = shopCoin;
            m_QuestComplete = questComplete;
            m_FishSplash = fishSplash != null ? fishSplash : harvest;
            m_CraftComplete = craftComplete != null ? craftComplete : questComplete;
            m_Footstep = footstep != null ? footstep : toolSwing;
            m_NpcChime = npcChime != null ? npcChime : uiClick;
        }

        public AudioClip ResolveCue(SoundCueId cueId)
        {
            return cueId switch
            {
                SoundCueId.UiClick => m_UiClick,
                SoundCueId.ToolSwing => m_ToolSwing,
                SoundCueId.FarmTill => m_FarmTill,
                SoundCueId.FarmWater => m_FarmWater,
                SoundCueId.Harvest => m_Harvest,
                SoundCueId.ShopCoin => m_ShopCoin,
                SoundCueId.QuestComplete => m_QuestComplete,
                SoundCueId.FishSplash => m_FishSplash != null ? m_FishSplash : m_Harvest,
                SoundCueId.CraftComplete => m_CraftComplete != null ? m_CraftComplete : m_QuestComplete,
                SoundCueId.Footstep => m_Footstep != null ? m_Footstep : m_ToolSwing,
                SoundCueId.NpcChime => m_NpcChime != null ? m_NpcChime : m_UiClick,
                _ => m_UiClick
            };
        }
    }
}
