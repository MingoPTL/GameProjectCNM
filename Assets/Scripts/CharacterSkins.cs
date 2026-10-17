using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ForestSurvival
{
    public static class CharacterSkins
    {
        public const string DefaultId = "soldier";
        const string PreferenceKey = "ForestSurvival.CharacterSkin";
        public sealed class Choice
        {
            public string Id { get; }
            public string Name { get; }
            public string Description { get; }
            public GameObject Prefab { get; }
            public Choice(string id, string name, string description, GameObject prefab)
            { Id = id; Name = name; Description = description; Prefab = prefab; }
        }
        static IReadOnlyList<Choice> choices;
        public static IReadOnlyList<Choice> All
        {
            get
            {
                if (choices != null) return choices;
                var result = new List<Choice> {
                    new Choice(DefaultId, "NGƯỜI SỐNG SÓT", "Trang phục người lính quen thuộc của khu rừng Huyết Mộc.", Resources.Load<GameObject>("Characters/Survivor"))
                };
                var ids = new HashSet<string>(StringComparer.Ordinal) { DefaultId };
                foreach (var skin in Resources.LoadAll<CharacterSkin>("Skins").OrderBy(s => s.order).ThenBy(s => s.id, StringComparer.Ordinal))
                {
                    if (string.IsNullOrWhiteSpace(skin.id) || string.IsNullOrWhiteSpace(skin.displayName)
                        || skin.modelPrefab == null || skin.modelPrefab.GetComponentInChildren<Renderer>(true) == null
                        || !ids.Add(skin.id)) continue;
                    result.Add(new Choice(skin.id, skin.displayName, skin.description, skin.modelPrefab));
                }
                choices = result.AsReadOnly(); return choices;
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { choices = null; }
        public static Choice Find(string id) => All.FirstOrDefault(s => s.Id == id) ?? All[0];
        public static Choice Selected => Find(PlayerPrefs.GetString(PreferenceKey, DefaultId));
        public static void Save(Choice choice)
        {
            PlayerPrefs.SetString(PreferenceKey, choice.Id); PlayerPrefs.Save();
        }
    }
}
