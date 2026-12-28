using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// The "+N arrows" popup. Pops in just below the HUD arrow pill, then rises into it and
/// shrinks away, so the gain reads as landing in the quiver. Built by Archer/UI/4 (HUDBuilder);
/// it used to be a legacy-Text Animator prefab parked where the old arrow counter was.
/// </summary>
public class ArrowVFXData : MonoBehaviour
{
    public const float PopDuration = 0.2f;
    public const float HoldDuration = 0.35f;
    public const float FlyDuration = 0.3f;

    public TextMeshProUGUI label;
    [Tooltip("Canvas units below the pill centre where the popup first appears.")]
    public float dropBelow = 150f;

    private VFXHandler VFXHandler;
    private Sequence sequence;
    private CanvasGroup group;

    public void Init(VFXHandler handler, int arrowCount)
    {
        VFXHandler = handler;
        SetArrowData(arrowCount);
    }

    public void SetArrowData(int count)
    {
        label.text = "+" + count;
    }

    /// <summary>pillLocalPosition is the pill centre in this object's parent (canvas) space.</summary>
    public void Play(Vector3 pillLocalPosition)
    {
        if (group == null) group = GetComponent<CanvasGroup>();

        sequence?.Kill();
        transform.localPosition = pillLocalPosition + Vector3.down * dropBelow;
        transform.localScale = Vector3.zero;
        if (group != null) group.alpha = 1f;

        sequence = DOTween.Sequence()
            .Append(transform.DOScale(1.2f, PopDuration).SetEase(Ease.OutBack))
            .Append(transform.DOScale(1f, HoldDuration).SetEase(Ease.OutQuad))
            .Append(transform.DOLocalMove(pillLocalPosition, FlyDuration).SetEase(Ease.InQuad))
            .Join(transform.DOScale(0.4f, FlyDuration).SetEase(Ease.InQuad));
        if (group != null)
            sequence.Join(group.DOFade(0f, FlyDuration).SetEase(Ease.InQuad));

        // Same reasoning as ScoreVFXData: the popup lives under HUD Canvas, which is hidden on
        // pause / game over (a rewarded revive grants +5 while it is hidden). Pause with it and
        // resume when shown, so the popup still finishes and returns to the pool.
        sequence.SetLink(gameObject, LinkBehaviour.PauseOnDisablePlayOnEnable)
            .OnComplete(DisableObject);
    }

    public void DisableObject()
    {
        if (VFXHandler != null)
            VFXHandler.ReturnObjectVFXToPool(gameObject);
    }
}
