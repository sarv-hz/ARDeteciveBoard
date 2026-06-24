using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class DetectiveBoardController : MonoBehaviour
{
    [Header("Assign your 3 Prefabs here (in order)")]
    public GameObject suspectPrefab;    // برگه اول
    public GameObject letterPrefab;     // برگه دوم
    public GameObject safePrefab;       // برگه سوم

    private ARTrackedImageManager trackedImageManager;
    private Dictionary<string, GameObject> spawnedObjects = new Dictionary<string, GameObject>();

    void OnEnable()
    {
        trackedImageManager = GetComponent<ARTrackedImageManager>();
        trackedImageManager.trackedImagesChanged += OnTrackedImagesChanged;
    }

    void OnDisable()
    {
        trackedImageManager.trackedImagesChanged -= OnTrackedImagesChanged;
    }

    void OnTrackedImagesChanged(ARTrackedImagesChangedEventArgs eventArgs)
    {
        // وقتی تصویر جدید شناسایی شد
        foreach (var trackedImage in eventArgs.added)
        {
            SpawnObjectForImage(trackedImage);
        }

        // وقتی تصویر به‌روزرسانی شد (موقعیت عوض شد)
        foreach (var trackedImage in eventArgs.updated)
        {
            // اگر شیء وجود داره، موقعیتش رو به‌روز کن (خودش خودکار انجام میده)
            if (spawnedObjects.ContainsKey(trackedImage.referenceImage.name))
            {
                GameObject obj = spawnedObjects[trackedImage.referenceImage.name];
                obj.transform.position = trackedImage.transform.position;
                obj.transform.rotation = trackedImage.transform.rotation;
            }
        }

        // وقتی تصویر از دست رفت
        foreach (var trackedImage in eventArgs.removed)
        {
            if (spawnedObjects.ContainsKey(trackedImage.referenceImage.name))
            {
                GameObject obj = spawnedObjects[trackedImage.referenceImage.name];
                spawnedObjects.Remove(trackedImage.referenceImage.name);
                StartCoroutine(FadeOutAndDestroy(obj, 0.5f));
            }
        }
    }

    void SpawnObjectForImage(ARTrackedImage trackedImage)
    {
        string imageName = trackedImage.referenceImage.name;
        GameObject prefabToSpawn = null;

        // انتخاب پرفب بر اساس اسم تصویر (دقیقاً همون اسمی که توی کتابخانه دادی)
        if (imageName.Contains("suspect") || imageName.Contains("مظنون"))
            prefabToSpawn = suspectPrefab;
        else if (imageName.Contains("letter") || imageName.Contains("نامه"))
            prefabToSpawn = letterPrefab;
        else if (imageName.Contains("safe") || imageName.Contains("گاوصندوق"))
            prefabToSpawn = safePrefab;

        if (prefabToSpawn == null)
        {
            Debug.LogWarning("هیچ پرفبی برای تصویر " + imageName + " پیدا نشد!");
            return;
        }

        // ساخت شیء دقیقاً روی تصویر
        GameObject newObj = Instantiate(prefabToSpawn, trackedImage.transform.position, trackedImage.transform.rotation);
        newObj.transform.parent = trackedImage.transform;  // بچه‌اش کن تا با تصویر حرکت کنه
        spawnedObjects[imageName] = newObj;
    }

    IEnumerator FadeOutAndDestroy(GameObject obj, float duration)
    {
        float elapsed = 0;
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        Color originalColor = Color.white;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1, 0, elapsed / duration);
            foreach (var renderer in renderers)
            {
                foreach (var mat in renderer.materials)
                {
                    originalColor = mat.color;
                    mat.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
                }
            }
            yield return null;
        }

        Destroy(obj);
    }
}
