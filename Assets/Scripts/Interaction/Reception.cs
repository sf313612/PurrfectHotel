using System;
using PurrfectHotel.Core;
using UnityEngine;
// Hotel reception: the player hands a cat back to its waiting owner here.
// DayController calls Bind each day and listens to CatHandedOver.
public class Reception : Station
{
    [SerializeField] Transform spawnPoint;    // where CatSpawner places new cats
    [SerializeField] Transform ownerAnchor;   // where the owner view is shown
    [SerializeField] Sprite heartSprite;
    [SerializeField] Sprite confettiSprite;
    [SerializeField] float effectSeconds = 1.5f;

    DayRun run;
    RewardConfig rewards;

    public Transform SpawnPoint => spawnPoint;
    public Transform OwnerAnchor => ownerAnchor;
    public override bool IsProcessing => false;
    public override string Prompt => "Hand over cat";

    // actor, owner thank-you message, comfort, coins, stars
    public event Action<CatActor, string, float, int, int> CatHandedOver;

    public void Bind(DayRun dayRun, RewardConfig rewardConfig)
    {
        run = dayRun;
        rewards = rewardConfig;
    }

    public override bool CanAccept(CatNeeds cat)
    {
        var actor = cat.GetComponent<CatActor>();
        if (run == null || actor == null || actor.Profile == null) return false;
        return run.StatusOf(actor.Profile.id) == SlotStatus.OwnerWaiting;
    }

    public override void StartInteraction(CatNeeds cat)
    {
        var actor = cat.GetComponent<CatActor>();
        string id = actor.Profile.id;
        float comfort = cat.Comfort;
        if (!run.TryHandover(id)) return;

        int coins = RewardCalculator.CatCoins(comfort, rewards);
        int stars = RewardCalculator.CatStars(comfort, rewards);
        CatHandedOver?.Invoke(actor, actor.Profile.thankYouMessage, comfort, coins, stars);

        SpawnEffect(heartSprite, new Vector3(0f, 0.6f, 0f));
        SpawnEffect(confettiSprite, new Vector3(0f, 1.2f, 0f));
        if (AudioSystem.Instance != null) AudioSystem.Instance.Play(SfxId.Reward);
        actor.RemoveFromHotel();
    }

    void SpawnEffect(Sprite sprite, Vector3 offset)
    {
        if (sprite == null) return;
        var go = new GameObject(sprite.name + "Effect");
        go.transform.position = (ownerAnchor != null ? ownerAnchor.position : transform.position) + offset;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 50;
        Destroy(go, effectSeconds);
    }
}
