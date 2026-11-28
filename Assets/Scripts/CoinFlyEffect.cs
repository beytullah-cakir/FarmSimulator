using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Kazanilan parayi dunyadaki kaynaktan UI'daki coin ikonuna sirayla ucan coinlerle gosterir.
/// Yalnizca gorseldir; para GameManager'da aninda eklenir.
/// </summary>
public class CoinFlyEffect : MonoBehaviour
{
    [SerializeField] private int minCoins = 3;
    [SerializeField] private int maxCoins = 8;
    [SerializeField] private int moneyPerCoin = 5;
    [SerializeField] private float coinSize = 60f;
    [SerializeField] private float scatterRadius = 70f;
    [SerializeField] private float popDuration = 0.25f;
    [SerializeField] private float flyDuration = 0.55f;
    [SerializeField] private float delayBetweenCoins = 0.08f;

    private readonly Stack<Image> pool = new Stack<Image>();

    /// <summary>
    /// Coinleri baslatir. Her coin hedefe varinca payina dusen miktar onCoinArrived ile bildirilir;
    /// paylarin toplami amount'a esittir. Efekt gosterilemezse false doner ve hicbir sey bildirilmez.
    /// </summary>
    public bool Play(Vector3 worldSource, int amount, Image targetIcon, Action<int> onCoinArrived)
    {
        Camera worldCamera = Camera.main;
        if (amount <= 0 || targetIcon == null || !targetIcon.isActiveAndEnabled || worldCamera == null) return false;

        Vector3 screenPoint = worldCamera.WorldToScreenPoint(worldSource);
        if (screenPoint.z <= 0f) return false; // Kaynak kameranin arkasinda

        Canvas canvas = targetIcon.canvas.rootCanvas;
        RectTransform canvasRect = (RectTransform)canvas.transform;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, screenPoint, uiCamera, out Vector3 start))
            return false;

        RectTransform target = targetIcon.rectTransform;
        Vector3 end = target.TransformPoint(target.rect.center);

        int count = Mathf.Clamp(Mathf.CeilToInt(amount / (float)Mathf.Max(1, moneyPerCoin)), minCoins, maxCoins);
        count = Mathf.Clamp(count, 1, amount);
        int share = amount / count;

        for (int i = 0; i < count; i++)
        {
            int coinValue = i == count - 1 ? amount - share * (count - 1) : share;
            Vector3 scatter = canvasRect.TransformVector(UnityEngine.Random.insideUnitCircle * scatterRadius);
            FlyCoin(GetCoin(canvasRect, targetIcon.sprite), start, start + scatter, end, i * delayBetweenCoins,
                target, coinValue, onCoinArrived);
        }

        return true;
    }

    private void FlyCoin(Image coin, Vector3 start, Vector3 scattered, Vector3 end, float delay,
        RectTransform target, int coinValue, Action<int> onCoinArrived)
    {
        Transform coinTransform = coin.transform;
        coinTransform.position = start;
        coinTransform.localScale = Vector3.zero;

        // X ve Y farkli egriyle ilerler, boylece coin duz cizgi yerine kavis cizer.
        // Oyun duraklatilsa da (timeScale 0) coinler havada kalmasin: SetUpdate(true).
        DOTween.Sequence()
            .AppendInterval(delay)
            .Append(coinTransform.DOScale(1f, popDuration).SetEase(Ease.OutBack))
            .Join(coinTransform.DOMove(scattered, popDuration).SetEase(Ease.OutQuad))
            .Append(coinTransform.DOMoveX(end.x, flyDuration).SetEase(Ease.InQuad))
            .Join(coinTransform.DOMoveY(end.y, flyDuration).SetEase(Ease.InOutSine))
            .Join(coinTransform.DOScale(0.7f, flyDuration).SetEase(Ease.InQuad))
            .SetUpdate(true)
            .SetLink(coin.gameObject)
            .OnComplete(() =>
            {
                coin.gameObject.SetActive(false);
                pool.Push(coin);
                PunchTarget(target);
                onCoinArrived?.Invoke(coinValue);
            });
    }

    private static void PunchTarget(RectTransform target)
    {
        if (target == null) return;

        target.DOKill(true); // Onceki vurusu bitirip olcegi sifirla, ust uste buyumesin
        target.DOPunchScale(Vector3.one * 0.2f, 0.2f, 6, 0.5f).SetUpdate(true).SetLink(target.gameObject);
    }

    private Image GetCoin(RectTransform parent, Sprite sprite)
    {
        Image coin = null;
        while (pool.Count > 0 && coin == null) coin = pool.Pop();

        if (coin == null)
        {
            coin = new GameObject("FlyingCoin", typeof(RectTransform)).AddComponent<Image>();
            coin.raycastTarget = false; // Butonlari ve joystick'i engellemesin
            coin.preserveAspect = true;
            coin.transform.SetParent(parent, false);
            coin.rectTransform.sizeDelta = Vector2.one * coinSize;
        }

        coin.sprite = sprite;
        coin.transform.SetAsLastSibling();
        coin.gameObject.SetActive(true);
        return coin;
    }
}
