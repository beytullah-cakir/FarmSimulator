using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [SerializeField] private TextMeshProUGUI moneyText;
    [Tooltip("Bos birakilirsa moneyText'in yanindaki coin gorseli kullanilir.")]
    [SerializeField] private Image coinIcon;
    [Tooltip("Bos birakilirsa varsayilan ayarlarla olusturulur.")]
    [SerializeField] private CoinFlyEffect coinFlyEffect;

    [SerializeField] private TextMeshProUGUI harvestDurationText;
    [SerializeField] private TextMeshProUGUI fruitIncomeText;
    [SerializeField] private TextMeshProUGUI incomeCostText;
    [SerializeField] private TextMeshProUGUI speedCostText;
    [SerializeField] private TextMeshProUGUI buyTreeCostText;
    [SerializeField] private TextMeshProUGUI incomeLevelText;
    [SerializeField] private TextMeshProUGUI speedLevelText;
    [SerializeField] private TextMeshProUGUI treeLevelText;

    [System.Serializable]
    public class UnlockZoneUI
    {
        public FruitData fruit;
        public TextMeshProUGUI costText;
        public Slider paymentSlider;
    }

    [SerializeField] private System.Collections.Generic.List<UnlockZoneUI> unlockZoneUIs = new();

    [Header("Ad & Boost Timers")]
    [SerializeField] private Slider speedBoostSlider;
    [SerializeField] private TextMeshProUGUI speedBoostTimerText;
    [SerializeField] private Slider incomeBoostSlider;
    [SerializeField] private TextMeshProUGUI incomeBoostTimerText;
    [SerializeField] private Slider adBoostSlider;
    [SerializeField] private TextMeshProUGUI adBoostTimerText;

    private HarvestZone activeHarvestZone;

    private int flyingMoney; // Eklendi ama coini henuz UI'a varmadi

    private void Awake()
    {
        Instance = this;

        if (coinFlyEffect == null) coinFlyEffect = GetComponent<CoinFlyEffect>();
        if (coinFlyEffect == null) coinFlyEffect = gameObject.AddComponent<CoinFlyEffect>();
        if (coinIcon == null) coinIcon = FindCoinIcon();
    }

    private Image FindCoinIcon()
    {
        if (moneyText == null || moneyText.transform.parent == null) return null;

        foreach (Image image in moneyText.transform.parent.GetComponentsInChildren<Image>(true))
        {
            if (image.sprite != null && image.sprite.name.IndexOf("coin", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return image;
        }
        return null;
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnMoneyChanged += UpdateMoneyDisplay;
            UpdateMoneyDisplay(GameManager.Instance.PlayerMoney);
        }

        if (speedBoostSlider != null) speedBoostSlider.gameObject.SetActive(false);
        if (speedBoostTimerText != null) speedBoostTimerText.gameObject.SetActive(false);
        if (incomeBoostSlider != null) incomeBoostSlider.gameObject.SetActive(false);
        if (incomeBoostTimerText != null) incomeBoostTimerText.gameObject.SetActive(false);
        if (adBoostSlider != null) adBoostSlider.gameObject.SetActive(false);
        if (adBoostTimerText != null) adBoostTimerText.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnMoneyChanged -= UpdateMoneyDisplay;
        if (Instance == this) Instance = null;
    }

    public void UpdateMoneyDisplay(int currentMoney)
    {
        // Havadaki coinlerin degeri, coin ikona varinca sayaca eklenir.
        if (moneyText != null) moneyText.text = FormatUtility.FormatNumber(Mathf.Max(0, currentMoney - flyingMoney));
    }

    /// <summary>
    /// Para eklenmeden hemen once cagrilir; coinleri kaynaktan coin ikonuna ucurur.
    /// </summary>
    public void PlayMoneyGain(Vector3 worldSource, int amount)
    {
        if (coinFlyEffect != null && coinFlyEffect.Play(worldSource, amount, coinIcon, OnCoinArrived))
            flyingMoney += amount;
    }

    private void OnCoinArrived(int coinValue)
    {
        flyingMoney = Mathf.Max(0, flyingMoney - coinValue);
        if (GameManager.Instance != null) UpdateMoneyDisplay(GameManager.Instance.PlayerMoney);
    }

    public void UpdateUpgradeUI(
        int currentIncome, int nextIncome, int incomeLevel, int maxIncomeLevel, int incomeUpgradeCost,
        float currentHarvestDuration, float nextDuration, int speedLevel, int maxSpeedLevel, int speedUpgradeCost,
        int activeTrees, int maxTrees, int treePurchaseCost, bool treeMaxed)
    {
        if (fruitIncomeText != null)
        {
            fruitIncomeText.text = incomeLevel >= maxIncomeLevel
                ? $"{FormatUtility.FormatNumber(currentIncome)} <color=#f1c40f>(MAX)</color>"
                : $"{FormatUtility.FormatNumber(currentIncome)}-><color=#2ecc71>{FormatUtility.FormatNumber(nextIncome)}</color>";
        }

        if (incomeLevelText != null)
            incomeLevelText.text = incomeLevel >= maxIncomeLevel ? "Lv MAX" : $"Lv {incomeLevel}/{maxIncomeLevel}";

        if (incomeCostText != null)
            incomeCostText.text = incomeLevel >= maxIncomeLevel ? "MAX" : FormatUtility.FormatNumber(incomeUpgradeCost);

        // nextDuration alt sinirda kirpilir; daha fazla azalmiyorsa sinira ulasilmistir.
        bool speedMaxed = speedLevel >= maxSpeedLevel || nextDuration >= currentHarvestDuration;

        if (harvestDurationText != null)
        {
            harvestDurationText.text = speedMaxed
                ? $"{currentHarvestDuration:F1}s <color=#f1c40f>(MAX)</color>"
                : $"{currentHarvestDuration:F1}s-><color=#2ecc71>{nextDuration:F1}s</color>";
        }

        if (speedLevelText != null)
            speedLevelText.text = speedMaxed ? "Lv MAX" : $"Lv {speedLevel}/{maxSpeedLevel}";

        if (speedCostText != null)
            speedCostText.text = speedMaxed ? "MAX" : FormatUtility.FormatNumber(speedUpgradeCost);

        if (buyTreeCostText != null)
            buyTreeCostText.text = treeMaxed ? "MAX" : FormatUtility.FormatNumber(treePurchaseCost);

        if (treeLevelText != null)
            treeLevelText.text = $"{activeTrees}/{maxTrees}";
    }

    public void UpdateUnlockUI(FruitData fruit, int remainingCost, float fillAmount)
    {
        if (fruit == null) return;

        var ui = unlockZoneUIs.Find(x => x.fruit == fruit);
        if (ui == null) return;

        if (ui.costText != null) ui.costText.text = FormatUtility.FormatNumber(remainingCost);

        if (ui.paymentSlider != null)
        {
            ui.paymentSlider.minValue = 0f;
            ui.paymentSlider.maxValue = 1f;
            ui.paymentSlider.value = fillAmount;
        }
    }

    public void SetActiveHarvestZone(HarvestZone zone) => activeHarvestZone = zone;

    public void TriggerActiveIncomeUpgrade()
    {
        if (UpgradeManager.Instance != null) UpgradeManager.Instance.UpgradeIncome();
    }

    public void TriggerActiveSpeedUpgrade()
    {
        if (UpgradeManager.Instance != null) UpgradeManager.Instance.UpgradeHarvestSpeed();
    }

    public void TriggerActiveAddNewTree()
    {
        if (UpgradeManager.Instance != null) UpgradeManager.Instance.AddNewTree();
    }

    public void UpdateSpeedBoostSlider(float remainingTime, float duration) =>
        UpdateBoostTimer(speedBoostSlider, speedBoostTimerText, remainingTime, duration);

    public void UpdateIncomeBoostSlider(float remainingTime, float duration) =>
        UpdateBoostTimer(incomeBoostSlider, incomeBoostTimerText, remainingTime, duration);

    public void UpdateAdBoostSlider(float remainingTime, float duration, string label = "") =>
        UpdateBoostTimer(adBoostSlider, adBoostTimerText, remainingTime, duration, label);

    private static void UpdateBoostTimer(
        Slider slider, TextMeshProUGUI timerText, float remainingTime, float duration, string label = "")
    {
        bool active = remainingTime > 0f;

        if (slider != null)
        {
            slider.gameObject.SetActive(active);
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = duration > 0f ? Mathf.Clamp01(remainingTime / duration) : 0f;
        }

        if (timerText != null)
        {
            timerText.gameObject.SetActive(active);

            string seconds = active ? FormatUtility.FormatSeconds(remainingTime) : "";
            timerText.text = active && !string.IsNullOrWhiteSpace(label) ? $"{label} {seconds}".Trim() : seconds;
        }
    }
}
