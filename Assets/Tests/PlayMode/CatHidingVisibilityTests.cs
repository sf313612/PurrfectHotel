using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Task 24.1: the cat body must disappear while hiding (CatStatusView sits on the cat root, like the real prefab).
public class CatHidingVisibilityTests
{
    GameObject catObj;
    GameObject spotObj;
    Sprite sprite;

    [TearDown]
    public void TearDown()
    {
        if (catObj != null) Object.Destroy(catObj);
        if (spotObj != null) Object.Destroy(spotObj);
        if (sprite != null) Object.Destroy(sprite);
    }

    [UnityTest]
    public IEnumerator Hiding_DisablesVisuals_AndRevealRestoresThem()
    {
        sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);

        catObj = new GameObject("TestCat");
        catObj.AddComponent<CircleCollider2D>();
        catObj.AddComponent<CatNeeds>();
        catObj.AddComponent<CatMovement>();
        var actor = catObj.AddComponent<CatActor>();
        catObj.AddComponent<CatStatusView>(); // on the root, as in BuildCatPrefab

        var visuals = new GameObject("Visuals");
        visuals.transform.SetParent(catObj.transform, false);
        var body = visuals.AddComponent<SpriteRenderer>();
        body.sprite = sprite;
        yield return null;

        spotObj = new GameObject("Spot");
        var spot = spotObj.AddComponent<HidingSpot>();
        spot.route = new Transform[0];

        actor.BeginHiding(spot);
        Assert.AreEqual(CatState.Hiding, actor.State);
        Assert.IsTrue(body.enabled, "body stays visible while walking to the spot");

        typeof(CatActor)
            .GetMethod("OnArrivedAtSpot", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(actor, null);
        Assert.IsFalse(body.enabled);

        actor.Reveal();
        Assert.IsTrue(body.enabled);
    }
}
