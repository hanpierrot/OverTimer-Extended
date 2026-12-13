using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class ClickFeedbackService : MonoBehaviour
{
    public static ClickFeedbackService Instance { get; private set; }

    [Header("Art")]
    [SerializeField] private SpriteRenderer partPrefab;

    [Header("Pool")]
    [SerializeField, Range(1, 20)] private int poolSize = 6;

    [Header("Look (size measured in the Room view)")]
    [SerializeField] private Color color = new Color(0.85f, 0.93f, 1f, 1f);
    [SerializeField] private float seconds = 0.3f;
    [SerializeField] private float ringDiameter = 1.6f;
    [SerializeField, Range(0, 12)] private int sparkCount = 5;
    [SerializeField] private float sparkDistance = 1.2f;
    [SerializeField] private float sparkSize = 0.45f;
    [SerializeField] private float referenceViewSize = 14f;
    [SerializeField] private int sortingOrder = 20;

    private class Ripple
    {
        public Transform Root;
        public SpriteRenderer Ring;
        public SpriteRenderer[] Sparks;
    }

    private readonly Stack<Ripple> _free = new Stack<Ripple>();
    private readonly System.Random _rng = new System.Random();
    private Camera _camera;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        _camera = Camera.main;
        if (partPrefab == null)
        {
            Debug.LogWarning("ClickFeedbackService: part prefab is not assigned.", this);
            return;
        }

        for (int i = 0; i < poolSize; i++) _free.Push(Create());
    }

    private void OnDestroy() => DOTween.Kill(this);

    public void PlayAt(Vector2 worldPos)
    {
        if (_free.Count == 0) return;
        Ripple r = _free.Pop();

        float viewScale = _camera != null ? _camera.orthographicSize / referenceViewSize : 1f;
        r.Root.position = new Vector3(worldPos.x, worldPos.y, 0f);
        r.Root.localScale = Vector3.one * viewScale;
        r.Root.gameObject.SetActive(true);

        Sequence s = DOTween.Sequence().SetId(this).SetUpdate(true);

        float ringUnit = r.Ring.sprite.bounds.size.x;
        r.Ring.transform.localScale = Vector3.one * (ringDiameter * 0.25f / ringUnit);
        r.Ring.color = color;
        s.Join(r.Ring.transform.DOScale(ringDiameter / ringUnit, seconds).SetEase(Ease.OutCubic));
        s.Join(r.Ring.DOFade(0f, seconds).SetEase(Ease.InQuad));

        float turn = (float)_rng.NextDouble() * 360f;
        for (int i = 0; i < r.Sparks.Length; i++)
        {
            SpriteRenderer spark = r.Sparks[i];
            float angle = (turn + i * 360f / r.Sparks.Length) * Mathf.Deg2Rad;
            var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            float reach = sparkDistance * Mathf.Lerp(0.7f, 1.2f, (float)_rng.NextDouble());

            spark.transform.localPosition = Vector3.zero;
            spark.transform.localScale = Vector3.one * (sparkSize / spark.sprite.bounds.size.x);
            spark.color = color;
            s.Join(spark.transform.DOLocalMove(direction * reach, seconds).SetEase(Ease.OutCubic));
            s.Join(spark.transform.DOScale(0f, seconds).SetEase(Ease.InQuad));
        }

        s.OnComplete(() =>
        {
            r.Root.gameObject.SetActive(false);
            _free.Push(r);
        });
    }

    private Ripple Create()
    {
        var root = new GameObject("ClickRipple").transform;
        root.SetParent(transform, false);

        var ripple = new Ripple { Root = root, Ring = CreatePart(root), Sparks = new SpriteRenderer[sparkCount] };
        ripple.Ring.sprite = BilliardsArt.Ring(24, 2);
        for (int i = 0; i < sparkCount; i++) ripple.Sparks[i] = CreatePart(root);

        root.gameObject.SetActive(false);
        return ripple;
    }

    private SpriteRenderer CreatePart(Transform parent)
    {
        SpriteRenderer part = Instantiate(partPrefab, parent);
        part.sortingOrder = sortingOrder;
        return part;
    }
}