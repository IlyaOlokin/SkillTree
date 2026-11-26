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
        [Tooltip("Optional source of formatting values for glossary links.")]
        [SerializeField] private ScriptableObject argumentSource;

        public string Title
        {
            get
            {
                string localizedTitle = GameLocalization.LocalizeValueOrKey(
                    GameLocalization.DescriptionsTable, title);
                if (localizedTitle != title || string.IsNullOrWhiteSpace(title)
                    || !LocalizationSettings.HasSettings)
                {
                    return localizedTitle;
                }

                Locale english = LocalizationSettings.AvailableLocales?.GetLocale(new LocaleIdentifier("en"));
                if (english == null)
                {
                    return localizedTitle;
                }

                var entry = LocalizationSettings.StringDatabase.GetTableEntry(
                    GameLocalization.DescriptionsTable, title, english);
                string englishTitle = entry.Entry?.GetLocalizedString();
                return string.IsNullOrWhiteSpace(englishTitle) ? localizedTitle : englishTitle;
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
                string localizedDescription = GameLocalization.FormatValueOrKey(
                    GameLocalization.DescriptionsTable,
                    descriptions[i],
                    arguments);

                if (!string.IsNullOrWhiteSpace(localizedDescription))
                    localizedDescriptions.Add(localizedDescription);
            }

            return localizedDescriptions;
        }
    }
}
