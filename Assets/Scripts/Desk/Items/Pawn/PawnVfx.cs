using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class PawnVfx : MonoBehaviour
{
    [Header("Suck in")]
    [SerializeField] private float suckSeconds = 0.35f;
    [SerializeField] private float spin = 200f;

    [Header("Coins")]
    [SerializeField] private int minCoins = 4;
    [SerializeField] private int maxCoins = 10;
    [SerializeField] private int dollarsPerCoin = 10;
    [SerializeField] private int coinPoolSize = 24;
    [SerializeField] private float coinSize = 0.3f;
    [SerializeField] private float coinSeconds = 0.6f;
    [SerializeField] private float coinSpeed = 5f;
    [SerializeField] private float gravity = 18f;
    [SerializeField] private Color coinColor = new Color(1f, 0.82f, 0.3f, 1f);

    private class Ghost
    {
        public Transform Root;
        public readonly List<SpriteRenderer> Parts = new List<SpriteRenderer>();
    }

    private readonly Stack<Ghost> _ghosts = new Stack<Ghost>();
    private readonly Stack<SpriteRenderer> _coins = new Stack<SpriteRenderer>();
    private readonly List<SpriteRenderer> _sources = new List<SpriteRenderer>();
    private readonly System.Random _rng = new System.Random();
    private SpriteRenderer _printer;
    private Transform _pool;

    private void Start()
    {
        _printer = GetComponentInChildren<SpriteRenderer>();
        if (_printer == null)
        {
            Debug.LogWarning("PawnVfx: no SpriteRenderer on the printer.", this);
            return;
        }

        _pool = new GameObject("PawnVfxPool").transform;

        for (int i = 0; i < coinPoolSize; i++)
        {
            SpriteRenderer coin = CreateRenderer("Coin", _pool);
            coin.sprite = BilliardsArt.Ring(8, 4);
            coin.sharedMaterial = _printer.sharedMaterial;
            coin.sortingOrder = _printer.sortingOrder + 5;
            coin.gameObject.SetActive(false);
            _coins.Push(coin);
        }

        for (int i = 0; i < 2; i++) _ghosts.Push(CreateGhost());
    }

    private void OnDestroy() => DOTween.Kill(this);

    public void Play(GameObject item, int value)
    {
        if (_pool == null) return;

        int coins = value > 0 ? Mathf.Clamp(minCoins + value / Mathf.Max(1, dollarsPerCoin), minCoins, maxCoins) : 0;

        _sources.Clear();
        item.GetComponentsInChildren(false, _sources);
        _sources.RemoveAll(s => !s.enabled || s.sprite == null || s.GetComponent<HoverGlowIgnore>() != null);
        _sources.Sort((a, b) => a.sortingOrder.CompareTo(b.sortingOrder));

        Ghost ghost = _ghosts.Count > 0 ? _ghosts.Pop() : CreateGhost();
        Vector3 start = item.transform.position;
        ghost.Root.SetPositionAndRotation(start, Quaternion.identity);
        ghost.Root.localScale = Vector3.one;
        ghost.Root.gameObject.SetActive(true);
        Copy(ghost);

        DOVirtual.Float(0f, 1f, suckSeconds, t =>
            {
                ghost.Root.position = Vector3.Lerp(start, transform.position, t);
                ghost.Root.localScale = Vector3.one * Mathf.Lerp(1f, 0.1f, t);
                ghost.Root.rotation = Quaternion.Euler(0f, 0f, spin * t);
            })
            .SetEase(Ease.InCubic)
            .SetUpdate(true)
            .SetTarget(this)
            .OnComplete(() =>
            {
                ghost.Root.gameObject.SetActive(false);
                _ghosts.Push(ghost);
                Burst(transform.position, coins);
            });
    }

    private void Copy(Ghost ghost)
    {
        while (ghost.Parts.Count < _sources.Count) ghost.Parts.Add(CreateRenderer("Part", ghost.Root));

        for (int i = 0; i < ghost.Parts.Count; i++)
        {
            SpriteRenderer part = ghost.Parts[i];
            part.gameObject.SetActive(i < _sources.Count);
            if (i >= _sources.Count) continue;

            SpriteRenderer source = _sources[i];
            part.sprite = source.sprite;
            part.sharedMaterial = source.sharedMaterial;
            part.color = source.color;
            part.flipX = source.flipX;
            part.flipY = source.flipY;
            part.drawMode = source.drawMode;
            if (source.drawMode != SpriteDrawMode.Simple) part.size = source.size;
            part.sortingLayerID = _printer.sortingLayerID;
            part.sortingOrder = _printer.sortingOrder - 1;

            Vector3 position = source.transform.position;
            position.z -= i * 0.001f;
            part.transform.SetPositionAndRotation(position, source.transform.rotation);
            part.transform.localScale = source.transform.lossyScale;
        }
    }

    private void Burst(Vector3 origin, int count)
    {
        for (int i = 0; i < count && _coins.Count > 0; i++)
        {
            SpriteRenderer coin = _coins.Pop();
            float angle = Mathf.Lerp(35f, 145f, Next()) * Mathf.Deg2Rad;
            Vector3 velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (coinSpeed * Mathf.Lerp(0.6f, 1.2f, Next()));
            float phase = Next() * Mathf.PI;
            float scale = coinSize / coin.sprite.bounds.size.x;

            coin.transform.position = origin;
            coin.transform.localScale = Vector3.one * scale;
            coin.color = coinColor;
            coin.gameObject.SetActive(true);

            DOVirtual.Float(0f, coinSeconds, coinSeconds, time =>
                {
                    coin.transform.position = origin + velocity * time + Vector3.down * (0.5f * gravity * time * time);
                    float turn = Mathf.Max(0.25f, Mathf.Abs(Mathf.Cos(time * 18f + phase)));
                    coin.transform.localScale = new Vector3(scale * turn, scale, 1f);

                    Color c = coinColor;
                    c.a *= Mathf.Clamp01((1f - time / coinSeconds) / 0.3f);
                    coin.color = c;
                })
                .SetEase(Ease.Linear)
                .SetUpdate(true)
                .SetTarget(this)
                .OnComplete(() =>
                {
                    coin.gameObject.SetActive(false);
                    _coins.Push(coin);
                });
        }
    }

    private Ghost CreateGhost()
    {
        var ghost = new Ghost { Root = new GameObject("Ghost").transform };
        ghost.Root.SetParent(_pool, false);
        for (int i = 0; i < 4; i++) ghost.Parts.Add(CreateRenderer("Part", ghost.Root));
        ghost.Root.gameObject.SetActive(false);
        return ghost;
    }

    private static SpriteRenderer CreateRenderer(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.AddComponent<SpriteRenderer>();
    }

    private float Next() => (float)_rng.NextDouble();
}