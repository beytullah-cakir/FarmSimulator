using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [SerializeField] private float autoSaveInterval = 30f; // Her 30 saniyede bir otomatik kayit

    private const string SAVE_FILE_NAME = "savegame.json";
    private const float MIN_SAVE_INTERVAL = 1f; // Para her tikte degisirken diske surekli yazma

    private bool savePending;
    private bool isLoading;
    private bool isReady; // Kayit okunmadan yazilirsa eski ilerleme ezilir
    private float nextPendingSaveTime;
    private GameManager subscribedGameManager;

    // Acilan bolgeler sahneden silinir; durumlari sonraki kayitlarda kaybolmasin.
    private readonly Dictionary<string, UnlockZoneSaveData> unlockZoneStates = new Dictionary<string, UnlockZoneSaveData>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject); // Sahne gecislerinde yok edilmez
    }

    private void Start()
    {
        if (HasSave()) LoadGame();
        isReady = true;

        if (autoSaveInterval > 0f)
            StartCoroutine(AutoSaveRoutine());

        // Para her degistiginde kaydet
        BindGameManager();
    }

    private void OnDestroy()
    {
        if (subscribedGameManager != null)
            subscribedGameManager.OnMoneyChanged -= OnMoneyChangedSave;
        if (Instance == this) Instance = null;
    }

    private void BindGameManager()
    {
        if (subscribedGameManager == GameManager.Instance) return;
        if (subscribedGameManager != null)
            subscribedGameManager.OnMoneyChanged -= OnMoneyChangedSave;
        subscribedGameManager = GameManager.Instance;
        if (subscribedGameManager != null)
            subscribedGameManager.OnMoneyChanged += OnMoneyChangedSave;
    }

    private void LateUpdate()
    {
        BindGameManager();
        // Para bildirimi satin alinan nesne/guncelleme uygulanmadan gelir.
        // Ayni karedeki islemleri tamamlandiktan sonra tek kayitta topla.
        if (savePending && Time.unscaledTime >= nextPendingSaveTime) SaveGame();
    }

    private void OnMoneyChangedSave(int newAmount)
    {
        if (!isLoading) savePending = true;
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        // Mobilde arka plana geçince kaydet
        if (pauseStatus)
        {
            SaveGame();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // Odak kaybedilince kaydet (masaüstü çıkış, alt+tab vb.)
        if (!hasFocus)
        {
            SaveGame();
        }
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }

    public void SaveGame()
    {
        if (Instance != this || !isReady || isLoading || GameManager.Instance == null) return;
        savePending = false;
        nextPendingSaveTime = Time.unscaledTime + MIN_SAVE_INTERVAL;

        try
        {
            SaveData data = CollectSaveData();
            data.saveDate = System.DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");

            string json = JsonUtility.ToJson(data, true);
            string path = GetSavePath();

            File.WriteAllText(path, json);
            Debug.Log($"[SaveManager] Oyun kaydedildi: {path} ({data.saveDate})");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveManager] Kayit hatasi: {e.Message}");
        }
    }

    public void LoadGame()
    {
        string path = GetSavePath();
        if (!File.Exists(path)) return;

        try
        {
            isLoading = true;
            string json = File.ReadAllText(path);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data != null) ApplySaveData(data);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveManager] Load error: {e.Message}");
            BackUpUnreadableSave(path);
        }
        finally
        {
            isLoading = false;
        }
    }

    // Okunamayan kayit bir sonraki otomatik kayitta ezilmesin.
    private static void BackUpUnreadableSave(string path)
    {
        try
        {
            File.Copy(path, path + ".corrupt", true);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SaveManager] Yedekleme hatasi: {e.Message}");
        }
    }

    public void DeleteSave()
    {
        string path = GetSavePath();
        if (File.Exists(path)) File.Delete(path);
        unlockZoneStates.Clear();
    }

    public bool HasSave() => File.Exists(GetSavePath());

    private SaveData CollectSaveData()
    {
        SaveData data = new SaveData();

        if (GameManager.Instance != null)
        {
            data.playerMoney = GameManager.Instance.PlayerMoney;

            List<FruitData> allFruits = GameManager.Instance.GetAllFruits();
            List<bool> activeStates = GameManager.Instance.GetFruitActiveStates();

            for (int i = 0; i < allFruits.Count; i++)
            {
                data.fruitStates.Add(new FruitSaveData
                {
                    fruitName = allFruits[i].FruitName,
                    isActive = activeStates[i],
                    basePrice = allFruits[i].BasePrice,
                    regrowthDuration = allFruits[i].RegrowthDuration
                });
            }
        }

        MonoBehaviour[] allBehaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include);
        foreach (MonoBehaviour mb in allBehaviours)
        {
            if (mb is ISaveable saveable)
            {
                object state = saveable.CaptureState();

                if (state is UnlockZoneSaveData unlockData)
                    unlockZoneStates[unlockData.saveID] = unlockData;
            }
        }
        data.unlockZones.AddRange(unlockZoneStates.Values);

        // Save UpgradeManager
        if (UpgradeManager.Instance != null)
        {
            foreach (var entry in UpgradeManager.Instance.GetAllEntries())
            {
                if (entry == null || entry.harvestZone == null) continue;

                int activeCount = 0;
                foreach (var tree in entry.harvestZone.TargetTrees)
                {
                    if (tree != null && tree.gameObject.activeSelf) activeCount++;
                }

                data.upgradeEntries.Add(new UpgradeEntrySaveData
                {
                    entryName = entry.entryName,
                    incomeLevel = entry.incomeLevel,
                    speedLevel = entry.speedLevel,
                    incomeUpgradeCost = entry.incomeUpgradeCost,
                    speedUpgradeCost = entry.speedUpgradeCost,
                    treePurchaseCost = entry.treePurchaseCost,
                    activeTreeCount = activeCount
                });
            }
        }

        return data;
    }

    private void ApplySaveData(SaveData data)
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetMoney(data.playerMoney);

            foreach (FruitSaveData fruitSave in data.fruitStates)
            {
                FruitData fruit = GameManager.Instance.FindFruitByName(fruitSave.fruitName);
                if (fruit != null)
                {
                    GameManager.Instance.SetFruitActive(fruit, fruitSave.isActive);
                    fruit.SetBasePrice(fruitSave.basePrice);
                    fruit.SetRegrowthDuration(fruitSave.regrowthDuration);
                }
            }
        }

        unlockZoneStates.Clear();
        foreach (UnlockZoneSaveData unlockData in data.unlockZones)
        {
            if (unlockData != null && !string.IsNullOrEmpty(unlockData.saveID))
                unlockZoneStates[unlockData.saveID] = unlockData;
        }

        MonoBehaviour[] allBehaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include);
        foreach (MonoBehaviour mb in allBehaviours)
        {
            if (mb is ISaveable saveable &&
                unlockZoneStates.TryGetValue(saveable.SaveID, out UnlockZoneSaveData unlockMatch))
                saveable.RestoreState(unlockMatch);
        }

        // Inspector'da tanimsiz bolgelerin girdisi ilk giriste olusur; geri yukleme icin simdiden olustur.
        if (UpgradeManager.Instance != null)
        {
            foreach (HarvestZone zone in FindObjectsByType<HarvestZone>(FindObjectsInactive.Include))
                UpgradeManager.Instance.FindEntryByZone(zone);
        }

        // Restore UpgradeManager
        if (UpgradeManager.Instance != null && data.upgradeEntries != null)
        {
            var entries = UpgradeManager.Instance.GetAllEntries();
            foreach (var savedEntry in data.upgradeEntries)
            {
                var entry = entries.Find(e => e.harvestZone != null && e.entryName == savedEntry.entryName);
                if (entry == null) continue;

                entry.incomeLevel = savedEntry.incomeLevel;
                entry.speedLevel = savedEntry.speedLevel;
                entry.incomeUpgradeCost = savedEntry.incomeUpgradeCost;
                entry.speedUpgradeCost = savedEntry.speedUpgradeCost;
                entry.treePurchaseCost = savedEntry.treePurchaseCost;

                entry.harvestZone.RestoreActiveTreeCount(savedEntry.activeTreeCount);

                if (entry.harvestZone.TargetTrees.Count > 0 && entry.harvestZone.TargetTrees[0] != null)
                {
                    FruitData fruit = entry.harvestZone.TargetTrees[0].FruitData;
                    if (fruit != null)
                    {
                        foreach (Prop tree in entry.harvestZone.TargetTrees)
                        {
                            if (tree != null) tree.SetRegrowthDuration(fruit.RegrowthDuration);
                        }
                    }
                }
            }
        }
    }

    private IEnumerator AutoSaveRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(autoSaveInterval);
            SaveGame();
        }
    }

    private string GetSavePath() => Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
}
