using UnityEngine;

namespace ForestSurvival
{
    [CreateAssetMenu(menuName = "Forest Survival/Character Skin")]
    public sealed class CharacterSkin : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public GameObject modelPrefab;
        public int order;
    }
}
