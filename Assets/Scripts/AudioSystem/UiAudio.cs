using Items;
using UnityEngine;

namespace AudioSystem
{
    internal static class UiAudio
    {
        private const float FullyZoomedOutVolume = 0.45f;
        private const float HorizontalOffscreenFalloff = 1f;

        public const string Click = "ui.click";
        public const string NodeClick = "ui.nodeClick";
        public const string NodeDeallocation = "ui.nodeDeallocation";
        public const string Open = "ui.panel.open";
        public const string Close = "ui.panel.close";
        public const string Select = "ui.select";
        public const string Confirm = "ui.confirm";
        public const string Reject = "ui.reject";
        public const string Socket = "ui.gem.socket";
        public const string Unsocket = "ui.gem.remove";
        public const string Purchase = "ui.shop.purchase";
        public const string Claim = "ui.reward.claim";
        public const string Victory = "ui.result.victory";
        public const string Defeat = "ui.result.defeat";
        public const string LevelUp = "ui.progression.levelUp";

        public static void Play(string cueId) => GameAudio.Instance?.PlaySfx(cueId);

        public static void PlayAtNode(string cueId, Vector3 position)
        {
            GameAudio audio = GameAudio.Instance;
            if (audio == null || string.IsNullOrWhiteSpace(cueId))
                return;

            Camera view = Camera.main;
            float volumeScale = 1f;
            if (view != null && view.orthographic && view.TryGetComponent(out SkillTreeCameraController treeCamera))
            {
                float zoomOut = Mathf.InverseLerp(treeCamera.minZoom, treeCamera.maxZoom, view.orthographicSize);
                volumeScale = Mathf.Lerp(1f, FullyZoomedOutVolume, zoomOut * zoomOut);
            }

            audio.PlaySfxAt(cueId, position, view, volumeScale,
                horizontalOffscreenFalloff: HorizontalOffscreenFalloff);
        }

        public static void PlayItemUse(ItemDefinition item) => Play(item switch
        {
            GrantSkillPointsConsumableDefinition => "ui.item.skillPoint",
            IncreaseNodePowerItemDefinition => "ui.item.nodePower",
            _ => Confirm
        });
    }
}
