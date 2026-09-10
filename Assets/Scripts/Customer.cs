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
        List<FruitData> activeFruits = GameManager.Instance.GetActiveFruits();
        int maxTypes = Mathf.Clamp(maxFruitTypes, 0, activeFruits.Count);
        int minTypes = Mathf.Clamp(minFruitTypes, 0, maxTypes);
        int typesToRequest = Random.Range(minTypes, maxTypes + 1);

        List<FruitData> shuffled = new List<FruitData>(activeFruits);
        for (int i = shuffled.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        for (int i = 0; i < typesToRequest; i++)
        {
            FruitData fruit = shuffled[i];
            int qty = Random.Range(minQuantity, maxQuantity + 1);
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
                fruitUIElements[o.Fruit] = uiElement;
            }
        }

        UpdateRequestUI();
    }

    public void UpdateRequestUI()
    {
        if (IsOrderSatisfied)
        {
            overheadCanvas.gameObject.SetActive(false);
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

        GameManager.Instance.AddMoney(finalPrice);
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.cashPayment);
        CustomerQueueManager.Instance.OnCustomerServed(GetComponent<CustomerController>());
    }

    public void SetCanvasActive(bool active)
    {
        if (overheadCanvas != null) overheadCanvas.gameObject.SetActive(active);
    }

    public Dictionary<FruitData, int> GetOrder()
    {
        Dictionary<FruitData, int> dict = new Dictionary<FruitData, int>();
        foreach (var o in activeOrders)
        {
            if (o.Fruit != null) dict[o.Fruit] = o.Amount;
        }
        return dict;
    }
}

public class FruitOrder
{
    public FruitData Fruit;
    public int Amount;
}
