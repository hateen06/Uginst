using UnityEngine;
using UnityEngine.Pool;

public class CardPool : MonoBehaviour
{
    public static CardPool Instance { get; private set; }

    [SerializeField] private GameObject cardPrefab;
    [SerializeField] private GameObject slashEffectPrefab;

    private ObjectPool<GameObject> _cardPool;
    private ObjectPool<GameObject> _slashPool;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _cardPool = new ObjectPool<GameObject>(
            createFunc: () => Instantiate(cardPrefab),
            actionOnGet: obj => obj.SetActive(true),
            actionOnRelease: obj => obj.SetActive(false),
            actionOnDestroy: obj => Destroy(obj),
            collectionCheck: false,
            defaultCapacity: 5,
            maxSize: 10
        );

        _slashPool = new ObjectPool<GameObject>(
            createFunc: () => Instantiate(slashEffectPrefab),
            actionOnGet: obj => obj.SetActive(true),
            actionOnRelease: obj => obj.SetActive(false),
            actionOnDestroy: obj => Destroy(obj),
            collectionCheck: false,
            defaultCapacity: 3,
            maxSize: 5
        );
    }

    public GameObject GetCard(Transform parent, Vector3 position)
    {
        GameObject obj = _cardPool.Get();
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        return obj;
    }

    public void ReleaseCard(GameObject obj)
    {
        obj.transform.SetParent(null);
        _cardPool.Release(obj);
    }

    public GameObject GetSlash(Vector3 position, Quaternion rotation)
    {
        GameObject obj = _slashPool.Get();
        obj.transform.SetPositionAndRotation(position, rotation);
        return obj;
    }

    public void ReleaseSlash(GameObject obj)
    {
        _slashPool.Release(obj);
    }
}
