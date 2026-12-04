using System.Collections.Generic;
using LocalizationSupport;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace TooltipSystem
{
    public interface ITooltipArgumentSource
    {
        object[] GetTooltipArguments(ITooltipDescriptionProvider owner);
    }

    [CreateAssetMenu(fileName = "TooltipDescription", menuName = "Tooltip System/Tooltip Description")]
    public class TooltipDescriptionData : ScriptableObject
    {
        [SerializeField] private string title;
        [SerializeField] private bool showTooltipTitle;
        [SerializeField] [TextArea(2, 6)] private List<string> descriptions = new();
        [SerializeField] private bool fallBackToEnglishForDescriptions;
        [Tooltip("Optional source of formatting values for glossary links.")]
        [SerializeField] private ScriptableObject argumentSource;

        public string Title
        {
            get
            {
                string localizedTitle = GameLocalization.LocalizeValueOrKey(
                    GameLocalization.DescriptionsTable, title);
                return localizedTitle == title ? GetEnglishText(title) ?? localizedTitle : localizedTitle;
            }
        }

        public bool ShowTooltipTitle => showTooltipTitle;

        public IReadOnlyList<string> Descriptions
        {
            get => GetLinkedDescriptions(null);
        }

        public IReadOnlyList<string> GetLinkedDescriptions(ITooltipDescriptionProvider owner)
        {
            return argumentSource is ITooltipArgumentSource source
                ? GetDescriptions(source.GetTooltipArguments(owner))
                : GetDescriptions();
        }

        public IReadOnlyList<string> GetDescriptions(params object[] arguments)
        {
            List<string> localizedDescriptions = new(descriptions.Count);
            for (int i = 0; i < descriptions.Count; i++)
            {
                string keyOrText = descriptions[i];
                string text = GameLocalization.LocalizeValueOrKey(GameLocalization.DescriptionsTable, keyOrText);
                if (fallBackToEnglishForDescriptions && text == keyOrText)
                    text = GetEnglishText(keyOrText) ?? text;

                string localizedDescription = GameLocalization.FormatTemplate(text, arguments);

                if (!string.IsNullOrWhiteSpace(localizedDescription))
                    localizedDescriptions.Add(localizedDescription);
            }

            return localizedDescriptions;
        }

        private static string GetEnglishText(string key)
        {
            if (string.IsNullOrWhiteSpace(key) || !LocalizationSettings.HasSettings)
                return null;

            Locale english = LocalizationSettings.AvailableLocales?.GetLocale(new LocaleIdentifier("en"));
            if (english == null) return null;

            var entry = LocalizationSettings.StringDatabase.GetTableEntry(GameLocalization.DescriptionsTable, key, english);
            string text = entry.Entry?.GetLocalizedString();
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
    }
}
