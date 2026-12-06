using SaveSystem;
using UnityEngine;

namespace MenuTree
{
    [DisallowMultipleComponent]
    public sealed class MenuLocalSettings : MonoBehaviour
    {
        private LocalSettingsService settings;

        public LocalSettingsService Settings
        {
            get
            {
                if (settings == null)
                {
                    settings = new LocalSettingsService(new SaveFileStorage(new SaveFileCodec()));
                    settings.Load();
                }

                return settings;
            }
        }
    }
}
