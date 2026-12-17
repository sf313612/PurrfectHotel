using UnityEngine;

public class CareStation : Station
{
    [SerializeField] NeedType needType = NeedType.Energy;
    [SerializeField] float restoreRate = 20f;
    [SerializeField] Transform sitPoint;
    [SerializeField, Min(0f)] float hopHeight;

    public float Progress { get; private set; }
    public override bool IsProcessing => activeCat != null;

    CatNeeds activeCat;
    float playTime;
    CatActor activeActor;   // null for the tutorial cat

    public override string Prompt => needType == NeedType.Affection ? "Play with cat" : "Rest cat";

    public override bool CanAccept(CatNeeds cat) => !IsProcessing;

    public override void StartInteraction(CatNeeds cat)
    {
        activeCat = cat;
        Progress = cat.GetNeedRatio(needType);
        playTime = 0f;

        cat.SetProcessing(needType, true);
        activeActor = cat.GetComponent<CatActor>();
        if (activeActor != null) activeActor.EnterStation(this);
        else cat.GetComponent<CatMovement>().enabled = false;

        if (sitPoint != null)
            cat.transform.position = sitPoint.position;
    }

    void Update()
    {
        if (!IsProcessing) return;

        activeCat.AddNeed(needType, restoreRate * Time.deltaTime);
        Progress = activeCat.GetNeedRatio(needType);

        if (Progress >= 1f)
        {
            AudioSystem.Instance?.Play(SfxId.CareDone);
            ReleaseCat();
            return;
        }

        if (hopHeight > 0f && sitPoint != null)
        {
            playTime += Time.deltaTime;
            float hop = Mathf.Abs(Mathf.Sin(playTime * 6f)) * hopHeight;
            activeCat.transform.position = sitPoint.position + Vector3.up * hop;
        }
    }

    public void ReleaseCat()
    {
        if (activeCat == null) return;
        if (hopHeight > 0f && sitPoint != null)
            activeCat.transform.position = sitPoint.position;
        activeCat.SetProcessing(needType, false);
        if (activeActor != null) activeActor.ExitStation();
        else activeCat.GetComponent<CatMovement>().enabled = true;
        activeCat = null;
        activeActor = null;
        Progress = 0f;
    }

    public override void ReleaseEarly() => ReleaseCat();
}
