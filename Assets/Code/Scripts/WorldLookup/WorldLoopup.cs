using System.Collections.Generic;
using CesiumForUnity;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.XR;

public class WorldLookup : MonoBehaviour
{
    // Singleton instance
    public static WorldLookup Instance { get; private set; }

    [Header("Lookup Entries")]
    [SerializeField] private List<WorldLookupEntry> lookupEntries = new();
    private Dictionary<WorldLookupType, GameObject> lookupDictionary;
    private CesiumCameraManager registeredManager;
    private Camera registeredHeadset;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Multiple instances of WorldLookup detected. Destroying duplicate.");
            Destroy(gameObject);
            return;
        }
        Instance = this;

        BuildLookupDictionary();
    }

    private void LateUpdate()
    {
        var camera = XRSettings.isDeviceActive ? GetLocalHeadsetCamera() : null;
        CesiumCameraManager manager = null;
        if (camera != null && lookupDictionary != null &&
            lookupDictionary.TryGetValue(WorldLookupType.CesiumGeoreference, out var world) && world != null)
        {
            world.TryGetComponent(out manager);
        }
        UpdateHeadsetCamera(manager, camera);
    }

    private static Camera GetLocalHeadsetCamera()
    {
        var network = NetworkManager.Singleton;
        var player = network != null && network.IsClient ? network.LocalClient?.PlayerObject : null;
        if (player == null || !player.IsSpawned || !player.IsOwner ||
            !player.TryGetComponent<HelicopterComponents>(out var helicopter) || !helicopter.isActiveAndEnabled ||
            helicopter.recenter == null || helicopter.recenter.XROrigin == null)
        {
            return null;
        }
        return helicopter.recenter.XROrigin.Camera;
    }

    private void UpdateHeadsetCamera(CesiumCameraManager manager, Camera camera)
    {
        // Cesium keeps streaming for disabled cameras. Only remove entries we added.
        bool active = manager != null && manager.isActiveAndEnabled && camera != null && camera.isActiveAndEnabled;
        if (active && registeredManager == manager && registeredHeadset == camera &&
            manager.additionalCameras.Contains(camera))
        {
            return;
        }

        if (registeredManager != null)
        {
            registeredManager.additionalCameras.Remove(registeredHeadset);
        }
        registeredManager = null;
        registeredHeadset = null;

        if (active && !manager.additionalCameras.Contains(camera))
        {
            manager.additionalCameras.Add(camera);
            registeredManager = manager;
            registeredHeadset = camera;
        }
    }

    private void OnDisable()
    {
        UpdateHeadsetCamera(null, null);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void BuildLookupDictionary()
    {
        lookupDictionary = new Dictionary<WorldLookupType, GameObject>();

        foreach (WorldLookupEntry entry in lookupEntries)
        {
            if (entry.prefab == null)
            {
                Debug.LogWarning($"Lookup entry for {entry.lookupType} has no prefab assigned.");
                continue;
            }

            if (lookupDictionary.ContainsKey(entry.lookupType))
            {
                Debug.LogWarning($"Duplicate lookup type found: {entry.lookupType}");
                continue;
            }

            lookupDictionary[entry.lookupType] = entry.prefab;
        }
    }

    public GameObject GetPrefab(WorldLookupType lookupType)
    {
        if (lookupDictionary.TryGetValue(lookupType, out GameObject prefab))
        {
            return prefab;
        }
        Debug.LogWarning($"Prefab not found for lookup type: {lookupType}");
        return null;
    }
}
