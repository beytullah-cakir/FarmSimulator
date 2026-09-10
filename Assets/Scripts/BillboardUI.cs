using UnityEngine;

public class BillboardUI : MonoBehaviour
{
    private Transform targetTransform;

    private void Awake() => targetTransform = transform;

    private void LateUpdate() => MainCode();

    public void MainCode()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null) return;

        if (targetTransform == null) targetTransform = transform;
        targetTransform.rotation = mainCamera.transform.rotation;
    }
}
