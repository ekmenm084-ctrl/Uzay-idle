using UnityEngine;

namespace AstroCore.Data
{
    /// <summary>
    /// 6 oynanabilir 3D koloni karakterinin (Commander, Operator, Miner, Scout, Scientist, Mechanic) veri şeması.
    /// </summary>
    [CreateAssetMenu(fileName = "Character_New", menuName = "AstroCore/Data/Character Definition")]
    public sealed class CharacterDefinitionSO : ScriptableObject
    {
        public string characterId = "Commander";
        public string displayName = "COMMANDER";
        public string roleSubtitle = "Koloni Komutanı";
        public string bonusDescription = "+%15 Tüm Maden Geliri";
        public Color accentColor = new Color(0.25f, 0.78f, 1.0f, 1f);

        [Header("Görsel ve Eklemli 3D Prefab")]
        public Sprite portraitSprite;
        public GameObject character3DPrefab;
    }
}
