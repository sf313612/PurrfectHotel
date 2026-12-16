using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PurrfectHotel.Core;
using UnityEngine;
using UnityEngine.TestTools;

// Characterisation tests for the original single-cat loop (task 10.1).
// They describe how the game behaves today and must keep passing after the cat refactor.
public class SingleCatLoopTests
{
    GameObject playerObj;
    PlayerCarry carry;
    GameObject catObj;
    CatNeeds needs;
    CatMovement movement;
    GameObject comparisonCatObj;
    Sprite testSprite;

    [SetUp]
    public void SetUp()
    {
        playerObj = new GameObject("TestPlayer");
        playerObj.AddComponent<Rigidbody2D>();
        testSprite = Sprite.Create(
            Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        playerObj.AddComponent<SpriteRenderer>().sprite = testSprite;
        carry = playerObj.AddComponent<PlayerCarry>();

        // catLayer is a private serialized field, so open it up to all layers for the test.
        typeof(PlayerCarry)
            .GetField("catLayer", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(carry, (LayerMask)(~0));

        catObj = new GameObject("TestCat");
        catObj.AddComponent<CircleCollider2D>();
        needs    = catObj.AddComponent<CatNeeds>();
        movement = catObj.AddComponent<CatMovement>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(playerObj);
        Object.Destroy(catObj);
        if (comparisonCatObj != null) Object.Destroy(comparisonCatObj);
        Object.Destroy(testSprite);
    }

    // Same as pressing E: PlayerCarry only reads the keyboard in Update, so call its private method.
    void PressE()
    {
        typeof(PlayerCarry)
            .GetMethod("TryPickup", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(carry, null);
    }

    T MakeStation<T>() where T : Station
    {
        var go = new GameObject(typeof(T).Name);
        go.transform.position = new Vector3(10f, 0f, 0f);
        return go.AddComponent<T>();
    }

    [UnityTest]
    public IEnumerator PickUp_CarriesNearbyCat_AndStopsItsMovement()
    {
        yield return new WaitForFixedUpdate(); // let Physics2D see the new colliders

        PressE();

        Assert.AreSame(needs, carry.CarriedCat);
        Assert.IsFalse(movement.enabled);
        var catCollider = catObj.GetComponent<Collider2D>();
        Assert.IsFalse(catCollider.enabled);

        carry.ReleaseCatAt(playerObj.transform.position + Vector3.down * 1.2f);
        Assert.IsTrue(catCollider.enabled);
    }

    [UnityTest]
    public IEnumerator CarriedCatSprite_AlignsWithPlayerSpriteCenter()
    {
        var visual = new GameObject("CatVisual");
        visual.transform.SetParent(catObj.transform, false);
        visual.transform.localPosition = new Vector3(0.16f, -0.43f, 0f);
        var catRenderer = visual.AddComponent<SpriteRenderer>();
        catRenderer.sprite = testSprite;

        playerObj.transform.position = new Vector3(2f, 3f, 0f);
        catObj.transform.position = playerObj.transform.position;
        typeof(PlayerCarry)
            .GetField("carryOffset", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(carry, new Vector2(0f, -0.1f));

        yield return new WaitForFixedUpdate();
        PressE();
        typeof(PlayerCarry)
            .GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(carry, null);

        var playerRenderer = playerObj.GetComponent<SpriteRenderer>();
        Assert.That(catRenderer.bounds.center.x, Is.EqualTo(playerRenderer.bounds.center.x).Within(0.001f));
        Assert.That(catRenderer.bounds.center.y, Is.EqualTo(playerRenderer.bounds.center.y - 0.1f).Within(0.001f));
    }

    [UnityTest]
    public IEnumerator FoodStation_Feeds_ThenReleasesCatWhenFull()
    {
        var station = MakeStation<FoodStation>();
        yield return null; // CatNeeds.Start sets the initial hunger

        float before = needs.Hunger;
        station.StartInteraction(needs);

        Assert.IsTrue(station.IsProcessing);
        Assert.IsTrue(needs.IsBeingFed);
        Assert.IsFalse(movement.enabled);

        // Default feed rate is 20/s, so a full bar takes a few seconds at most.
        float timeout = 10f;
        while (station.IsProcessing && timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        Assert.IsFalse(station.IsProcessing);
        Assert.Greater(needs.Hunger, before);
        Assert.IsFalse(needs.IsBeingFed);
        Assert.IsTrue(movement.enabled);
    }

    [UnityTest]
    public IEnumerator CareStation_RestoresEnergy_WhileCatIsResting()
    {
        var station = MakeStation<CareStation>(); // default need type is Energy
        yield return null;

        float before = needs.Energy;
        station.StartInteraction(needs);

        Assert.IsTrue(needs.IsResting);

        yield return new WaitForSeconds(0.5f);

        Assert.Greater(needs.Energy, before);
    }

    [UnityTest]
    public IEnumerator CriticalHunger_AcceleratesEnergyDecay()
    {
        comparisonCatObj = new GameObject("ComparisonCat");
        var comparisonNeeds = comparisonCatObj.AddComponent<CatNeeds>();
        yield return null;

        needs.AddNeed(NeedType.Hunger, -45f);
        float criticalEnergyBefore = needs.Energy;
        float normalEnergyBefore = comparisonNeeds.Energy;

        yield return new WaitForSeconds(1f);

        float criticalEnergyLoss = criticalEnergyBefore - needs.Energy;
        float normalEnergyLoss = normalEnergyBefore - comparisonNeeds.Energy;
        Assert.Greater(criticalEnergyLoss, normalEnergyLoss);
    }

    [UnityTest]
    public IEnumerator Zoomies_SpendEnergyAndBoostRoamingMovement()
    {
        catObj.AddComponent<CatActor>();
        var waypoint = new GameObject("Waypoint");
        waypoint.transform.SetParent(catObj.transform);
        waypoint.transform.position = catObj.transform.position + Vector3.right * 100f;
        movement.SetWaypoints(new[] { waypoint.transform });

        yield return null;
        float energyBefore = needs.Energy;
        Vector3 positionBefore = catObj.transform.position;
        typeof(CatMovement).GetField("zoomiesTimer", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(movement, 0f);
        typeof(CatMovement).GetField("zoomiesChance", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(movement, 1f);

        yield return null;

        Assert.IsTrue(movement.IsZooming);
        Assert.Less(needs.Energy, energyBefore - 7.5f);
        Assert.Greater(catObj.transform.position.x - positionBefore.x, 1.5f * Time.deltaTime * 1.5f);
    }

    [Test]
    public void DayRun_ReportsFinishedAfterFinalHandover()
    {
        var run = new DayRun(new[] { new ScheduleEntry("cat", 0f, 1f) }, 1, 10f, 5f);
        run.Tick(0f, false);
        run.Tick(1f, false);

        Assert.AreEqual(SlotStatus.OwnerWaiting, run.StatusOf("cat"));
        Assert.IsTrue(run.TryHandover("cat"));

        var events = run.Tick(0f, false);
        Assert.AreEqual(1, events.Count);
        Assert.AreEqual(DayEventKind.Finished, events[0].Kind);
        Assert.AreEqual(0, run.Tick(0f, false).Count);
    }

    [UnityTest]
    public IEnumerator EarlyRelease_FreesCat_AndKeepsPartialProgress()
    {
        var station = MakeStation<FoodStation>();
        yield return null;

        float before = needs.Hunger;
        station.StartInteraction(needs);
        yield return new WaitForSeconds(0.3f);

        station.ReleaseEarly();

        Assert.IsFalse(station.IsProcessing);
        Assert.IsFalse(needs.IsBeingFed);
        Assert.IsTrue(movement.enabled);
        Assert.Greater(needs.Hunger, before);
        Assert.Less(needs.Hunger, needs.MaxHunger);
    }
}
