using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Battle.MiniGames
{
    /// <summary>Mouse-only input target authored on the lethal-strike activator prefab.</summary>
    public sealed class LethalStrikeActivatorPointerInput : MonoBehaviour, IPointerClickHandler
    {
        internal Action Clicked;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button == PointerEventData.InputButton.Left) Clicked?.Invoke();
        }
    }
}
