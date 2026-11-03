using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ForestSurvival
{
    /// <summary>English is the source language. Translate at the UI boundary so changing
    /// language also updates existing notifications without changing gameplay identifiers.</summary>
    public static class GameLanguage
    {
        const string PreferenceKey = "ForestSurvival.Language";
        public static bool Vietnamese { get; private set; }
        [Serializable] public sealed class Entry { public string en, vi; }
        [Serializable] sealed class Catalogue { public Entry[] entries; }
        static readonly Dictionary<string,string> translations = new Dictionary<string,string>();
        static readonly Dictionary<string,string> cache = new Dictionary<string,string>();
        static Regex phrases;
        public static void Load() { Vietnamese = PlayerPrefs.GetString(PreferenceKey,"en") == "vi"; }
        public static void SetVietnamese(bool value)
        {
            Vietnamese=value;
            PlayerPrefs.SetString(PreferenceKey,value ? "vi" : "en");
            PlayerPrefs.Save();
        }
        static void EnsureLoaded()
        {
            if(phrases!=null)return;
            var asset=Resources.Load<TextAsset>("Localization/Vietnamese");
            if(asset==null)return;
            var data=JsonUtility.FromJson<Catalogue>(asset.text);
            foreach(var entry in data.entries)
                if(!string.IsNullOrEmpty(entry.en)&&!string.IsNullOrEmpty(entry.vi))translations[entry.en]=entry.vi;
            // Longest complete phrase wins. Boundaries prevent ON from matching INJECTION,
            // and replacement is a single pass: translated text is never translated again.
            phrases=new Regex(string.Join("|",translations.Keys.OrderByDescending(k=>k.Length).Select(k=>
                (char.IsLetterOrDigit(k[0])?@"(?<![\p{L}\p{N}])":"")+Regex.Escape(k)+
                (k.EndsWith("x",StringComparison.Ordinal)&&k.Contains("PICK")?@"(?![\p{L}])":
                char.IsLetterOrDigit(k[k.Length-1])?@"(?![\p{L}\p{N}])":""))));
        }
        public static string Text(string english)
        {
            if(!Vietnamese||string.IsNullOrEmpty(english))return english;
            EnsureLoaded();
            if(translations.TryGetValue(english,out var exact))return exact;
            if(cache.TryGetValue(english,out var saved))return saved;
            var result=phrases==null?english:phrases.Replace(english,m=>translations[m.Value]);
            if(cache.Count>=512)cache.Clear(); // Timers/ammo counters must not grow this indefinitely.
            cache[english]=result;return result;
        }
        public static string Choose(string english,string vietnamese)
            =>Vietnamese&&!string.IsNullOrEmpty(vietnamese)?vietnamese:english;
    }
}
