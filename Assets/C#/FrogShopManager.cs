using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Small shop for buying frog sprites and placing owned frogs into terrarium spots.
/// Assign five empty Transform objects as frogSpots, in the order you want them filled.
/// </summary>
public class FrogShopManager : MonoBehaviour
{
    [Serializable]
    public class FrogOffer
    {
        [Tooltip("Unique save ID, for example frog_green or frog_blue.")]
        public string id;

        public string frogName;
        [Min(0)] public int price = 10;
        public Sprite sprite;
        [Tooltip("Optional portrait icon for the shop card. If empty, Sprite is used.")]
        public Sprite iconSprite;
        [Min(0f)] public float coinsPerSecond = 1f;

        [Header("Optional shop UI references")]
        public Button buyButton;
        public Image frogIcon;
        public TMP_Text nameLabel;
        public TMP_Text priceLabel;
        public TMP_Text incomeLabel;
        public TMP_Text statusLabel;
    }

    [Header("Wallet")]
    [SerializeField, Min(0)] private int startingCoins = 100;
    [SerializeField] private TMP_Text coinsLabel;
    [SerializeField, Min(0)] private int startingLeaves = 0;
    [SerializeField] private TMP_Text leavesLabel;
    [SerializeField] private bool clickAnywhereForCoin = true;
    [SerializeField, Min(1)] private int coinsPerClick = 1;

    [Header("Terrarium")]
    [Tooltip("Drag the five empty frog spots here, in the order they should be filled.")]
    [SerializeField] private Transform[] frogSpots = new Transform[5];
    [Tooltip("Optional visual prefab. If empty, a simple SpriteRenderer object is created automatically.")]
    [SerializeField] private GameObject frogPrefab;
    [SerializeField] private int frogSortingOrder = 5;
    [Tooltip("Used only when a frog is created as a UI Image under a Canvas spot.")]
    [SerializeField] private Vector2 uiFrogSize = new Vector2(150f, 150f);

    [Header("Shop Offers")]
    [SerializeField] private FrogOffer[] offers;
    [SerializeField] private GameObject shopPanel;

    private const string CoinsKey = "FroggyLife.Shop.Coins";
    private const string LeavesKey = "FroggyLife.Shop.Leaves";
    private const string OwnedKeyPrefix = "FroggyLife.Shop.Owned.";
    private const string SlotKeyPrefix = "FroggyLife.Shop.Slot.";

    private int coins;
    private int leaves;
    private GameObject[] spawnedFrogs;
    private UnityAction[] buttonActions;
    private float fractionalCoins;
    private float passiveSaveTimer;

    public int Coins => coins;
    public int Leaves => leaves;

    public void OpenShop()
    {
        if (shopPanel != null) shopPanel.SetActive(true);
    }

    public void CloseShop()
    {
        if (shopPanel != null) shopPanel.SetActive(false);
    }

    public void ToggleShop()
    {
        if (shopPanel != null) shopPanel.SetActive(!shopPanel.activeSelf);
    }

    private void Awake()
    {
        LoadCoins();
        LoadLeaves();
        spawnedFrogs = new GameObject[frogSpots == null ? 0 : frogSpots.Length];
    }

    private void Start()
    {
        HookButtons();
        SpawnPreviouslyOwnedFrogs();
        RefreshUI();
    }

    private void Update()
    {
        if (clickAnywhereForCoin && LeftMouseButtonPressedThisFrame())
            AddCoins(coinsPerClick);

        float coinsPerSecond = GetTotalCoinsPerSecond();
        if (coinsPerSecond > 0f)
        {
            fractionalCoins += coinsPerSecond * Time.deltaTime;
            int earnedCoins = Mathf.FloorToInt(fractionalCoins);
            if (earnedCoins > 0)
            {
                fractionalCoins -= earnedCoins;
                coins += earnedCoins;
                RefreshUI();
            }

            passiveSaveTimer += Time.deltaTime;
            if (passiveSaveTimer >= 2f)
            {
                SaveCoins();
                passiveSaveTimer = 0f;
            }
        }
    }

