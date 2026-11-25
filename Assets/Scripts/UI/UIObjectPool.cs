using System.Collections.Generic;
using UnityEngine;

namespace StuckShift.UI
{
    public sealed class UIObjectPool : MonoBehaviour
    {
        [Header("Pool Configuration")]
        [SerializeField] private GameObject prefab;
        [SerializeField] private int preWarmCount = 5;

        private readonly Queue<GameObject> available = new Queue<GameObject>();
        private readonly HashSet<GameObject> inUse = new HashSet<GameObject>();

        public void Initialize(GameObject overridePrefab = null, int overrideCount = -1)
        {
            if (overridePrefab != null)
            {
                prefab = overridePrefab;
            }

            if (prefab == null)
            {
                Debug.LogWarning("[UIObjectPool] Cannot initialize: Prefab is null.", this);
                return;
            }

            int count = overrideCount > 0 ? overrideCount : preWarmCount;

            for (int i = 0; i < count; i++)
            {
                CreateInstance();
            }
        }

        public GameObject Get()
        {
            if (prefab == null && available.Count == 0)
            {
                return null;
            }

            GameObject instance;

            while (available.Count > 0)
            {
                instance = available.Dequeue();
                if (instance == null)
                {
                    continue;
                }

                instance.SetActive(true);
                inUse.Add(instance);
                return instance;
            }

            instance = CreateActiveInstance();
            if (instance != null)
            {
                inUse.Add(instance);
            }

            return instance;
        }

        public void Release(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            if (!inUse.Remove(instance))
            {
                return;
            }

            instance.SetActive(false);
            instance.transform.SetParent(transform, false);
            available.Enqueue(instance);
        }

        private void CreateInstance()
        {
            if (prefab == null)
            {
                return;
            }

            GameObject instance = Instantiate(prefab, transform);
            instance.SetActive(false);
            available.Enqueue(instance);
        }

        private GameObject CreateActiveInstance()
        {
            if (prefab == null)
            {
                return null;
            }

            GameObject instance = Instantiate(prefab, transform);
            instance.SetActive(true);
            return instance;
        }
    }
}
