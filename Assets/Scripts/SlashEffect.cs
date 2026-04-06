using UnityEngine;

public class SlashEffect : MonoBehaviour
{
    [Header("이동")]
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float lifetime = 0.5f;

    [Header("페이드 아웃")]
    [SerializeField] private bool fadeOut = true;

    private SpriteRenderer _spriteRenderer;
    private float _timer = 0f;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        _timer = 0f;

        if (_spriteRenderer != null)
        {
            Color c = _spriteRenderer.color;
            c.a = 1f;
            _spriteRenderer.color = c;
        }
    }

    private void Update()
    {
        transform.Translate(Vector3.right * moveSpeed * Time.deltaTime);

        _timer += Time.deltaTime;

        if (fadeOut && _spriteRenderer != null)
        {
            float alpha = 1f - (_timer / lifetime);
            Color c = _spriteRenderer.color;
            c.a = Mathf.Max(0f, alpha);
            _spriteRenderer.color = c;
        }

        if (_timer >= lifetime)
        {
            if (CardPool.Instance != null)
                CardPool.Instance.ReleaseSlash(gameObject);
            else
                gameObject.SetActive(false);
        }
    }
}
