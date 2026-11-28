using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Diger script'lerin Awake'i meyve degerlerini okumadan once calismali.
[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [System.Serializable]
    public class FruitActivationSetting
    {
        public FruitData fruit;
        public bool isActive = true;
    }

    [SerializeField] private List<FruitActivationSetting> fruitSettings = new();
    [SerializeField] private Slider incomeBoostSlider;
    [SerializeField] private TextMeshProUGUI incomeBoostTimerText;

    private int playerMoney = 0;

    public int PlayerMoney => playerMoney;

    // ─── Gelir carpani ────────────────────────────────────────────────────────
    public float IncomeMultiplier { get; private set; } = 1f;
    private Coroutine incomeBoostRoutine;
    // ─────────────────────────────────────────────────────────────────────────

    public event System.Action<int> OnMoneyChanged;

    // ─── Durdurma (Pause) Sistemi ─────────────────────────────────────────────
    public bool IsPaused { get; private set; } = false;

    /// <summary>
    /// Oyunu durdurur veya devam ettirir. Buton onClick olayina baglanabilir.
    /// </summary>
    public void TogglePauseGame()
    {
        SetPauseState(!IsPaused);
    }

    /// <summary>
    /// Oyunu durdurur (Time.timeScale = 0).
    /// </summary>
    public void PauseGame()
    {
        SetPauseState(true);
    }

    /// <summary>
    /// Oyunu devam ettirir (Time.timeScale = 1).
    /// </summary>
    public void ResumeGame()
    {
        SetPauseState(false);
    }

    public void SetPauseState(bool pause)
    {
        IsPaused = pause;
        Time.timeScale = pause ? 0f : 1f;
        Debug.Log($"[GameManager] Oyun {(pause ? "durduruldu" : "devam ettiriliyor")}.");
    }
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        Instance = this;

        // Domain reload kapaliyken onceki oyunun yukseltmeleri bellekte kalir.
        foreach (var setting in fruitSettings)
        {
            if (setting != null && setting.fruit != null) setting.fruit.ResetRuntimeValues();
        }
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        if (IsPaused) Time.timeScale = 1f;
    }

    private void Start()
    {
        if (incomeBoostSlider != null) incomeBoostSlider.gameObject.SetActive(false);
        if (incomeBoostTimerText != null) incomeBoostTimerText.gameObject.SetActive(false);
    }

    public void AddMoney(int amount)
    {
        if (amount <= 0) return;
        playerMoney = (int)System.Math.Min((long)playerMoney + amount, int.MaxValue);
        OnMoneyChanged?.Invoke(playerMoney);
    }

    /// <summary>
    /// Parayi ekler ve kazanildigi noktadan UI'a ucan coinlerle gosterir.
    /// </summary>
    public void AddMoney(int amount, Vector3 worldSource)
    {
        int gained = Mathf.Min(amount, int.MaxValue - playerMoney);

        // Once efekt: sayac, coinler varana kadar eski degerde kalir.
        if (gained > 0 && UIManager.Instance != null) UIManager.Instance.PlayMoneyGain(worldSource, gained);

        AddMoney(amount);
    }

    public bool RemoveMoney(int amount)
    {
        if (amount <= 0) return false;
        if (playerMoney < amount) return false;

        playerMoney -= amount;
        OnMoneyChanged?.Invoke(playerMoney);
        return true;
    }

    public void SetMoney(int amount)
    {
        playerMoney = Mathf.Max(0, amount);
        OnMoneyChanged?.Invoke(playerMoney);
    }

    /// <summary>
    /// Gelir carpanini gecici olarak uygular.
    /// Aktif carpan varsa sure sifirlanarak yeniden baslar.
    /// </summary>
    public void ApplyIncomeMultiplier(float multiplier, float duration)
    {
        if (incomeBoostRoutine != null) StopCoroutine(incomeBoostRoutine);
        incomeBoostRoutine = StartCoroutine(IncomeBoostRoutine(multiplier, duration));
    }

    private IEnumerator IncomeBoostRoutine(float multiplier, float duration)
    {
        IncomeMultiplier = multiplier;
        Debug.Log($"[GameManager] Gelir carpani aktif: {multiplier}x ({duration}s)");

        if (incomeBoostSlider != null)
        {
            incomeBoostSlider.gameObject.SetActive(true);
            incomeBoostSlider.minValue = 0f;
            incomeBoostSlider.maxValue = 1f;
        }

        if (incomeBoostTimerText != null) incomeBoostTimerText.gameObject.SetActive(true);

        float remaining = duration;
        while (remaining > 0f)
        {
            remaining -= Time.deltaTime;

            if (incomeBoostSlider != null) incomeBoostSlider.value = Mathf.Clamp01(remaining / duration);
            if (incomeBoostTimerText != null) incomeBoostTimerText.text = FormatUtility.FormatSeconds(remaining);

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateIncomeBoostSlider(remaining, duration);
            }

            yield return null;
        }

        if (incomeBoostSlider != null) incomeBoostSlider.gameObject.SetActive(false);
        if (incomeBoostTimerText != null) incomeBoostTimerText.gameObject.SetActive(false);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateIncomeBoostSlider(0f, duration);
        }

        IncomeMultiplier = 1f;
        incomeBoostRoutine = null;
        Debug.Log("[GameManager] Gelir carpani sona erdi.");
    }

    public List<FruitData> GetActiveFruits()
    {
        List<FruitData> activeFruits = new List<FruitData>();
        foreach (var setting in fruitSettings)
        {
            if (setting != null && setting.isActive && setting.fruit != null)
                activeFruits.Add(setting.fruit);
        }
        return activeFruits;
    }

    public List<FruitData> GetAllFruits()
    {
        List<FruitData> allFruits = new List<FruitData>();
        foreach (var setting in fruitSettings)
        {
            if (setting != null && setting.fruit != null)
                allFruits.Add(setting.fruit);
        }
        return allFruits;
    }

    public List<bool> GetFruitActiveStates()
    {
        List<bool> states = new List<bool>();
        foreach (var setting in fruitSettings)
        {
            if (setting != null && setting.fruit != null)
                states.Add(setting.isActive);
        }
        return states;
    }

    public FruitData FindFruitByName(string fruitName)
    {
        foreach (var setting in fruitSettings)
        {
            if (setting != null && setting.fruit != null && setting.fruit.FruitName == fruitName)
                return setting.fruit;
        }
        return null;
    }

    public void SetFruitActive(FruitData fruit, bool active)
    {
        if (fruit == null) return;
        FruitActivationSetting setting = fruitSettings.Find(s => s != null && s.fruit == fruit);
        if (setting != null) setting.isActive = active;
    }

    public void PlayButtonSound()
    {
        if (AudioManager.Instance != null && AudioManager.Instance.buttonClick != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick);
        }
    }
}
