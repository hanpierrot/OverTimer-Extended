using System.Collections.Generic;
using UnityEngine;

public class DustMotes : MonoBehaviour
{
    [Header("Art")]
    [SerializeField] private SpriteRenderer motePrefab;

    [Header("Area (world)")]
    [SerializeField] private Vector2 areaMin = new Vector2(-25f, -6f);
    [SerializeField] private Vector2 areaMax = new Vector2(25f, 14f);

    [Header("Pool")]
    [SerializeField, Range(1, 100)] private int poolSize = 48;
    [SerializeField] private float spawnInterval = 0.3f;
    [SerializeField] private Vector2 lifeRange = new Vector2(8f, 14f);
    [SerializeField] private float fadeSeconds = 2f;

    [Header("Motes")]
    [SerializeField] private Vector2 sizeRange = new Vector2(0.18f, 0.4f);
    [SerializeField] private Color color = new Color(0.85f, 0.92f, 1f, 0.45f);
    [SerializeField] private Vector2 drift = new Vector2(0.12f, 0.08f);
    [SerializeField] private float sway = 0.35f;

    [Header("Sorting")]
    [SerializeField, Range(0f, 1f)] private float frontShare = 0.15f;
    [SerializeField] private int backOrder = 1;
    [SerializeField] private int frontOrder = 9;

    [SerializeField] private int seed = 1;

    private class Mote
    {
        public SpriteRenderer Renderer;
        public Vector2 Origin;
        public float Age, Life, Speed, Phase, Alpha;
    }

    private readonly Stack<Mote> _free = new Stack<Mote>();
    private readonly List<Mote> _active = new List<Mote>();
    private System.Random _rng;
    private float _spawnTimer;

    private void Start()
    {
        if (motePrefab == null)
        {
            Debug.LogWarning("DustMotes: mote prefab is not assigned.", this);
            enabled = false;
            return;
        }

        _rng = new System.Random(seed);

        for (int i = 0; i < poolSize; i++)
        {
            SpriteRenderer sr = Instantiate(motePrefab, transform);
            sr.gameObject.SetActive(false);
            _free.Push(new Mote { Renderer = sr });
        }

        int alive = Mathf.RoundToInt((lifeRange.x + lifeRange.y) * 0.5f / Interval);
        for (int i = 0; i < alive; i++) Spawn(Next());
    }

    private float Interval => Mathf.Max(spawnInterval, 0.02f);
    private float Next() => (float)_rng.NextDouble();

    private void Update()
    {
        _spawnTimer += Time.deltaTime;
        while (_spawnTimer >= Interval)
        {
            _spawnTimer -= Interval;
            Spawn(0f);
        }

        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Mote m = _active[i];
            m.Age += Time.deltaTime;
            if (m.Age >= m.Life) Release(i);
            else Animate(m);
        }
    }

    private void Spawn(float ageFraction)
    {
        if (_free.Count == 0) return;
        Mote m = _free.Pop();

        m.Origin = new Vector2(Mathf.Lerp(areaMin.x, areaMax.x, Next()), Mathf.Lerp(areaMin.y, areaMax.y, Next()));
        m.Life = Mathf.Lerp(lifeRange.x, lifeRange.y, Next());
        m.Age = m.Life * ageFraction;
        m.Speed = Mathf.Lerp(0.6f, 1.4f, Next());
        m.Phase = Next() * Mathf.PI * 2f;
        m.Alpha = Mathf.Lerp(0.5f, 1f, Next());

        float size = Mathf.Lerp(sizeRange.x, sizeRange.y, Next());
        float spriteWidth = m.Renderer.sprite != null ? m.Renderer.sprite.bounds.size.x : 1f;
        m.Renderer.transform.localScale = Vector3.one * (size / spriteWidth);
        m.Renderer.sortingOrder = Next() < frontShare ? frontOrder : backOrder;

        _active.Add(m);
        Animate(m);
        m.Renderer.gameObject.SetActive(true);
    }

    private void Release(int index)
    {
        Mote m = _active[index];
        m.Renderer.gameObject.SetActive(false);

        int last = _active.Count - 1;
        _active[index] = _active[last];
        _active.RemoveAt(last);
        _free.Push(m);
    }

    private void Animate(Mote m)
    {
        Vector2 pos = m.Origin + drift * (m.Speed * m.Age);
        pos.x += Mathf.Sin(m.Age * 0.5f * m.Speed + m.Phase) * sway;
        m.Renderer.transform.position = new Vector3(pos.x, pos.y, 0f);

        float fade = Mathf.Clamp01(Mathf.Min(m.Age, m.Life - m.Age) / Mathf.Max(fadeSeconds, 0.01f));
        float twinkle = 0.75f + 0.25f * Mathf.Sin(m.Age * 1.3f * m.Speed + m.Phase);

        Color c = color;
        c.a = color.a * m.Alpha * fade * twinkle;
        m.Renderer.color = c;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube((areaMin + areaMax) * 0.5f, areaMax - areaMin);
    }
}