using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Plays the shared UI click sound after a button action succeeds.</summary>
[DisallowMultipleComponent]
public sealed class GameAudioButtonHook : MonoBehaviour, IPointerDownHandler
{
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            GameAudioFeedback.PlayUiClick();
        }
    }
}
