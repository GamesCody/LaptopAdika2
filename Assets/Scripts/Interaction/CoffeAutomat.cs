using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CoffeAutomat : MonoBehaviour, IInteractable
{
    [System.Serializable]
    private class ProductData
    {
        public enum StatType
        {
            None,
            Speed,
            Health,
            Cooldown
        }

        [Header("Produkt")]
        public string productName = "Kawa";
        public string productDescription = "+1 szybkosc";
        public string inventoryItemName = "Kawa";
        public int price = 12;
        public Sprite productSprite;
        public GameObject spawnedProductPrefab;
        public StatType affectedStat = StatType.Speed;
        public float statValue = 1f;
    }

    private class ProductSlotUI
    {
        public Image productImage;
        public TextMeshProUGUI productNameText;
        public TextMeshProUGUI productDescriptionText;
        public TextMeshProUGUI priceText;
        public Button buyButton;
    }

    private class SessionStatsRuntimeBridge : MonoBehaviour
    {
        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Start()
        {
            StartCoroutine(ApplyNextFrame());
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            StartCoroutine(ApplyNextFrame());
        }

        private System.Collections.IEnumerator ApplyNextFrame()
        {
            yield return null;
            CoffeAutomat.ApplySessionStatsToScene();
        }
    }

    [Header("Produkty")]
    [SerializeField] private ProductData[] products =
    {
        new ProductData(),
        new ProductData
        {
            productName = "Herbata",
            productDescription = "+5 energii",
            inventoryItemName = "Herbata",
            price = 10
        },
        new ProductData
        {
            productName = "Kanapka",
            productDescription = "+10 glodu",
            inventoryItemName = "Kanapka",
            price = 18
        }
    };

    [Header("Interakcja")]
    [SerializeField] private string interactionLabel = "Kup cos z automatu";
    [SerializeField] private bool disablePlayerMovementWhileOpen = true;
    [SerializeField] private Transform productSpawnPoint;
    [SerializeField] private float feedbackVisibleSeconds = 2f;

    [Header("Statystyki Gracza")]
    [SerializeField] private float playerSpeedStat = 5f;
    [SerializeField] private int playerHealthStat = 5;
    [SerializeField] private float playerCooldownStat = 0.5f;

    [Header("Opcjonalne Referencje UI")]
    [SerializeField] private Canvas existingCanvas;
    [SerializeField] private Button closeButton;
    [SerializeField] private TextMeshProUGUI feedbackText;
    [SerializeField] private TextMeshProUGUI statsText;

    private readonly ProductSlotUI[] productSlots = new ProductSlotUI[3];
    private GameObject runtimeCanvasObject;
    private GameObject panelRoot;
    private PlayerMovement cachedPlayerMovement;
    private bool previousPlayerMovementState;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLockState;
    private bool isPanelOpen;
    private float feedbackHideTime = -1f;

    private static bool sessionStatsInitialized;
    private static float sessionSpeedStat;
    private static int sessionHealthStat;
    private static float sessionCooldownStat;
    private static float baseSpeedStat;
    private static int baseHealthStat;
    private static float baseCooldownStat;
    private static SessionStatsRuntimeBridge runtimeBridge;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSessionStats()
    {
        sessionStatsInitialized = false;
        sessionSpeedStat = 0f;
        sessionHealthStat = 0;
        sessionCooldownStat = 0f;
        baseSpeedStat = 0f;
        baseHealthStat = 0;
        baseCooldownStat = 0f;
        runtimeBridge = null;
    }

    private void Awake()
    {
        if (productSpawnPoint == null)
            productSpawnPoint = transform;

        EnsureProductArraySize();
        EnsureRuntimeBridge();
        InitializeSessionStats();
        ApplyStatsToPlayer();
        EnsureUIExists();
        HidePanel();
    }

    private void OnValidate()
    {
        EnsureProductArraySize();
    }

    private void Update()
    {
        if (feedbackText != null && feedbackHideTime > 0f && Time.unscaledTime >= feedbackHideTime)
        {
            feedbackText.text = "";
            feedbackHideTime = -1f;
        }

        if (!isPanelOpen || Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            CloseShop();
    }

    private void OnDisable()
    {
        if (isPanelOpen)
            LockPlayerForUI(false);
    }

    public void Interact()
    {
        if (isPanelOpen)
            return;

        EnsureUIExists();
        RefreshUI();
        ShowPanel();
    }

    public string GetDescription()
    {
        return interactionLabel;
    }

    public bool CanInteract()
    {
        return !isPanelOpen;
    }

    private void BuyProduct(int productIndex)
    {
        if (productIndex < 0 || productIndex >= products.Length || products[productIndex] == null)
            return;

        ProductData product = products[productIndex];
        PlayerInventory inventory = FindObjectOfType<PlayerInventory>();
        if (inventory != null)
        {
            string itemName = string.IsNullOrWhiteSpace(product.inventoryItemName)
                ? product.productName
                : product.inventoryItemName;

            inventory.AddItem(itemName);
        }
        else
        {
            Debug.LogWarning("[CoffeAutomat] Nie znaleziono PlayerInventory na scenie.");
        }

        if (product.spawnedProductPrefab != null)
        {
            Vector3 spawnPosition = productSpawnPoint != null ? productSpawnPoint.position : transform.position;
            Quaternion spawnRotation = productSpawnPoint != null ? productSpawnPoint.rotation : transform.rotation;
            Instantiate(product.spawnedProductPrefab, spawnPosition, spawnRotation);
        }

        ApplyProductStats(product);

        if (feedbackText != null)
        {
            feedbackText.text = $"Kupiono: {product.productName} ({GetStatEffectText(product)})";
            feedbackHideTime = Time.unscaledTime + Mathf.Max(0f, feedbackVisibleSeconds);
        }
    }

    private void EnsureProductArraySize()
    {
        if (products != null && products.Length == 3)
            return;

        ProductData[] resizedProducts = new ProductData[3];
        if (products != null)
        {
            for (int i = 0; i < Mathf.Min(products.Length, resizedProducts.Length); i++)
                resizedProducts[i] = products[i];
        }

        for (int i = 0; i < resizedProducts.Length; i++)
        {
            if (resizedProducts[i] == null)
                resizedProducts[i] = new ProductData();
        }

        products = resizedProducts;
    }

    private void EnsureUIExists()
    {
        if (runtimeCanvasObject != null)
        {
            WireButtons();
            EnsureEventSystemExists();
            return;
        }

        CreateRuntimeUI();
        WireButtons();
        EnsureEventSystemExists();
    }

    private void CreateRuntimeUI()
    {
        runtimeCanvasObject = new GameObject("CoffeeAutomatCanvas");
        existingCanvas = runtimeCanvasObject.AddComponent<Canvas>();
        existingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        existingCanvas.sortingOrder = 200;
        runtimeCanvasObject.AddComponent<GraphicRaycaster>();

        CanvasScaler scaler = runtimeCanvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        panelRoot = CreateUIObject("Panel", runtimeCanvasObject.transform);
        Image panelImage = panelRoot.AddComponent<Image>();
        panelImage.color = new Color(1f, 1f, 1f, 0.86f);

        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(900f, 600f);
        panelRect.anchoredPosition = Vector2.zero;

        GameObject closeObject = CreateUIObject("CloseButton", panelRoot.transform);
        closeButton = closeObject.AddComponent<Button>();
        Image closeImage = closeObject.AddComponent<Image>();
        closeImage.color = new Color(0.88f, 0.25f, 0.25f, 1f);

        RectTransform closeRect = closeObject.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.sizeDelta = new Vector2(48f, 48f);
        closeRect.anchoredPosition = new Vector2(-16f, -16f);

        TextMeshProUGUI closeLabel = CreateText("X", closeObject.transform, 28, TextAlignmentOptions.Center);
        StretchToParent(closeLabel.rectTransform);

        CreateProductSlot(0, new Vector2(0f, 170f));
        CreateProductSlot(1, new Vector2(0f, 0f));
        CreateProductSlot(2, new Vector2(0f, -170f));
        CreateSeparator(new Vector2(0f, 85f));
        CreateSeparator(new Vector2(0f, -85f));

        feedbackText = CreateText("", panelRoot.transform, 24, TextAlignmentOptions.Center);
        RectTransform feedbackRect = feedbackText.rectTransform;
        feedbackRect.anchorMin = new Vector2(0.5f, 0f);
        feedbackRect.anchorMax = new Vector2(0.5f, 0f);
        feedbackRect.pivot = new Vector2(0.5f, 0.5f);
        feedbackRect.sizeDelta = new Vector2(620f, 42f);
        feedbackRect.anchoredPosition = new Vector2(0f, 36f);
        feedbackText.color = new Color(0.12f, 0.12f, 0.12f, 1f);

        statsText = CreateText("", panelRoot.transform, 22, TextAlignmentOptions.Center);
        RectTransform statsRect = statsText.rectTransform;
        statsRect.anchorMin = new Vector2(0.5f, 0f);
        statsRect.anchorMax = new Vector2(0.5f, 0f);
        statsRect.pivot = new Vector2(0.5f, 0.5f);
        statsRect.sizeDelta = new Vector2(760f, 34f);
        statsRect.anchoredPosition = new Vector2(0f, 70f);
        statsText.color = new Color(0.18f, 0.18f, 0.18f, 1f);
    }

    private void InitializeSessionStats()
    {
        PlayerMovement movement = FindObjectOfType<PlayerMovement>();
        BattlePlayer battlePlayer = FindObjectOfType<BattlePlayer>();
        PlayerHealth health = FindObjectOfType<PlayerHealth>();

        if (movement == null && battlePlayer == null && health == null)
            return;

        if (movement != null && !sessionStatsInitialized)
            baseSpeedStat = movement.speed;
        else if (battlePlayer != null && !sessionStatsInitialized)
            baseSpeedStat = battlePlayer.moveSpeed;

        if (health != null)
        {
            if (!sessionStatsInitialized)
            {
                baseHealthStat = health.maxHealth;
                baseCooldownStat = health.damageCooldown;
            }
        }

        if (!sessionStatsInitialized)
        {
            if (Mathf.Approximately(baseSpeedStat, 0f))
                baseSpeedStat = playerSpeedStat;

            if (baseHealthStat <= 0)
                baseHealthStat = playerHealthStat;

            if (baseCooldownStat <= 0f)
                baseCooldownStat = playerCooldownStat;

            sessionSpeedStat = baseSpeedStat;
            sessionHealthStat = baseHealthStat;
            sessionCooldownStat = baseCooldownStat;
            sessionStatsInitialized = true;
        }

        playerSpeedStat = sessionSpeedStat;
        playerHealthStat = sessionHealthStat;
        playerCooldownStat = sessionCooldownStat;
    }

    private void ApplyStatsToPlayer()
    {
        ApplySessionStatsToSceneObjects(playerSpeedStat, playerHealthStat, playerCooldownStat);
        UpdateStatsText();
    }

    private static void ApplySessionStatsToSceneObjects(float speedStat, int healthStat, float cooldownStat)
    {
        PlayerMovement[] movements = FindObjectsOfType<PlayerMovement>(true);
        for (int i = 0; i < movements.Length; i++)
            movements[i].speed = speedStat;

        BattlePlayer[] battlePlayers = FindObjectsOfType<BattlePlayer>(true);
        for (int i = 0; i < battlePlayers.Length; i++)
            battlePlayers[i].moveSpeed = speedStat;

        PlayerHealth[] healthComponents = FindObjectsOfType<PlayerHealth>(true);
        for (int i = 0; i < healthComponents.Length; i++)
            ApplyStatsToHealthComponent(healthComponents[i], healthStat, cooldownStat);
    }

    private static void ApplyStatsToHealthComponent(PlayerHealth health, int healthStat, float cooldownStat)
    {
        if (health == null)
            return;

        int previousMaxHealth = Mathf.Max(1, health.maxHealth);
        int targetMaxHealth = Mathf.Max(1, healthStat);
        int gainedHealth = Mathf.Max(0, targetMaxHealth - previousMaxHealth);

        health.maxHealth = targetMaxHealth;
        health.currentHealth = Mathf.Clamp(health.currentHealth + gainedHealth, 0, health.maxHealth);

        if (health.currentHealth <= 0)
            health.currentHealth = health.maxHealth;

        health.damageCooldown = Mathf.Max(0.05f, cooldownStat);

        if (health.HealthText != null)
            health.HealthText.text = health.currentHealth.ToString();
    }

    private void ApplyProductStats(ProductData product)
    {
        switch (product.affectedStat)
        {
            case ProductData.StatType.Speed:
                playerSpeedStat += product.statValue;
                break;
            case ProductData.StatType.Health:
                playerHealthStat = Mathf.Max(1, playerHealthStat + Mathf.RoundToInt(product.statValue));
                break;
            case ProductData.StatType.Cooldown:
                playerCooldownStat = Mathf.Max(0.05f, playerCooldownStat + product.statValue);
                break;
        }

        sessionSpeedStat = playerSpeedStat;
        sessionHealthStat = playerHealthStat;
        sessionCooldownStat = playerCooldownStat;
        ApplyStatsToPlayer();
    }

    private string GetStatEffectText(ProductData product)
    {
        if (product == null || product.affectedStat == ProductData.StatType.None || Mathf.Approximately(product.statValue, 0f))
            return "brak bonusu";

        string sign = product.statValue > 0f ? "+" : "";
        return product.affectedStat switch
        {
            ProductData.StatType.Speed => $"{sign}{product.statValue} szybkosci",
            ProductData.StatType.Health => $"{sign}{Mathf.RoundToInt(product.statValue)} zycia",
            ProductData.StatType.Cooldown => $"{sign}{product.statValue} s niesmiertelnosci po trafieniu",
            _ => "brak bonusu"
        };
    }

    private void UpdateStatsText()
    {
        if (statsText == null)
            return;

        statsText.text = $"Szybkosc: {playerSpeedStat:0.##}   Zycie: {playerHealthStat}   Niesmiertelnosc po trafieniu: {playerCooldownStat:0.##} s";
    }

    private static void EnsureRuntimeBridge()
    {
        if (runtimeBridge != null)
            return;

        SessionStatsRuntimeBridge existingBridge = FindObjectOfType<SessionStatsRuntimeBridge>();
        if (existingBridge != null)
        {
            runtimeBridge = existingBridge;
            return;
        }

        GameObject bridgeObject = new GameObject("CoffeeAutomatSessionStats");
        DontDestroyOnLoad(bridgeObject);
        runtimeBridge = bridgeObject.AddComponent<SessionStatsRuntimeBridge>();
    }

    public static void ApplySessionStatsToScene()
    {
        if (!sessionStatsInitialized)
            return;

        ApplySessionStatsToSceneObjects(sessionSpeedStat, sessionHealthStat, sessionCooldownStat);
    }

    private void CreateProductSlot(int slotIndex, Vector2 anchoredPosition)
    {
        ProductSlotUI slot = new ProductSlotUI();
        productSlots[slotIndex] = slot;

        GameObject slotRoot = CreateUIObject($"ProductSlot_{slotIndex}", panelRoot.transform);
        RectTransform slotRect = slotRoot.GetComponent<RectTransform>();
        slotRect.anchorMin = new Vector2(0.5f, 0.5f);
        slotRect.anchorMax = new Vector2(0.5f, 0.5f);
        slotRect.pivot = new Vector2(0.5f, 0.5f);
        slotRect.sizeDelta = new Vector2(800f, 130f);
        slotRect.anchoredPosition = anchoredPosition;

        GameObject imageObject = CreateUIObject("ProductImage", slotRoot.transform);
        slot.productImage = imageObject.AddComponent<Image>();
        slot.productImage.preserveAspect = true;
        RectTransform imageRect = imageObject.GetComponent<RectTransform>();
        imageRect.anchorMin = new Vector2(0f, 0.5f);
        imageRect.anchorMax = new Vector2(0f, 0.5f);
        imageRect.pivot = new Vector2(0f, 0.5f);
        imageRect.sizeDelta = new Vector2(176f, 176f);
        imageRect.anchoredPosition = new Vector2(18f, 0f);

        slot.productNameText = CreateText("Produkt", slotRoot.transform, 24, TextAlignmentOptions.MidlineLeft);
        RectTransform nameRect = slot.productNameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0.5f);
        nameRect.anchorMax = new Vector2(0f, 0.5f);
        nameRect.pivot = new Vector2(0f, 1f);
        nameRect.sizeDelta = new Vector2(240f, 32f);
        nameRect.anchoredPosition = new Vector2(220f, 24f);
        slot.productNameText.enableWordWrapping = false;

        slot.productDescriptionText = CreateText("Opis", slotRoot.transform, 19, TextAlignmentOptions.MidlineLeft);
        RectTransform descriptionRect = slot.productDescriptionText.rectTransform;
        descriptionRect.anchorMin = new Vector2(0f, 0.5f);
        descriptionRect.anchorMax = new Vector2(0f, 0.5f);
        descriptionRect.pivot = new Vector2(0f, 0f);
        descriptionRect.sizeDelta = new Vector2(240f, 28f);
        descriptionRect.anchoredPosition = new Vector2(220f, -24f);
        slot.productDescriptionText.color = new Color(0.22f, 0.22f, 0.22f, 1f);
        slot.productDescriptionText.enableWordWrapping = false;

        slot.priceText = CreateText("Cena: 0", slotRoot.transform, 24, TextAlignmentOptions.MidlineLeft);
        RectTransform priceRect = slot.priceText.rectTransform;
        priceRect.anchorMin = new Vector2(0f, 0.5f);
        priceRect.anchorMax = new Vector2(0f, 0.5f);
        priceRect.pivot = new Vector2(0f, 0.5f);
        priceRect.sizeDelta = new Vector2(160f, 36f);
        priceRect.anchoredPosition = new Vector2(470f, 0f);

        GameObject buyObject = CreateUIObject("BuyButton", slotRoot.transform);
        slot.buyButton = buyObject.AddComponent<Button>();
        Image buyImage = buyObject.AddComponent<Image>();
        buyImage.color = new Color(0.2f, 0.62f, 0.28f, 1f);

        RectTransform buyRect = buyObject.GetComponent<RectTransform>();
        buyRect.anchorMin = new Vector2(1f, 0.5f);
        buyRect.anchorMax = new Vector2(1f, 0.5f);
        buyRect.pivot = new Vector2(1f, 0.5f);
        buyRect.sizeDelta = new Vector2(140f, 46f);
        buyRect.anchoredPosition = new Vector2(-18f, 0f);

        TextMeshProUGUI buyLabel = CreateText("Kup", buyObject.transform, 24, TextAlignmentOptions.Center);
        StretchToParent(buyLabel.rectTransform);
    }

    private void CreateSeparator(Vector2 anchoredPosition)
    {
        GameObject separatorObject = CreateUIObject("Separator", panelRoot.transform);
        Image separatorImage = separatorObject.AddComponent<Image>();
        separatorImage.color = new Color(0f, 0f, 0f, 0.14f);

        RectTransform separatorRect = separatorObject.GetComponent<RectTransform>();
        separatorRect.anchorMin = new Vector2(0.5f, 0.5f);
        separatorRect.anchorMax = new Vector2(0.5f, 0.5f);
        separatorRect.pivot = new Vector2(0.5f, 0.5f);
        separatorRect.sizeDelta = new Vector2(780f, 2f);
        separatorRect.anchoredPosition = anchoredPosition;
    }

    private void RefreshUI()
    {
        for (int i = 0; i < productSlots.Length; i++)
        {
            ProductSlotUI slot = productSlots[i];
            ProductData product = i < products.Length ? products[i] : null;

            if (slot == null)
                continue;

            bool hasProduct = product != null && !string.IsNullOrWhiteSpace(product.productName);

            if (slot.productImage != null)
            {
                slot.productImage.sprite = hasProduct ? product.productSprite : null;
                slot.productImage.enabled = hasProduct && product.productSprite != null;
            }

            if (slot.productNameText != null)
                slot.productNameText.text = hasProduct ? product.productName : "Brak produktu";

            if (slot.productDescriptionText != null)
                slot.productDescriptionText.text = hasProduct ? product.productDescription : "";

            if (slot.priceText != null)
                slot.priceText.text = hasProduct ? $"Cena: {product.price}" : "";

            if (slot.buyButton != null)
                slot.buyButton.gameObject.SetActive(hasProduct);
        }

        if (feedbackText != null)
        {
            feedbackText.text = "";
            feedbackHideTime = -1f;
        }

        UpdateStatsText();
    }

    private void ShowPanel()
    {
        if (existingCanvas != null)
            existingCanvas.gameObject.SetActive(true);
        else if (panelRoot != null)
            panelRoot.SetActive(true);

        isPanelOpen = true;
        LockPlayerForUI(true);
    }

    private void HidePanel()
    {
        if (existingCanvas != null)
            existingCanvas.gameObject.SetActive(false);
        else if (panelRoot != null)
            panelRoot.SetActive(false);

        isPanelOpen = false;
    }

    private void CloseShop()
    {
        HidePanel();
        LockPlayerForUI(false);
    }

    private void LockPlayerForUI(bool shouldLock)
    {
        if (shouldLock)
        {
            previousCursorVisible = Cursor.visible;
            previousCursorLockState = Cursor.lockState;

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
                cachedPlayerMovement = player.GetComponent<PlayerMovement>();

            if (disablePlayerMovementWhileOpen && cachedPlayerMovement != null)
            {
                previousPlayerMovementState = cachedPlayerMovement.enabled;
                cachedPlayerMovement.enabled = false;
            }

            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            return;
        }

        if (disablePlayerMovementWhileOpen && cachedPlayerMovement != null)
            cachedPlayerMovement.enabled = previousPlayerMovementState;

        Cursor.visible = previousCursorVisible;
        Cursor.lockState = previousCursorLockState;
    }

    private void WireButtons()
    {
        for (int i = 0; i < productSlots.Length; i++)
        {
            ProductSlotUI slot = productSlots[i];
            if (slot?.buyButton == null)
                continue;

            int capturedIndex = i;
            slot.buyButton.onClick.RemoveAllListeners();
            slot.buyButton.onClick.AddListener(() => BuyProduct(capturedIndex));
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseShop);
            closeButton.onClick.AddListener(CloseShop);
        }
    }

    private void EnsureEventSystemExists()
    {
        if (FindObjectOfType<EventSystem>() != null)
            return;

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private static GameObject CreateUIObject(string objectName, Transform parent)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static TextMeshProUGUI CreateText(string content, Transform parent, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObject = CreateUIObject("Text", parent);
        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = new Color(0.1f, 0.1f, 0.1f, 1f);
        return tmp;
    }

    private static void StretchToParent(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
