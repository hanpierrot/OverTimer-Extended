using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PointerReceiver))]
public class Pawn : MonoBehaviour
{
    [SerializeField] private LayerMask pawnableLayers = ~0;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip pawnSound;

    private PointerReceiver receiver;
    private Vector3 _initialPosition;
    private PawnVfx _vfx;
    
    private void Awake()
    {
        receiver = GetComponent<PointerReceiver>();
        GetComponent<Collider2D>().isTrigger = true;
        GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        _initialPosition = transform.position;
        _vfx = GetComponent<PawnVfx>();
    }

    private void OnEnable()
    {
        receiver.DragStart += HandleDragStart;
        receiver.DragUpdate += HandleDragUpdate;
        receiver.DragEnd += HandleDragEnd;
    }

    private void OnDisable()
    {
        receiver.DragStart -= HandleDragStart;
        receiver.DragUpdate -= HandleDragUpdate;
        receiver.DragEnd -= HandleDragEnd;
        StopDragSound();
    }

    private void HandleDragStart(Vector2 worldPos)
    {
        if (audioSource == null || pawnSound == null) return;

        audioSource.clip = pawnSound;
        audioSource.loop = true;
        audioSource.Play();
    }

    private void StopDragSound()
    {
        if (audioSource == null) return;
        audioSource.Stop();
        audioSource.loop = false;
    }

    private void HandleDragUpdate(Vector2 worldPos)
    {
        transform.position = worldPos;
    }

    private void HandleDragEnd(Vector2 worldPos)
    {
        StopDragSound();
        transform.position = _initialPosition;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (((1 << other.gameObject.layer) & pawnableLayers) == 0) return;

        if (other.TryGetComponent(out IPawnable pawnable))
        {
            if (!pawnable.CanBePawned)
            {
                HintService.Instance?.Show(HintId.CannotPawn);
                return;
            }
            
            var binding = other.GetComponentInParent<ShopItemBinding>(true);
            if (binding != null && ShopService.Instance != null)
            {
                var shop = ShopService.Instance;
                int basis = shop.Ownership.Has(binding.ItemId) ? shop.Ownership.PawnBasis(binding.ItemId) : 0;
                int value = shop.Ownership.Has(binding.ItemId) ? shop.Ownership.MarkPawned(binding.ItemId) : 0;
                if (value <= 0)
                {
                    if (HintService.Instance != null) HintService.Instance.Show(HintId.CannotPawn);
                    return;
                }
                MoneyService.Instance.Add(value, "pawn");
                if (pawnable is IRestorable) shop.RecordPawn(binding.ItemId, basis);
                if (_vfx != null) _vfx.Play(other.gameObject, value);
                pawnable.OnPawned();
                AudioService.Play(SfxId.PawnSell);
                ShowFirstPawnHint();
                return;
            }

            if (other.TryGetComponent(out CardItem card) && card.IsDebuffActive)
            {
                int fee = GameManager.Instance.GameConfig.debuffDismissFee;
                if (fee > 0 && !MoneyService.Instance.TrySpend(fee, "debuff dismiss"))
                {
                    if (HintService.Instance != null) HintService.Instance.Show(HintId.DebuffDismissCost, fee);
                    card.Relocate();
                    return;
                }
            }

            MoneyService.Instance.Add(pawnable.PawnValue, "pawn");
            if (_vfx != null) _vfx.Play(other.gameObject, pawnable.PawnValue);
            pawnable.OnPawned();
            AudioService.Play(SfxId.PawnSell);
            ShowFirstPawnHint();
        }
    }
    private static void ShowFirstPawnHint()
    {
        if (HintService.Instance != null) HintService.Instance.ShowOnce(HintId.FirstPawn);
    }
}
