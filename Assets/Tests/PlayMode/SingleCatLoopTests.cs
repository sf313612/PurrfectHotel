using System.Collections;
using System.Reflection;
using NUnit.Framework;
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

    [SetUp]
    public void SetUp()
    {
        playerObj = new GameObject("TestPlayer");
        playerObj.AddComponent<Rigidbody2D>();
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
