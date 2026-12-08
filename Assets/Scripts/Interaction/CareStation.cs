using UnityEngine;

public class CareStation : Station
{
    [SerializeField] NeedType needType = NeedType.Energy;
    [SerializeField] float restoreRate = 20f;
    [SerializeField] Transform sitPoint;

    public float Progress { get; private set; }
    public override bool IsProcessing => activeCat != null;

    CatNeeds activeCat;

    public override bool CanAccept(CatNeeds cat) => !IsProcessing;

    public override void StartInteraction(CatNeeds cat)
    {
        activeCat = cat;
        Progress = cat.GetNeedRatio(needType);

        cat.SetProcessing(needType, true);
        cat.GetComponent<CatMovement>().enabled = false;

        if (sitPoint != null)
            cat.transform.position = sitPoint.position;
    }

    void Update()
    {
        if (!IsProcessing) return;

        activeCat.AddNeed(needType, restoreRate * Time.deltaTime);
        Progress = activeCat.GetNeedRatio(needType);

        if (Progress >= 1f)
            ReleaseCat();
    }

    public void ReleaseCat()
    {
        if (activeCat == null) return;
        activeCat.SetProcessing(needType, false);
        activeCat.GetComponent<CatMovement>().enabled = true;
        activeCat = null;
        Progress = 0f;
    }

    public override void ReleaseEarly() => ReleaseCat();
}