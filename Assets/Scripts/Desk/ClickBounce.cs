using System;
using DG.Tweening;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PointerReceiver))]
public class ClickBounce : MonoBehaviour
{
    [SerializeField, Range(0f, 0.3f)] private float squash = 0.08f;
    [SerializeField, Range(1f, 1.3f)] private float liftedScale = 1.06f;
    [SerializeField] private float squashSeconds = 0.07f;
    [SerializeField] private float settleSeconds = 0.22f;
    [SerializeField] private float openDelay = 0.18f;

    private PointerReceiver _receiver;
    private Vector3 _restScale;
    private Tween _tween;
    private Tween _pending;

    private void Awake()
    {
        _receiver = GetComponent<PointerReceiver>();
        _restScale = transform.localScale;
    }

    private void OnEnable()
    {
        _receiver.ClickDown += HandleClick;
        _receiver.DragStart += HandleDragStart;
        _receiver.DragEnd += HandleDragEnd;
    }

    private void OnDisable()
    {
        CancelPending();
        _receiver.ClickDown -= HandleClick;
        _receiver.DragStart -= HandleDragStart;
        _receiver.DragEnd -= HandleDragEnd;

        if (_tween != null) _tween.Kill();
        transform.localScale = _restScale;
    }

    private void HandleClick(Vector2 worldPos) => Squash();
    private void HandleDragEnd(Vector2 worldPos) => Squash();

    private void HandleDragStart(Vector2 worldPos)
    {
        if (_tween != null) _tween.Kill();
        _tween = transform.DOScale(_restScale * liftedScale, 0.12f)
            .SetEase(Ease.OutQuad)
            .SetTarget(this)
            .SetUpdate(true);
    }

    private void Squash()
    {
        if (_tween != null) _tween.Kill();
        var flat = new Vector3(_restScale.x * (1f + squash), _restScale.y * (1f - squash), _restScale.z);

        _tween = DOTween.Sequence()
            .Append(transform.DOScale(flat, squashSeconds).SetEase(Ease.OutQuad))
            .Append(transform.DOScale(_restScale, settleSeconds).SetEase(Ease.OutBack, 3f))
            .SetTarget(this)
            .SetUpdate(true);
    }

    public static void Then(Component target, Action open)
    {
        if (target.TryGetComponent(out ClickBounce bounce)) bounce.Delay(open);
        else open();
    }

    private void Delay(Action open)
    {
        if (_pending != null) return;

        InputGate.Add();
        _pending = DOVirtual.DelayedCall(openDelay, () =>
        {
            _pending = null;
            InputGate.Remove();
            if (!GameManager.Instance.IsGameOver) open();
        });
    }

    private void CancelPending()
    {
        if (_pending == null) return;
        _pending.Kill();
        _pending = null;
        InputGate.Remove();
    }
}