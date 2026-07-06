using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class DetectiveBoardController : MonoBehaviour
{
    [Header("Assign your Prefabs here")]
    public GameObject SuspectPrefab;
    public GameObject LetterPrefab;
    public GameObject SafeClosedPrefab;
    public GameObject SafeOpenPrefab;

    [Header("UI Canvas (drag and drop here)")]
    public GameObject passwordCanvas;

    private ARTrackedImageManager trackedImageManager;
    private Dictionary<string, GameObject> spawnedObjects = new Dictionary<string, GameObject>();
    private bool isSafeUnlocked = false;
    private Camera arCamera;

    void Start()
    {
        arCamera = GetComponentInChildren<Camera>();
        if (arCamera == null)
            arCamera = Camera.main;
    }

    void OnEnable()
    {
        trackedImageManager = GetComponent<ARTrackedImageManager>();
        trackedImageManager.trackedImagesChanged += OnTrackedImagesChanged;

        if (passwordCanvas != null)
            passwordCanvas.SetActive(false);
    }

    void OnDisable()
    {
        trackedImageManager.trackedImagesChanged -= OnTrackedImagesChanged;
    }

    void OnTrackedImagesChanged(ARTrackedImagesChangedEventArgs eventArgs)
    {
        foreach (var trackedImage in eventArgs.added)
        {
            Debug.Log("[AR] Image ADDED: " + trackedImage.referenceImage.name + " | state: " + trackedImage.trackingState);
            SpawnObjectForImage(trackedImage);
        }

        foreach (var trackedImage in eventArgs.updated)
        {
            if (spawnedObjects.ContainsKey(trackedImage.referenceImage.name))
            {
                GameObject obj = spawnedObjects[trackedImage.referenceImage.name];
                obj.transform.position = trackedImage.transform.position;

                string nameLower = trackedImage.referenceImage.name.ToLower();
                if (nameLower.Contains("safe"))
                {
                    obj.transform.rotation = GetSafeRotation(trackedImage.transform.position);
                }
                else
                {
                    obj.transform.rotation = trackedImage.transform.rotation;
                }
            }
        }

        foreach (var trackedImage in eventArgs.removed)
        {
            Debug.Log("[AR] Image REMOVED: " + trackedImage.referenceImage.name);
            if (spawnedObjects.ContainsKey(trackedImage.referenceImage.name))
            {
                GameObject obj = spawnedObjects[trackedImage.referenceImage.name];
                spawnedObjects.Remove(trackedImage.referenceImage.name);
                StartCoroutine(FadeOutAndDestroy(obj, 0.5f));

                if (trackedImage.referenceImage.name.ToLower().Contains("safe"))
                {
                    if (passwordCanvas != null)
                        passwordCanvas.SetActive(false);
                }
            }
        }
    }

    void SpawnObjectForImage(ARTrackedImage trackedImage)
{
    string imageName = trackedImage.referenceImage.name;
    string nameLower = imageName.ToLower();
    GameObject prefabToSpawn = null;

    if (nameLower.Contains("suspect"))
        prefabToSpawn = SuspectPrefab;
    else if (nameLower.Contains("letter"))
        prefabToSpawn = LetterPrefab;
    else if (nameLower.Contains("safe"))
        prefabToSpawn = SafeClosedPrefab;

    if (prefabToSpawn == null)
    {
        Debug.LogWarning("[AR] No prefab matched for image name: " + imageName);
        return;
    }

    Vector3 position = trackedImage.transform.position;
    Quaternion rotation;

    if (nameLower.Contains("safe"))
        rotation = GetSafeRotation(position);
    else if (nameLower.Contains("letter"))
        rotation = GetLetterRotation(position);
    else
        rotation = trackedImage.transform.rotation;

    GameObject newObj = Instantiate(prefabToSpawn, position, rotation);
    newObj.transform.parent = trackedImage.transform;
    newObj.transform.localPosition = Vector3.zero;
    newObj.transform.localRotation = Quaternion.identity;

    if (nameLower.Contains("letter"))
        newObj.transform.localScale = new Vector3(0.021f, 0.05f, 0.03f);
    else
        newObj.transform.localScale = Vector3.one;

    spawnedObjects[imageName] = newObj;
    Debug.Log("[AR] Spawned: " + newObj.name + " for image: " + imageName);

    // --- تشخیصی: چک رندررها و لایه ---
    Renderer[] rends = newObj.GetComponentsInChildren<Renderer>(true);
    Debug.Log("[AR-DIAG] " + newObj.name + " has " + rends.Length + " renderer(s). Layer: " + newObj.layer + " (" + LayerMask.LayerToName(newObj.layer) + ")");
    foreach (var r in rends)
    {
        Debug.Log("[AR-DIAG]   Renderer '" + r.gameObject.name + "' enabled=" + r.enabled +
                  " material=" + (r.sharedMaterial != null ? r.sharedMaterial.name : "NULL") +
                  " layer=" + r.gameObject.layer);
    }
    if (arCamera != null)
    {
        Debug.Log("[AR-DIAG] Camera cullingMask=" + arCamera.cullingMask + " nearClip=" + arCamera.nearClipPlane + " farClip=" + arCamera.farClipPlane);
    }
    // --- پایان تشخیصی ---

    if (nameLower.Contains("safe") && !isSafeUnlocked)
    {
        if (passwordCanvas != null)
            passwordCanvas.SetActive(true);
    }
}


    private Quaternion GetSafeRotation(Vector3 position)
    {
        if (arCamera == null)
            return Quaternion.identity;

        Vector3 directionToCamera = arCamera.transform.position - position;
        directionToCamera.y = 0;
        directionToCamera.Normalize();

        if (directionToCamera.magnitude < 0.01f)
            return Quaternion.identity;

        return Quaternion.LookRotation(directionToCamera, Vector3.up);
    }

    private Quaternion GetLetterRotation(Vector3 position)
    {
        return Quaternion.identity;
    }

    public void UnlockSafe()
    {
        if (isSafeUnlocked)
        {
            Debug.Log("Safe already unlocked!");
            return;
        }

        foreach (var item in spawnedObjects)
        {
            if (item.Key.ToLower().Contains("safe"))
            {
                GameObject currentSafe = item.Value;
                Vector3 pos = currentSafe.transform.position;
                Transform parent = currentSafe.transform.parent;

                Destroy(currentSafe);

                Quaternion newRotation = GetSafeRotation(pos);
                GameObject newSafe = Instantiate(SafeOpenPrefab, pos, newRotation);
                newSafe.transform.parent = parent;
                newSafe.transform.localPosition = Vector3.zero;
                newSafe.transform.localRotation = Quaternion.identity;

                Transform keyTransform = newSafe.transform.Find("Key");
                if (keyTransform != null)
                {
                    keyTransform.gameObject.SetActive(true);
                    Animator keyAnimator = keyTransform.GetComponent<Animator>();
                    if (keyAnimator != null)
                    {
                        keyAnimator.Play("KeyThrow");
                    }
                }

                spawnedObjects[item.Key] = newSafe;
                isSafeUnlocked = true;

                if (passwordCanvas != null)
                    passwordCanvas.SetActive(false);

                Debug.Log("Safe unlocked!");
                break;
            }
        }
    }

    IEnumerator FadeOutAndDestroy(GameObject obj, float duration)
    {
        float elapsed = 0;
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        Vector3 initialScale = obj.transform.localScale;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / duration;
            float alpha = Mathf.Lerp(1, 0, progress);
            float scale = Mathf.Lerp(1, 0, progress);
            foreach (var renderer in renderers)
            {
                if (renderer != null && renderer.material != null)
                {
                    Color color = renderer.material.color;
                    renderer.material.color = new Color(color.r, color.g, color.b, alpha);
                }
            }
        obj.transform.localScale = initialScale * scale;
            yield return null;
        }

        Destroy(obj);
    }
}