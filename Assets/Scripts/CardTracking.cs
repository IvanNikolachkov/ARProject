using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;

public class CardTracker : MonoBehaviour
{
    public static CardTracker Instance { get; private set; }

    [Header("AR References")]
    public ARTrackedImageManager trackedImageManager;
    
    [Header("Spawning Setup")]
    public GameObject characterPrefab;
    public GameObject coinPrefab;
    public int coinCount = 5;
    public float scatterRadius = 0.1f;

    [Header("Debug Settings")]
    [Tooltip("Enable to print tracking transitions in the console")]
    public bool enableDebugLogs = true;

    private HashSet<string> consumedMarkers = new HashSet<string>();
    
    private bool prevAceSeen = false;

    public bool IsAceTracked => IsMarkerAvailable("Ace");

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        bool aceSeen = false;

        if (trackedImageManager != null)
        {
            foreach (var image in trackedImageManager.trackables)
            {
                if (image.trackingState == TrackingState.Tracking)
                {
                    if (image.referenceImage.name == "Ace") aceSeen = true;
                }
            }
        }

        if (Application.isEditor)
        {
            if (Input.GetKey(KeyCode.A)) aceSeen = true;
        }


        HandleTrackingTransitions(aceSeen);
    }

    private void HandleTrackingTransitions(bool aceSeen)
    {
        if (aceSeen && !prevAceSeen)
        {
            if (enableDebugLogs) Debug.Log("[CardTracker] Ace card detected/entered camera frame!");
        }
        else if (!aceSeen && prevAceSeen)
        {
            if (enableDebugLogs) Debug.Log("[CardTracker] Ace card lost/removed. Resetting consumption state.");
            if (consumedMarkers.Contains("Ace"))
            {
                consumedMarkers.Remove("Ace");
            }
        }

        prevAceSeen = aceSeen;
    }

    private bool IsMarkerAvailable(string name)
    {

        if (consumedMarkers.Contains(name))
        {
            return false;
        }

        if (Application.isEditor)
        {
            if (name == "Ace" && Input.GetKey(KeyCode.A)) return true;
        }

        if (trackedImageManager == null) return false;

        foreach (var image in trackedImageManager.trackables)
        {
            if (image.referenceImage.name == name)
            {
                if (image.trackingState == TrackingState.Tracking)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public void ConsumeAceDetection() 
    { 
        if (!consumedMarkers.Contains("Ace"))
        {
            consumedMarkers.Add("Ace");
            if (enableDebugLogs) Debug.Log("[CardTracker] Ace marker consumed! It won't trigger again until removed from view.");
        }
    }

    void OnEnable()
    {
        if (trackedImageManager != null)
            trackedImageManager.trackablesChanged.AddListener(OnTrackedImagesChanged);
    }

    void OnDisable()
    {
        if (trackedImageManager != null)
            trackedImageManager.trackablesChanged.RemoveListener(OnTrackedImagesChanged);
    }

    void OnTrackedImagesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (var image in args.added)
        {
            if (image.referenceImage.name == "King") HandleKing(image);
        }
    }

    private GameObject spawnedCharacter;
    private bool objectsSpawned = false;

    void HandleKing(ARTrackedImage image)
    {
        if (!objectsSpawned)
        {
            if (enableDebugLogs) Debug.Log("[CardTracker] King detected! Spawning environment...");
            spawnedCharacter = Instantiate(characterPrefab, image.transform);
            spawnedCharacter.transform.localPosition = Vector3.zero;
            spawnedCharacter.transform.localRotation = Quaternion.identity;
            spawnedCharacter.tag = "Player";
            SpawnCoins(image.transform);
            objectsSpawned = true;
        }
    }

    void SpawnCoins(Transform parent)
    {
        for (int i = 0; i < coinCount; i++)
        {
            Vector2 rand = Random.insideUnitCircle * scatterRadius;
            GameObject coin = Instantiate(coinPrefab, parent);
            coin.transform.localPosition = new Vector3(rand.x, 0.0125f, rand.y);
            coin.transform.localRotation = Quaternion.identity;
        }
    }
}