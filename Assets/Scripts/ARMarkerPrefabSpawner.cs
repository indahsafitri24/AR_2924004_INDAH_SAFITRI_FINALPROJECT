using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARMarkerPrefabSpawner : MonoBehaviour
{
    [System.Serializable]
    public class MarkerPrefab
    {
        public string markerName;
        public GameObject prefab;
    }

    [Header("AR Tracked Image Manager")]
    public ARTrackedImageManager trackedImageManager;

    [Header("Daftar Prefab Marker")]
    public List<MarkerPrefab> markerPrefabs = new List<MarkerPrefab>();

    [Header("Feedback saat marker ditemukan (opsional)")]
    public AudioSource foundAudioSource;
    public AudioClip foundClip;

    private Dictionary<string, GameObject> prefabDictionary =
        new Dictionary<string, GameObject>(System.StringComparer.OrdinalIgnoreCase);

    // Satu objek per marker (TrackableId) -> tidak ada duplikasi saat Recover
    private Dictionary<TrackableId, GameObject> spawnedObjects =
        new Dictionary<TrackableId, GameObject>();

    // Marker yang saat ini sedang terlacak (untuk log Found/Lost/Recover)
    private HashSet<TrackableId> visibleIds = new HashSet<TrackableId>();
    // Marker yang pernah Lost (supaya log berikutnya bernama Recover)
    private HashSet<TrackableId> everLostIds = new HashSet<TrackableId>();
    private HashSet<string> warnedMarkers = new HashSet<string>();

    private void Awake()
    {
        prefabDictionary.Clear();

        foreach (MarkerPrefab item in markerPrefabs)
        {
            if (item.prefab != null && !string.IsNullOrWhiteSpace(item.markerName))
            {
                string key = item.markerName.Trim();

                if (prefabDictionary.ContainsKey(key))
                {
                    Debug.LogWarning("Nama marker duplikat: " + key);
                    continue;
                }

                prefabDictionary.Add(key, item.prefab);
                Debug.Log("Prefab berhasil didaftarkan: " + key);
            }
            else
            {
                Debug.LogWarning("Ada entri Marker Prefab yang belum lengkap (nama/prefab kosong).");
            }
        }

        Debug.Log("Total prefab terdaftar: " + prefabDictionary.Count);
    }

    private void Start()
    {
        if (trackedImageManager == null)
        {
            Debug.LogError("AR Tracked Image Manager belum dihubungkan!");
            return;
        }

        Debug.Log("AR Marker Prefab Spawner berhasil dijalankan.");
    }

    private void Update()
    {
        if (trackedImageManager == null)
            return;

        HashSet<TrackableId> currentIds = new HashSet<TrackableId>();

        foreach (ARTrackedImage image in trackedImageManager.trackables)
        {
            TrackableId id = image.trackableId;
            currentIds.Add(id);

            string imageName = image.referenceImage.name.Trim();
            bool isTracking = image.trackingState == TrackingState.Tracking;

            if (!isTracking)
            {
                // LOST: sembunyikan, jangan hapus (agar tidak duplikat saat Recover)
                if (spawnedObjects.TryGetValue(id, out GameObject existing))
                {
                    existing.SetActive(false);
                }

                if (visibleIds.Remove(id))
                {
                    everLostIds.Add(id);
                    Debug.Log("MARKER LOST: " + imageName + " -> model disembunyikan.");
                }
                continue;
            }

            if (!prefabDictionary.TryGetValue(imageName, out GameObject prefab))
            {
                if (warnedMarkers.Add(imageName))
                {
                    Debug.LogWarning("Prefab tidak ditemukan untuk marker: " + imageName);
                }
                continue;
            }

            if (!spawnedObjects.TryGetValue(id, out GameObject spawned))
            {
                spawned = Instantiate(prefab, image.transform);
                spawned.name = prefab.name;
                spawned.transform.localPosition = Vector3.zero;
                spawned.transform.localRotation = Quaternion.identity;
                spawnedObjects.Add(id, spawned);
                Debug.Log("MODEL BERHASIL DIMUNCULKAN: " + prefab.name);
            }

            if (!spawned.activeSelf)
            {
                spawned.SetActive(true);
            }

            // Log hanya saat status BERUBAH (tidak tiap frame)
            if (visibleIds.Add(id))
            {
                string status = everLostIds.Contains(id) ? "RECOVER" : "FOUND";
                Debug.Log("MARKER " + status + ": " + imageName);

                if (foundAudioSource != null && foundClip != null)
                {
                    foundAudioSource.PlayOneShot(foundClip);
                }
            }
        }

        // Marker yang benar-benar dihapus oleh sistem
        List<TrackableId> removedIds = new List<TrackableId>();
        foreach (TrackableId id in spawnedObjects.Keys)
        {
            if (!currentIds.Contains(id)) removedIds.Add(id);
        }

        foreach (TrackableId id in removedIds)
        {
            if (spawnedObjects.TryGetValue(id, out GameObject obj))
            {
                Destroy(obj);
            }

            spawnedObjects.Remove(id);
            visibleIds.Remove(id);
            everLostIds.Remove(id);
            Debug.Log("Marker dihapus oleh sistem. Model dihapus.");
        }
    }
}
