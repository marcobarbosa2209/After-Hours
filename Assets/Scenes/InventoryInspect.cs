using System.Collections;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class InventoryInspect : MonoBehaviour
{
    public Camera inspectCamera;
    public Transform target;
    public Transform itemParent; // Parent object for the item (pivot)
    public float rotateSpeed = 0.5f; // Increased speed for item rotation
    public float zoomSpeed = 0.1f;
    public float minDistance = 0.5f;
    public float maxDistance = 5f;

    private GameObject currentItemInstance;
    private float currentZoom = 2f; // Default to 2 as requested

    void Awake()
    {
        if (inspectCamera == null)
            inspectCamera = GetComponentInChildren<Camera>();

        // Set initial camera position
        if (inspectCamera != null)
        {
            inspectCamera.transform.localPosition = new Vector3(0, 0, -currentZoom);
            inspectCamera.transform.localRotation = Quaternion.identity;
        }
    }

    public void OnDrag(Vector2 delta)
    {
        if (target == null)
        {
            // If target is null, try to use itemParent if available, or return
            if (itemParent != null && itemParent.childCount > 0)
            {
                target = itemParent.GetChild(0);
            }
            else
            {
                Debug.LogWarning("[InventoryInspect] OnDrag: Target is null");
                return;
            }
        }

        Debug.Log($"[InventoryInspect] OnDrag: Delta={delta}");

        float rotX = -delta.x * rotateSpeed;
        float rotY = delta.y * rotateSpeed;

        target.Rotate(Vector3.up, rotX, Space.World);
        target.Rotate(Vector3.right, rotY, Space.World);

        Debug.Log($"[InventoryInspect] Item Rotation: {target.rotation.eulerAngles}");
    }

    public void OnScroll(float scrollDelta)
    {
        if (inspectCamera == null)
            return;

        Debug.Log($"[InventoryInspect] OnScroll: Delta={scrollDelta}");

        currentZoom -= scrollDelta * zoomSpeed;
        currentZoom = Mathf.Clamp(currentZoom, minDistance, maxDistance);

        // Move camera along Z axis
        inspectCamera.transform.localPosition = new Vector3(0, 0, -currentZoom);
    }

    public void SetItem(GameObject prefab)
    {
        // Instantiate the item under itemParent if assigned, otherwise this transform
        Transform parent = itemParent != null ? itemParent : transform;

        Debug.Log(
            $"[InventoryInspect] SetItem called. Prefab: '{prefab?.name}'. Parent: '{parent.name}'. ChildCount: {parent.childCount}"
        );

        // Destroy all existing children of the parent to ensure clean state
        // Iterate backwards to safely remove while iterating
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            Debug.Log($"[InventoryInspect] Destroying existing child: '{child.name}'");
            DestroyImmediate(child.gameObject);
        }

        Debug.Log(
            $"[InventoryInspect] After cleanup. Parent: '{parent.name}'. ChildCount: {parent.childCount}"
        );

        // Also clear the reference just in case
        currentItemInstance = null;

        if (prefab == null)
        {
            target = null;
            return;
        }

        Debug.Log($"[InventoryInspect] Instantiating prefab: {prefab.name}");

        currentItemInstance = Instantiate(prefab, parent);
        currentItemInstance.transform.localPosition = Vector3.zero;
        currentItemInstance.transform.localRotation = Quaternion.identity;

        // Check for duplicates in the scene
        var allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        int count = 0;
        foreach (var obj in allObjects)
        {
            if (obj.name.StartsWith(prefab.name))
            {
                count++;
            }
        }
        Debug.Log(
            $"[InventoryInspect] Total objects with name starting with '{prefab.name}': {count}"
        );

        // Ensure Rigidbody is kinematic so it doesn't fall
        Rigidbody rb = currentItemInstance.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
        }

        SetLayerRecursively(currentItemInstance, gameObject.layer);

        target = currentItemInstance.transform;

        // Reset Zoom
        currentZoom = 2f;
        if (inspectCamera != null)
        {
            inspectCamera.transform.localPosition = new Vector3(0, 0, -currentZoom);
            inspectCamera.transform.localRotation = Quaternion.identity;
        }

        StartCoroutine(ClearDuplicateItemAfterFrame());
    }

    IEnumerator ClearDuplicateItemAfterFrame()
    {
        yield return new WaitForEndOfFrame();
        foreach (Transform child in itemParent)
        {
            if (child.gameObject != currentItemInstance)
                Destroy(child.gameObject);
        }
    }

    private void SetLayerRecursively(GameObject obj, int newLayer)
    {
        if (obj == null)
            return;
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
}
