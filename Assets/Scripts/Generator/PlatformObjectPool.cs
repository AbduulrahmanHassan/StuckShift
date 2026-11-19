
using System.Collections.Generic;
using UnityEngine;

public class PlatformObjectPool : MonoBehaviour
{
    private readonly Dictionary<PlatformPrefab, Queue<PlatformPrefab>> pools =
        new Dictionary<PlatformPrefab, Queue<PlatformPrefab>>();

    private readonly Dictionary<PlatformPrefab, PlatformPrefab> instanceOrigins =
        new Dictionary<PlatformPrefab, PlatformPrefab>();

    private readonly HashSet<PlatformPrefab> pooledInstances =
        new HashSet<PlatformPrefab>();

    public PlatformPrefab Get(PlatformPrefab prefab, Transform activeParent)
    {
        if (prefab == null)
        {
            Debug.LogError("Cannot get a platform: prefab is null.");
            return null;
        }

        if (!pools.TryGetValue(prefab, out Queue<PlatformPrefab> pool))
        {
            pool = new Queue<PlatformPrefab>();
            pools.Add(prefab, pool);
        }

        PlatformPrefab instance = null;

        while (pool.Count > 0 && instance == null)
        {
            instance = pool.Dequeue();

            if (instance != null)
                pooledInstances.Remove(instance);
        }

        if (instance == null)
        {
            instance = Instantiate(prefab);
        }

        instanceOrigins[instance] = prefab;

        instance.transform.SetParent(activeParent, false);
        instance.gameObject.SetActive(true);

        return instance;
    }

    public void Release(PlatformPrefab platform)
    {
        if (platform == null)
            return;

        if (pooledInstances.Contains(platform))
            return;

        if (!instanceOrigins.TryGetValue(platform, out PlatformPrefab originalPrefab))
        {
            Debug.LogError("Cannot release platform: original prefab was not registered.", platform);
            return;
        }

        platform.ResetPlatform();
        platform.transform.SetParent(transform, false);

        if (!pools.TryGetValue(originalPrefab, out Queue<PlatformPrefab> pool))
        {
            pool = new Queue<PlatformPrefab>();
            pools.Add(originalPrefab, pool);
        }

        pool.Enqueue(platform);
        pooledInstances.Add(platform);
    }
}
