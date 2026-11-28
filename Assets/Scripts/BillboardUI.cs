using UnityEngine;

public class BillboardUI : MonoBehaviour
{
    private Transform targetTransform;
    private Transform cameraTransform;

    private void Awake() => targetTransform = transform;

    private void LateUpdate() => MainCode();

    public void MainCode()
    {
        if (cameraTransform == null)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null) return;
            cameraTransform = mainCamera.transform;
        }

        if (targetTransform == null) targetTransform = transform;
        targetTransform.rotation = cameraTransform.rotation;
    }
}