    private void OnDestroy()
    {
        if (offers == null) return;

        for (int i = 0; i < offers.Length; i++)
        {
            if (offers[i] != null && offers[i].buyButton != null && buttonActions != null && i < buttonActions.Length && buttonActions[i] != null)
                offers[i].buyButton.onClick.RemoveListener(buttonActions[i]);
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveWallet();
    }

    private void OnApplicationQuit()
    {
        SaveWallet();
    }

    private void LoadCoins()
    {
        if (PlayerPrefs.HasKey(CoinsKey))
        {
            coins = Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey));
        }
        else
        {
            coins = startingCoins;
            SaveCoins();
        }
    }

    private void LoadLeaves()
    {
        if (PlayerPrefs.HasKey(LeavesKey))
            leaves = Mathf.Max(0, PlayerPrefs.GetInt(LeavesKey));
        else
        {
            leaves = startingLeaves;
            SaveLeaves();
        }
    }

    private static bool LeftMouseButtonPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    private void HookButtons()
    {
        if (offers == null) return;
        buttonActions = new UnityAction[offers.Length];

        for (int i = 0; i < offers.Length; i++)
        {
            int offerIndex = i;
            FrogOffer offer = offers[i];
            if (offer == null) continue;

            if (offer.buyButton != null)
            {
                buttonActions[i] = () => TryBuyFrog(offerIndex);
                offer.buyButton.onClick.AddListener(buttonActions[i]);
            }
        }
    }

    private void SpawnPreviouslyOwnedFrogs()
    {
        if (offers == null) return;

        for (int i = 0; i < offers.Length; i++)
        {
            FrogOffer offer = offers[i];
            if (offer == null || !IsOwned(i) || offer.sprite == null) continue;

            int savedSpot = PlayerPrefs.GetInt(GetSlotKey(i), -1);
            int spotIndex = IsSpotFree(savedSpot) ? savedSpot : FindFreeSpot();
            if (spotIndex < 0) break;

            SpawnFrog(i, spotIndex);
            PlayerPrefs.SetInt(GetSlotKey(i), spotIndex);
        }

        PlayerPrefs.Save();
    }

    /// <summary>Call from a screen-tap button or other reward source.</summary>
    public void AddCoins(int amount)
    {
        if (amount <= 0) return;

        coins += amount;
        SaveCoins();
        RefreshUI();
    }

    /// <summary>Call this when the player clicks a falling leaf.</summary>
    public void AddLeaves(int amount)
    {
        if (amount <= 0) return;

        leaves += amount;
        SaveLeaves();
        RefreshUI();
    }

    /// <summary>Can also be called directly from a Unity Button OnClick event.</summary>
    public void TryBuyFrog(int offerIndex)
    {
        if (offers == null || offerIndex < 0 || offerIndex >= offers.Length) return;

        FrogOffer offer = offers[offerIndex];
        if (offer == null) return;

        if (IsOwned(offerIndex) || offer.sprite == null) return;

        int spotIndex = FindFreeSpot();
        if (spotIndex < 0 || coins < offer.price) return;

        coins -= offer.price;
        PlayerPrefs.SetInt(GetOwnedKey(offerIndex), 1);
        PlayerPrefs.SetInt(GetSlotKey(offerIndex), spotIndex);
        SaveCoins();
        SpawnFrog(offerIndex, spotIndex);
        RefreshUI();
    }

    private void SpawnFrog(int offerIndex, int spotIndex)
    {
        if (frogSpots == null || spotIndex < 0 || spotIndex >= frogSpots.Length) return;

        Transform spot = frogSpots[spotIndex];
        if (spot == null) return;

        FrogOffer offer = offers[offerIndex];
        GameObject frog;

        if (frogPrefab != null)
        {
            frog = Instantiate(frogPrefab, spot, false);
            frog.transform.localPosition = Vector3.zero;
            frog.transform.localRotation = Quaternion.identity;
        }
        else
        {
            string objectName = string.IsNullOrWhiteSpace(offer.frogName) ? offer.id : offer.frogName;

            if (spot is RectTransform)
            {
                frog = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                frog.transform.SetParent(spot, false);
                RectTransform rect = (RectTransform)frog.transform;
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = uiFrogSize;
            }
            else
            {
                frog = new GameObject(objectName);
                frog.transform.SetParent(spot, false);
            }
        }

        Image uiImage = frog.GetComponentInChildren<Image>();
        if (uiImage != null)
        {
            uiImage.sprite = offer.sprite;
            uiImage.preserveAspect = true;
            uiImage.raycastTarget = false;
        }
        else
        {
            SpriteRenderer spriteRenderer = frog.GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer == null)
                spriteRenderer = frog.AddComponent<SpriteRenderer>();

            spriteRenderer.sprite = offer.sprite;
            spriteRenderer.sortingOrder = frogSortingOrder;
        }
        spawnedFrogs[spotIndex] = frog;
    }

    private int FindFreeSpot()
    {
        if (frogSpots == null || spawnedFrogs == null) return -1;

        for (int i = 0; i < frogSpots.Length; i++)
        {
            if (frogSpots[i] != null && spawnedFrogs[i] == null)
                return i;
        }

        return -1;
    }

    private bool IsOwned(int offerIndex)
    {
        return PlayerPrefs.GetInt(GetOwnedKey(offerIndex), 0) == 1;
    }

    private string GetOwnedKey(int offerIndex)
    {
        return OwnedKeyPrefix + GetOfferId(offerIndex);
    }

    private void SaveCoins()
    {
        PlayerPrefs.SetInt(CoinsKey, coins);
        PlayerPrefs.Save();
    }

    private void SaveLeaves()
    {
        PlayerPrefs.SetInt(LeavesKey, leaves);
        PlayerPrefs.Save();
    }

    private void SaveWallet()
    {
        PlayerPrefs.SetInt(CoinsKey, coins);
        PlayerPrefs.SetInt(LeavesKey, leaves);
        PlayerPrefs.Save();
    }

    private void RefreshUI()
    {
        if (coinsLabel != null)
            coinsLabel.text = coins.ToString();
        if (leavesLabel != null)
            leavesLabel.text = leaves.ToString();

        if (offers == null) return;

        int freeSpots = CountFreeSpots();

        for (int i = 0; i < offers.Length; i++)
        {
            FrogOffer offer = offers[i];
            if (offer == null) continue;

            bool owned = IsOwned(i);
            bool hasImage = offer.sprite != null;

            if (offer.nameLabel != null)
                offer.nameLabel.text = offer.frogName;
            if (offer.priceLabel != null)
                offer.priceLabel.text = $"Цена: {offer.price}";
            if (offer.incomeLabel != null)
                offer.incomeLabel.text = $"Доход: +{offer.coinsPerSecond:0.##}/с";
            if (offer.frogIcon != null)
            {
                offer.frogIcon.sprite = offer.iconSprite != null ? offer.iconSprite : offer.sprite;
                offer.frogIcon.preserveAspect = true;
            }

            if (offer.statusLabel != null)
            {
                if (owned) offer.statusLabel.text = "Куплена";
                else if (!hasImage) offer.statusLabel.text = "Нет спрайта";
                else if (freeSpots == 0) offer.statusLabel.text = "Нет места";
                else if (coins < offer.price) offer.statusLabel.text = "Не хватает монет";
                else offer.statusLabel.text = "Купить";
            }

            if (offer.buyButton != null)
                offer.buyButton.interactable = !owned && hasImage && freeSpots > 0 && coins >= offer.price;
        }
    }

    private int CountFreeSpots()
    {
        if (frogSpots == null || spawnedFrogs == null) return 0;

        int count = 0;
        for (int i = 0; i < frogSpots.Length; i++)
        {
            if (frogSpots[i] != null && spawnedFrogs[i] == null)
                count++;
        }

        return count;
    }

    private float GetTotalCoinsPerSecond()
    {
        if (offers == null) return 0f;

        float total = 0f;
        for (int i = 0; i < offers.Length; i++)
        {
            FrogOffer offer = offers[i];
            if (offer != null && IsOwned(i))
                total += Mathf.Max(0f, offer.coinsPerSecond);
        }

        return total;
    }

    private bool IsSpotFree(int index)
    {
        return index >= 0 && frogSpots != null && spawnedFrogs != null &&
               index < frogSpots.Length && frogSpots[index] != null && spawnedFrogs[index] == null;
    }

    private string GetSlotKey(int offerIndex)
    {
        return SlotKeyPrefix + GetOfferId(offerIndex);
    }

    private string GetOfferId(int offerIndex)
    {
        FrogOffer offer = offers[offerIndex];
        return string.IsNullOrWhiteSpace(offer.id) ? offerIndex.ToString() : offer.id.Trim();
    }
}