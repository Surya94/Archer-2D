using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArrowAddingVFXHandler : VFXHandler
{
    // The HUD arrow pill - the popup rises into it. Wired by Archer/UI/4 (HUDBuilder).
    public RectTransform arrowTarget;

    public override void Init()
    {
        SignalManager.Instance.AddObserver<OnAddArrows>(OnAddArrows);
        base.Init();
    }

    public override void Dinit()
    {
        // Null-conditional: Singleton.Instance returns null once applicationIsQuitting
        // is set, and Dinit now genuinely runs on destroy (the base class callback used
        // to be misspelled OnDestory and never fired).
        SignalManager.Instance?.RemoveObserver<OnAddArrows>(OnAddArrows);
        base.Dinit();
    }

    private void OnAddArrows(OnAddArrows signalData)
    {
        if (signalData == null || signalData.arrowsToGive <= 0)
            return;

        GameObject spawnedObject = GetUnusedObject();
        ArrowVFXData vfxData = spawnedObject.GetComponent<ArrowVFXData>();
        vfxData.Init(this, signalData.arrowsToGive);

        // The popup is a direct child of the canvas, so the pill centre converted into canvas
        // space is where it lands. Without a target it plays in place.
        Vector3 target = spawnedObject.transform.localPosition;
        if (arrowTarget != null)
            target = canvas.transform.InverseTransformPoint(arrowTarget.TransformPoint(arrowTarget.rect.center));
        target.z = 0f;

        // Drawn above the other popups, so a streak's +1 isn't hidden behind a score popup.
        spawnedObject.transform.SetAsLastSibling();
        vfxData.Play(target);
    }
}
