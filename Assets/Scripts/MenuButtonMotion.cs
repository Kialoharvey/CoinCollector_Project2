using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Small unscaled hover/press animation for the main menu's carved stone buttons.
/// </summary>
[RequireComponent(typeof(Button))]
public sealed class MenuButtonMotion : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    private RectTransform rectTransform;
    private Image targetImage;
    private Vector3 baseScale;
    private Quaternion baseRotation;
    private bool hovered;
    private bool selected;
    private bool pressed;

    public void Initialize(Image image)
    {
        targetImage = image;
    }

    private void Awake()
    {
        rectTransform = transform as RectTransform;
        if (targetImage == null)
        {
            targetImage = GetComponent<Image>();
        }
        baseScale = transform.localScale;
        baseRotation = transform.localRotation;
    }

    private void OnEnable()
    {
        hovered = false;
        selected = false;
        pressed = false;
    }

    private void Update()
    {
        float targetScale = pressed ? 0.95f : (hovered || selected ? 1.055f : 1f);
        float blend = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
        if (rectTransform != null)
        {
            rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, baseScale * targetScale, blend);
            float wobble = hovered && !pressed ? Mathf.Sin(Time.unscaledTime * 5f) * 0.65f : 0f;
            rectTransform.localRotation = Quaternion.Slerp(
                rectTransform.localRotation,
                baseRotation * Quaternion.Euler(0f, 0f, wobble),
                blend
            );
        }

        if (targetImage != null)
        {
            Color targetColor = pressed
                ? new Color(0.82f, 0.86f, 0.92f, 1f)
                : (hovered || selected ? new Color(1f, 0.96f, 0.78f, 1f) : Color.white);
            targetImage.color = Color.Lerp(targetImage.color, targetColor, blend);
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;
    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        pressed = false;
    }
    public void OnPointerDown(PointerEventData eventData) => pressed = true;
    public void OnPointerUp(PointerEventData eventData) => pressed = false;
    public void OnSelect(BaseEventData eventData) => selected = true;
    public void OnDeselect(BaseEventData eventData) => selected = false;
}
