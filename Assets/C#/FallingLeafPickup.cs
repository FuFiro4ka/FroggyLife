using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>One clickable leaf falling inside a UI Canvas.</summary>
public class FallingLeafPickup : MonoBehaviour, IPointerClickHandler
{
    private RectTransform rectTransform;
    private RectTransform fallArea;
    private FrogShopManager wallet;
    private float fallSpeed;
    private int reward;
    private bool collected;

    private void Awake()
    {
        rectTransform = transform as RectTransform;
    }

    public void Initialize(FrogShopManager targetWallet, RectTransform area, float speed, int leafReward)
    {
        wallet = targetWallet;
        fallArea = area;
        fallSpeed = Mathf.Max(0f, speed);
        reward = Mathf.Max(1, leafReward);
    }

    private void Update()
    {
        if (rectTransform == null || fallArea == null) return;

        rectTransform.anchoredPosition += Vector2.down * (fallSpeed * Time.deltaTime);

        float bottom = fallArea.rect.yMin - rectTransform.rect.height;
        if (rectTransform.anchoredPosition.y < bottom)
            Destroy(gameObject);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (collected || eventData.button != PointerEventData.InputButton.Left) return;

        collected = true;
        if (wallet != null)
            wallet.AddLeaves(reward);

        Destroy(gameObject);
    }
}
