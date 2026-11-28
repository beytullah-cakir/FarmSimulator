using System.Collections;
using UnityEngine;
using DG.Tweening;
using Unity.Cinemachine;

public class UnlockZone : MonoBehaviour, ISaveable
{
    [SerializeField] private string saveID = "unlock_zone_default";
    [SerializeField] private int requiredMoney = 500;
    [SerializeField] private GameObject objectToDeactivate;
    [SerializeField] private GameObject objectToActivate;
    [SerializeField] private FruitData fruitToUnlock;
    [SerializeField] private GameObject cutsceneCameraObject;
    [SerializeField] private float cameraBlendDuration;
    [SerializeField] private float transferInterval = 0.05f;
    [SerializeField] private int transferAmountPerTick = 5;
    [SerializeField] private Canvas overheadCanvas;
    [SerializeField] private GameObject moneyPrefab;
    [SerializeField] private float moneyArcHeight = 3f;
    [SerializeField] private float growAndShrinkDuration = 1f;

    private const string DEFAULT_SAVE_ID = "unlock_zone_default";

    // Inspector'da kimlik verilmemis bolgeler ayni kaydi paylasmasin diye meyveye gore ayrilir.
    public string SaveID =>
        (string.IsNullOrEmpty(saveID) || saveID == DEFAULT_SAVE_ID) && fruitToUnlock != null
            ? "unlock_zone_" + fruitToUnlock.FruitName
            : saveID;

    private int currentInvestedMoney = 0;
    private float moneyFlightDuration = 0.4f;
    private Coroutine transferCoroutine;
    private PlayerController activePlayer;
    private bool isPlayerInside = false;
    private bool isLoadedAsUnlocked = false;
    private bool isUnlocking;

    private void Awake()
    {
        if (overheadCanvas == null)
            overheadCanvas = GetComponentInChildren<Canvas>(true);
    }

