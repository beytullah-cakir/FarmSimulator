using UnityEngine;

[CreateAssetMenu(fileName = "NewFruitData", menuName = "Farm Simulator/Fruit Data")]
public class FruitData : ScriptableObject
{
    [SerializeField] private string fruitName;
    [SerializeField] private int basePrice = 10;
    [SerializeField] private GameObject fruitPrefab;
    [SerializeField] private Sprite fruitIcon;
    [SerializeField] private float regrowthDuration = 10f;

    public string FruitName => fruitName;
    public int BasePrice => runtimeBasePrice;
    public GameObject FruitPrefab => fruitPrefab;
    public Sprite FruitIcon => fruitIcon;
    public float RegrowthDuration => runtimeRegrowthDuration;

    // Oyun icindeki yukseltmeler asset dosyasina yazilmasin diye ayri tutulur.
    [System.NonSerialized] private int runtimeBasePrice;
    [System.NonSerialized] private float runtimeRegrowthDuration;

    private void OnEnable() => ResetRuntimeValues();

#if UNITY_EDITOR
    private void OnValidate() => ResetRuntimeValues();
#endif

    /// <summary>Calisma zamani degerlerini asset'teki baslangic degerlerine dondurur.</summary>
    public void ResetRuntimeValues()
    {
        runtimeBasePrice = basePrice;
        runtimeRegrowthDuration = regrowthDuration;
    }

    public void SetBasePrice(int price) => runtimeBasePrice = price;
    public void SetRegrowthDuration(float duration) => runtimeRegrowthDuration = duration;
}
