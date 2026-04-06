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

    private void Update()
    {
        // deltaTime 곱해서 프레임 수에 관계없이 일정 속도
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
            Destroy(gameObject);
        }
    }
}