    private void Start()
    {
        if (isLoadedAsUnlocked)
        {
            InstantUnlock();
            return;
        }
        UpdateCostUI();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isUnlocking) return;
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        activePlayer = player;
        isPlayerInside = true;
        UpdateCostUI();
        if (transferCoroutine == null)
            transferCoroutine = StartCoroutine(TransferMoneyRoutine());
    }

    private void OnTriggerExit(Collider other)
    {
        // Gecis tamamlanana kadar girisi kapatilan oyuncuyu sakla.
        if (isUnlocking) return;
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || activePlayer != player) return;

        activePlayer = null;
        isPlayerInside = false;
        if (transferCoroutine != null)
        {
            StopCoroutine(transferCoroutine);
            transferCoroutine = null;
        }
    }

    private IEnumerator TransferMoneyRoutine()
    {
        WaitForSeconds wait = new WaitForSeconds(transferInterval);

        while (isPlayerInside && currentInvestedMoney < requiredMoney)
        {
            int remainingCost = requiredMoney - currentInvestedMoney;
            int transferAmount = Mathf.Min(transferAmountPerTick, remainingCost, GameManager.Instance.PlayerMoney);

            if (transferAmount > 0)
            {
                GameManager.Instance.RemoveMoney(transferAmount);
                currentInvestedMoney += transferAmount;
                UpdateCostUI();

                AudioManager.Instance?.PlaySFX(AudioManager.Instance.transformCoin);

                if (moneyPrefab != null && activePlayer != null)
                    StartCoroutine(SpawnMoneyProjectile(activePlayer.transform.position));
            }

            if (currentInvestedMoney >= requiredMoney)
            {
                UnlockArea();
                yield break;
            }

            yield return wait;
        }

        transferCoroutine = null;
    }

    private IEnumerator SpawnMoneyProjectile(Vector3 spawnWorldPos)
    {
        GameObject moneyObj = Instantiate(moneyPrefab, spawnWorldPos + Vector3.up * 1f, Quaternion.identity);

        Collider col = moneyObj.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        Rigidbody rb = moneyObj.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        Vector3 startPos = moneyObj.transform.position;
        Vector3 targetPos = transform.position + Vector3.up * 1f;
        float elapsed = 0f;

        while (elapsed < moneyFlightDuration)
        {
            if (moneyObj == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / moneyFlightDuration);

            Vector3 pos = Vector3.Lerp(startPos, targetPos, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * moneyArcHeight;

            moneyObj.transform.position = pos;
            moneyObj.transform.rotation = Quaternion.Euler(0f, t * 360f, t * 180f);

            yield return null;
        }

        if (moneyObj != null) Destroy(moneyObj);
    }

    private void UpdateCostUI()
    {
        int remainingCost = Mathf.Max(0, requiredMoney - currentInvestedMoney);
        float fillAmount = requiredMoney > 0 ? (float)currentInvestedMoney / requiredMoney : 1f;

        if (UIManager.Instance != null)
            UIManager.Instance.UpdateUnlockUI(fruitToUnlock, remainingCost, fillAmount);
    }

    private void UnlockArea()
    {
        if (isUnlocking) return;
        isUnlocking = true;
        if (overheadCanvas != null) overheadCanvas.enabled = false;
        GameManager.Instance.SetFruitActive(fruitToUnlock, true);

        Transform targetRoot = objectToActivate.transform;
        Transform targetFocus = targetRoot.childCount > 0 ? targetRoot.GetChild(0) : targetRoot;
        SetCameraTarget(targetFocus);
        activePlayer.SetInputActive(false);
        cutsceneCameraObject.SetActive(true);

        StartCoroutine(AnimateUnlockTransition());

        if (transferCoroutine != null) StopCoroutine(transferCoroutine);
        transferCoroutine = null;

        AudioManager.Instance?.PlaySFX(AudioManager.Instance.unlockArea);
    }

    private IEnumerator AnimateUnlockTransition()
    {
        yield return new WaitForSeconds(cameraBlendDuration);

        foreach (Transform child in objectToDeactivate.transform)
            child.DOScale(Vector3.zero, growAndShrinkDuration).SetEase(Ease.OutCubic).SetLink(child.gameObject);

        yield return new WaitForSeconds(growAndShrinkDuration);
        Destroy(objectToDeactivate);

        objectToActivate.SetActive(true);

        foreach (Transform child in objectToActivate.transform)
            child.DOScale(Vector3.one, growAndShrinkDuration).SetEase(Ease.OutCubic).SetLink(child.gameObject);

        yield return new WaitForSeconds(growAndShrinkDuration);
        cutsceneCameraObject.SetActive(false);

        yield return new WaitForSeconds(cameraBlendDuration);
        if (activePlayer != null) activePlayer.SetInputActive(true);
        Destroy(gameObject);
    }

    private void SetCameraTarget(Transform target)
    {
        CinemachineCamera comp = cutsceneCameraObject.GetComponent<CinemachineCamera>();
        if (comp == null) return;
        comp.Follow = target;
        comp.LookAt = target;
    }

    #region ISaveable

    public object CaptureState()
    {
        return new UnlockZoneSaveData
        {
            saveID = SaveID,
            currentInvestedMoney = this.currentInvestedMoney,
            isUnlocked = isLoadedAsUnlocked || currentInvestedMoney >= requiredMoney
        };
    }

    public void RestoreState(object state)
    {
        if (state is not UnlockZoneSaveData data) return;

        currentInvestedMoney = data.currentInvestedMoney;

        if (data.isUnlocked || currentInvestedMoney >= requiredMoney)
        {
            isLoadedAsUnlocked = true;
            // Start, SaveManager'dan once calismis olabilir; ona guvenmeden ac.
            InstantUnlock();
        }
        else
            UpdateCostUI();
    }

    private void InstantUnlock()
    {
        if (overheadCanvas != null) overheadCanvas.enabled = false;
        if (fruitToUnlock != null) GameManager.Instance.SetFruitActive(fruitToUnlock, true);
        if (objectToDeactivate != null) Destroy(objectToDeactivate);
        if (objectToActivate != null)
        {
            objectToActivate.SetActive(true);

            // Sahnede 0 olcekle bekleyen cocuklari acilis animasyonunun bitis haline getir.
            foreach (Transform child in objectToActivate.transform)
                child.localScale = Vector3.one;
        }
        Destroy(gameObject);
    }

    #endregion
}
