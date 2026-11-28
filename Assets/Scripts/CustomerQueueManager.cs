using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CustomerQueueManager : MonoBehaviour
{
    public static CustomerQueueManager Instance { get; private set; }

    [SerializeField] private List<GameObject> customerPrefabs = new List<GameObject>();
    [SerializeField] private int initialPoolSize = 6;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Transform exitPoint;
    [SerializeField] private float minSpawnTime = 6f;
    [SerializeField] private float maxSpawnTime = 12f;
    [SerializeField] private Transform firstQueueSpot;
    [SerializeField] private int maxQueueCapacity = 5;
    [SerializeField] private float distanceBetweenSpots = 1.3f;
    [SerializeField] private StandInventory standInventory;
    public float purchaseCheckInterval = 0.2f;

    private List<GameObject> customerPool = new List<GameObject>();
    private List<CustomerController> activeQueue = new List<CustomerController>();

    private void Awake() => Instance = this;

    private void Start()
    {
        customerPrefabs.RemoveAll(prefab => prefab == null);
        if (customerPrefabs.Count == 0 || spawnPoint == null || exitPoint == null ||
            firstQueueSpot == null || standInventory == null)
        {
            Debug.LogError("[CustomerQueueManager] Eksik referans var, musteri sistemi baslatilmadi.", this);
            return;
        }

        InitializeObjectPool();
        StartCoroutine(SpawnCustomerRoutine());
        StartCoroutine(PurchaseTickRoutine());
    }

    private void InitializeObjectPool()
    {
        for (int i = 0; i < initialPoolSize; i++)
            CreatePoolCustomer();
    }

    private GameObject CreatePoolCustomer()
    {
        GameObject npc = Instantiate(customerPrefabs[Random.Range(0, customerPrefabs.Count)]);
        npc.SetActive(false);
        npc.transform.SetParent(transform);
        customerPool.Add(npc);
        return npc;
    }

    private IEnumerator SpawnCustomerRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minSpawnTime, maxSpawnTime));

            if (activeQueue.Count < maxQueueCapacity)
                SpawnCustomerFromPool();
        }
    }

    private void SpawnCustomerFromPool()
    {
        GameObject npc = GetDeactivePoolCustomer();

        npc.transform.position = spawnPoint.position;
        npc.transform.rotation = Quaternion.identity;
        npc.SetActive(true);

        CustomerController controller = npc.GetComponent<CustomerController>();
        controller.ResetCustomer();

        activeQueue.Add(controller);
        int targetIndex = activeQueue.Count - 1;
        SendCustomerToQueuePosition(controller, targetIndex);
    }

    private GameObject GetDeactivePoolCustomer()
    {
        foreach (var obj in customerPool)
        {
            if (obj != null && !obj.activeSelf) return obj;
        }

        return CreatePoolCustomer();
    }

    private Vector3 CalculateQueuePosition(int queueIndex) =>
        firstQueueSpot.position - (firstQueueSpot.forward * distanceBetweenSpots * queueIndex);

    private void SendCustomerToQueuePosition(CustomerController controller, int queueIndex)
    {
        Vector3 targetPos = CalculateQueuePosition(queueIndex);

        controller.WalkTo(targetPos, CustomerController.CustomerState.WalkingToQueue, () =>
        {
            if (queueIndex == 0)
            {
                controller.WalkTo(transform.position, CustomerController.CustomerState.AtRegister);
                controller.ShowRequestUI();
            }
            else
            {
                controller.WalkTo(transform.position, CustomerController.CustomerState.WaitingInQueue);
                controller.HideRequestUI();
            }
        });
    }

    public void OnCustomerServed(CustomerController servedCustomer)
    {
        if (!activeQueue.Remove(servedCustomer)) return;

        servedCustomer.WalkTo(exitPoint.position, CustomerController.CustomerState.Leaving, () =>
        {
            servedCustomer.transform.SetParent(transform);
        });

        ShiftQueueForward();
    }

    private void ShiftQueueForward()
    {
        for (int i = 0; i < activeQueue.Count; i++)
        {
            if (activeQueue[i] != null)
                SendCustomerToQueuePosition(activeQueue[i], i);
        }
    }

    private IEnumerator PurchaseTickRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(purchaseCheckInterval);

            if (activeQueue.Count == 0) continue;

            if (standInventory.PlaceZone != null && standInventory.PlaceZone.IsPlayerPlacing)
                continue;

            CustomerController activeController = activeQueue[0];
            if (activeController == null || activeController.GetCurrentState() != CustomerController.CustomerState.AtRegister)
                continue;

            Customer currentCustomer = activeController.GetCustomerData();
            IReadOnlyList<FruitOrder> orders = currentCustomer.ActiveOrders;

            for (int i = 0; i < orders.Count; i++)
            {
                FruitData requestedFruit = orders[i].Fruit;
                if (orders[i].Amount <= 0) continue;

                // RemoveFruit stand'da urun yoksa false doner.
                if (!standInventory.RemoveFruit(requestedFruit, 1)) continue;

                currentCustomer.DeliverFruit(requestedFruit, 1);

                if (requestedFruit.FruitPrefab != null)
                {
                    Vector3 spawnPos = standInventory.transform.position + Vector3.up * 1f;
                    GameObject visualObj = Instantiate(requestedFruit.FruitPrefab, spawnPos, Quaternion.identity);
                    StartCoroutine(AnimateFruitToCustomerVisual(visualObj, currentCustomer));
                }
            }
        }
    }

    private IEnumerator AnimateFruitToCustomerVisual(GameObject fruitObj, Customer customer)
    {
        Vector3 startPos = fruitObj.transform.position;
        Quaternion startRot = Random.rotation;
        float flightDuration = 0.5f;
        float arcHeight = 2.0f;
        float elapsed = 0f;

        while (elapsed < flightDuration && fruitObj != null && customer != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flightDuration);

            Vector3 targetPos = customer.transform.position + Vector3.up * 1f;
            Vector3 currentPos = Vector3.Lerp(startPos, targetPos, t);
            currentPos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

            fruitObj.transform.position = currentPos;
            fruitObj.transform.rotation = startRot * Quaternion.Euler(t * 360f, t * 720f, 0f);

            yield return null;
        }

        if (fruitObj != null) Destroy(fruitObj);
    }
}
