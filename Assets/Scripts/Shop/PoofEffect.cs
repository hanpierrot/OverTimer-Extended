using DG.Tweening;
using UnityEngine;

public class PoofEffect : MonoBehaviour
{
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private float seconds = 0.7f;

    [Header("Smoke")]
    [SerializeField] private int puffCount = 7;
    [SerializeField] private float puffSize = 1.4f;
    [SerializeField] private float puffSpread = 1.1f;
    [SerializeField] private float puffRise = 0.4f;
    [SerializeField] private Color puffColor = new Color(0.86f, 0.88f, 0.93f, 0.75f);

    [Header("Cardboard scraps")]
    [SerializeField] private int scrapCount = 9;
    [SerializeField] private float scrapSize = 0.35f;
    [SerializeField] private float scrapSpeed = 8f;
    [SerializeField] private float scrapGravity = 24f;
    [SerializeField] private Color scrapColor = new Color(0.72f, 0.52f, 0.32f, 1f);

    private struct Piece
    {
        public SpriteRenderer Renderer;
        public Vector3 Direction;
        public float Size, Spin;
    }

    private readonly System.Random _rng = new System.Random();
    private Piece[] _puffs;
    private Piece[] _scraps;
    private Sprite _square;
    private Tween _tween;

    public void Play(Vector3 position, bool withScraps = false)
    {
        if (sprite == null || sprite.sprite == null)
        {
            Debug.LogWarning("PoofEffect: sprite is not assigned.", this);
            return;
        }

        Build();
        if (_tween != null) _tween.Kill();
        transform.position = position;
        transform.localScale = Vector3.one;
        gameObject.SetActive(true);

        for (int i = 0; i < _puffs.Length; i++)
        {
            float angle = (i + Range(-0.3f, 0.3f)) * Mathf.PI * 2f / _puffs.Length;
            _puffs[i].Direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f, 0f) * Range(0.4f, 1f);
            _puffs[i].Size = puffSize * Range(0.7f, 1.2f);
        }

        for (int i = 0; i < _scraps.Length; i++)
        {
            float angle = Range(25f, 155f) * Mathf.Deg2Rad;
            _scraps[i].Direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (scrapSpeed * Range(0.6f, 1.2f));
            _scraps[i].Size = scrapSize * Range(0.6f, 1.3f);
            _scraps[i].Spin = Range(-720f, 720f);
            _scraps[i].Renderer.gameObject.SetActive(withScraps);
        }

        Animate(0f);
        _tween = DOVirtual.Float(0f, 1f, seconds, Animate)
            .SetEase(Ease.Linear)
            .SetTarget(this)
            .OnComplete(() => gameObject.SetActive(false));
    }

    private void Animate(float t)
    {
        float time = t * seconds;
        float ease = 1f - (1f - t) * (1f - t) * (1f - t);

        foreach (Piece p in _puffs)
        {
            Transform tr = p.Renderer.transform;
            tr.localPosition = p.Direction * (puffSpread * ease) + Vector3.up * (puffRise * t);
            tr.localScale = Vector3.one * (p.Size * Mathf.Lerp(0.5f, 1.2f, ease) / p.Renderer.sprite.bounds.size.x);

            Color c = puffColor;
            c.a *= 1f - t * t;
            p.Renderer.color = c;
        }

        foreach (Piece p in _scraps)
        {
            Transform tr = p.Renderer.transform;
            tr.localPosition = p.Direction * time + Vector3.down * (0.5f * scrapGravity * time * time);
            tr.localRotation = Quaternion.Euler(0f, 0f, p.Spin * time);
            tr.localScale = new Vector3(p.Size, p.Size * 0.6f, 1f);

            Color c = scrapColor;
            c.a *= Mathf.Clamp01((1f - t) / 0.3f);
            p.Renderer.color = c;
        }
    }

    private void Build()
    {
        if (_puffs != null) return;

        sprite.enabled = false;
        Texture2D white = Texture2D.whiteTexture;
        _square = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);

        _puffs = Create(puffCount, sprite.sprite, sprite.sortingOrder);
        _scraps = Create(scrapCount, _square, sprite.sortingOrder + 1);
    }

    private Piece[] Create(int count, Sprite look, int order)
    {
        var pieces = new Piece[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Piece");
            go.transform.SetParent(transform, false);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = look;
            renderer.sharedMaterial = sprite.sharedMaterial;
            renderer.sortingLayerID = sprite.sortingLayerID;
            renderer.sortingOrder = order;
            pieces[i].Renderer = renderer;
        }
        return pieces;
    }

    private float Range(float min, float max) => Mathf.Lerp(min, max, (float)_rng.NextDouble());

    private void OnDisable()
    {
        if (_tween != null) _tween.Kill();
    }

    private void OnDestroy()
    {
        if (_square != null) Destroy(_square);
    }
}