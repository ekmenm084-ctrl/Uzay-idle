using System.Collections.Generic;
using AstroCore.Core;
using AstroCore.Data;
using UnityEngine;

namespace AstroCore.Characters
{
    /// <summary>
    /// Seçilen 3D koloni karakterini (Commander .. Mechanic) yöneten ve gezegen üssünde 3D olarak oluşturan servis.
    /// </summary>
    public sealed class CharacterManager : MonoBehaviour
    {
        public static CharacterManager Instance { get; private set; }

        [SerializeField] private List<CharacterDefinitionSO> characters = new List<CharacterDefinitionSO>();
        [SerializeField] private Transform colonySpawnPoint;
        [SerializeField] private string selectedCharacterId = "Commander";

        private GameObject spawnedColonyCharacter;

        public IReadOnlyList<CharacterDefinitionSO> Characters => characters;
        public string SelectedCharacterId => selectedCharacterId;
        public CharacterDefinitionSO SelectedCharacter => GetCharacter(selectedCharacterId);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            SpawnActiveCharacterOnColony();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Configure(IEnumerable<CharacterDefinitionSO> defs, Transform spawnAnchor)
        {
            characters.Clear();
            if (defs != null) characters.AddRange(defs);
            colonySpawnPoint = spawnAnchor;
            if (characters.Count > 0 && GetCharacter(selectedCharacterId) == null)
            {
                selectedCharacterId = characters[0].characterId;
            }
        }

        public CharacterDefinitionSO GetCharacter(string characterId)
        {
            for (int i = 0; i < characters.Count; i++)
            {
                if (characters[i] != null && characters[i].characterId == characterId)
                {
                    return characters[i];
                }
            }
            return characters.Count > 0 ? characters[0] : null;
        }

        public bool SelectCharacter(string characterId)
        {
            CharacterDefinitionSO def = GetCharacter(characterId);
            if (def == null) return false;

            selectedCharacterId = def.characterId;
            SpawnActiveCharacterOnColony();
            EventBus.Publish(new CharacterSelectedEvent(def.characterId, def.displayName));
            return true;
        }

        public void RestoreSelectedCharacter(string savedId)
        {
            if (string.IsNullOrEmpty(savedId)) return;
            CharacterDefinitionSO def = GetCharacter(savedId);
            if (def != null)
            {
                selectedCharacterId = def.characterId;
                SpawnActiveCharacterOnColony();
            }
        }

        private void SpawnActiveCharacterOnColony()
        {
            if (colonySpawnPoint == null) return;

            if (spawnedColonyCharacter != null)
            {
                Destroy(spawnedColonyCharacter);
                spawnedColonyCharacter = null;
            }

            for (int i = colonySpawnPoint.childCount - 1; i >= 0; i--)
            {
                Destroy(colonySpawnPoint.GetChild(i).gameObject);
            }

            CharacterDefinitionSO def = SelectedCharacter;
            if (def == null || def.character3DPrefab == null) return;

            spawnedColonyCharacter = Instantiate(def.character3DPrefab, colonySpawnPoint, false);
            spawnedColonyCharacter.name = $"ActiveHero_{def.characterId}";
            spawnedColonyCharacter.transform.localPosition = Vector3.zero;
            spawnedColonyCharacter.transform.localRotation = Quaternion.identity;
            // Oyun içi koloni karakteri önceki (1.45f) boyutunun tam 2 katı (2.90f) olarak ölçeklenir
            spawnedColonyCharacter.transform.localScale = Vector3.one * (1.45f * 2.0f);
        }
    }
}
