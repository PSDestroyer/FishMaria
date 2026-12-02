using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyFishing
{
    internal sealed class FishingLocalization
    {
        private static readonly (string code, string name)[] Languages =
        {
            ("en", "English"), ("fr", "Français"), ("it", "Italiano"), ("de", "Deutsch"),
            ("es-ES", "Español (España)"), ("ar", "ﺔﻴﺑﺮﻌﻟﺍ"), ("bg", "Български"),
            ("cs", "Čeština"), ("da", "Dansk"), ("nl", "Nederlands"), ("fi", "Suomi"),
            ("el", "Ελληνικά"), ("hu", "Magyar"), ("id", "Indonesia"), ("ja", "日本語"),
            ("ko", "한국어"), ("ms", "Melayu"), ("nb", "Norsk"), ("pl", "Polski"),
            ("pt-BR", "Português (Brasil)"), ("pt-PT", "Português (Portugal)"),
            ("ro", "Română"), ("ru", "Русский"), ("zh-Hans", "简体中文"),
            ("es-419", "Español (Latinoamérica)"), ("sv", "Svenska"), ("th", "ไทย"),
            ("zh-Hant", "繁體中文"), ("tr", "Türkçe"), ("uk", "Українська"), ("vi", "Tiếng Việt")
        };

        [Serializable]
        private sealed class Catalog
        {
            public Entry[] entries;
        }

        [Serializable]
        private sealed class Entry
        {
            public string source;
            public string value;
        }

        private readonly Dictionary<string, string> translations = new Dictionary<string, string>();
        public bool IsEnglish { get; private set; } = true;
        public bool IsRightToLeft { get; private set; }
        public Font Font { get; private set; }

        public static int Index(string code)
        {
            int index = Array.FindIndex(Languages, language => language.code == code);
            return Mathf.Max(0, index);
        }

        public static string Code(int index) => Languages[index].code;
        public static string Name(int index) => Languages[index].name;
        public static int Cycle(int index, int direction) => (index + direction + Languages.Length) % Languages.Length;

        public static Font LoadFont(int index)
        {
            string variant = Code(index) switch
            {
                "ar" => "Arabic",
                "ja" => "Japanese",
                "ko" => "Korean",
                "th" => "Thai",
                "zh-Hans" => "ChineseSimplified",
                "zh-Hant" => "ChineseTraditional",
                _ => "General"
            };
            return Resources.Load<Font>("HappyFishing/Localization/" + variant);
        }

        public void Select(string code)
        {
            int index = Index(code);
            code = Code(index);
            IsEnglish = index == 0;
            IsRightToLeft = code == "ar";
            Font = IsEnglish ? null : LoadFont(index);
            translations.Clear();
            if (IsEnglish) return;

            TextAsset asset = Resources.Load<TextAsset>("HappyFishing/Localization/" + code);
            if (!asset) return;
            Catalog catalog = JsonUtility.FromJson<Catalog>(asset.text);
            foreach (Entry entry in catalog.entries)
                translations[entry.source] = entry.value;
        }

        public string Text(string source) =>
            translations.TryGetValue(source, out string value) ? value : source;

        public string Format(string source, params object[] args) => string.Format(Text(source), args);
    }
}
