using System.Collections.Generic;
using UnityEngine;

public class Customer : MonoBehaviour
{
    [SerializeField] private int minFruitTypes = 1;
    [SerializeField] private int maxFruitTypes = 3;
    [SerializeField] private int minQuantity = 1;
    [SerializeField] private int maxQuantity = 5;
    [SerializeField] private Canvas overheadCanvas;
    [SerializeField] private GameObject fruitPanelPrefab;

    private RectTransform uiParentContainer;
    private List<FruitOrder> activeOrders = new List<FruitOrder>();
    private Dictionary<FruitData, FruitUIElement> fruitUIElements = new Dictionary<FruitData, FruitUIElement>();
    private int totalOrderPrice;

    public bool IsOrderSatisfied
    {
        get
        {
            if (activeOrders.Count == 0) return false;
            foreach (var o in activeOrders)
            {
                if (o.Amount > 0) return false;
            }
            return true;
        }
    }

    public IReadOnlyList<FruitOrder> ActiveOrders => activeOrders;

    private void Awake()
    {
        if (overheadCanvas != null)
            uiParentContainer = overheadCanvas.GetComponent<RectTransform>();
    }

    private void Start()
    {
        if (overheadCanvas != null)
            overheadCanvas.gameObject.SetActive(false);
    }

    public void GenerateRandomOrder()
    {
        activeOrders.Clear();
        totalOrderPrice = 0;
        // GetActiveFruits her cagrida yeni liste dondurur, dogrudan karistirilabilir.
        List<FruitData> shuffled = GameManager.Instance != null
            ? GameManager.Instance.GetActiveFruits()
            : new List<FruitData>();

        // Bos siparis hic tamamlanamaz ve kuyrugu kilitler: meyve varsa en az bir tur iste.
        int leastTypes = Mathf.Min(1, shuffled.Count);
        int maxTypes = Mathf.Clamp(maxFruitTypes, leastTypes, shuffled.Count);
        int minTypes = Mathf.Clamp(minFruitTypes, leastTypes, maxTypes);
        int typesToRequest = Random.Range(minTypes, maxTypes + 1);

        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        for (int i = 0; i < typesToRequest; i++)
        {
            FruitData fruit = shuffled[i];
            int qty = Mathf.Max(1, Random.Range(minQuantity, maxQuantity + 1));
            activeOrders.Add(new FruitOrder { Fruit = fruit, Amount = qty });
            totalOrderPrice += fruit.BasePrice * qty;
        }

        SetupRequestUI();
    }

    private void SetupRequestUI()
    {
        foreach (var ui in fruitUIElements.Values)
        {
            if (ui != null) Destroy(ui.gameObject);
        }
        fruitUIElements.Clear();

        if (overheadCanvas == null) return;
        overheadCanvas.gameObject.SetActive(activeOrders.Count > 0);
        if (activeOrders.Count == 0) return;

        foreach (var o in activeOrders)
        {
            if (fruitPanelPrefab == null || uiParentContainer == null) continue;

            GameObject panelInstance = Instantiate(fruitPanelPrefab, uiParentContainer, false);
            if (panelInstance != null)
            {
                FruitUIElement uiElement = panelInstance.GetComponent<FruitUIElement>();
                if (uiElement != null) fruitUIElements[o.Fruit] = uiElement;
                else Destroy(panelInstance);
            }
        }

        UpdateRequestUI();
    }

    public void UpdateRequestUI()
    {
        if (IsOrderSatisfied)
        {
            SetCanvasActive(false);
            return;
        }

        foreach (var o in activeOrders)
        {
            if (!fruitUIElements.TryGetValue(o.Fruit, out FruitUIElement uiElement) || uiElement == null) continue;

            if (o.Amount <= 0)
                uiElement.gameObject.SetActive(false);
            else
            {
                uiElement.gameObject.SetActive(true);
                uiElement.Setup(o.Fruit.FruitIcon, o.Amount);
            }
        }
    }

    public bool DeliverFruit(FruitData fruit, int amount)
    {
        if (fruit == null || amount <= 0) return false;

        FruitOrder matchingOrder = activeOrders.Find(o => o.Fruit == fruit);
        if (matchingOrder == null || matchingOrder.Amount <= 0) return false;

        int accepted = Mathf.Min(amount, matchingOrder.Amount);
        matchingOrder.Amount -= accepted;

        UpdateRequestUI();

        if (IsOrderSatisfied)
            OnOrderCompleted();

        return true;
    }

    private void OnOrderCompleted()
    {
        // IncomeMultiplier aktifse (ornek: 2x reklam boostu) geliri carparak ekle
        float multiplier = GameManager.Instance != null ? GameManager.Instance.IncomeMultiplier : 1f;
        int finalPrice = Mathf.RoundToInt(totalOrderPrice * multiplier);

        if (GameManager.Instance != null) GameManager.Instance.AddMoney(finalPrice, transform.position + Vector3.up);
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.cashPayment);
        if (CustomerQueueManager.Instance != null)
            CustomerQueueManager.Instance.OnCustomerServed(GetComponent<CustomerController>());
    }

    public void SetCanvasActive(bool active)
    {
        if (overheadCanvas != null) overheadCanvas.gameObject.SetActive(active);
    }
}

public class FruitOrder
{
    public FruitData Fruit;
    public int Amount;
}
