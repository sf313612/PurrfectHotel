using System.Collections.Generic;
using UnityEngine;

// Keeps one CatCardView per Active_Cat, stacked down the left side of the screen.
public class CatCardListView : MonoBehaviour
{
    const float Gap = 24f;

    Transform parent;
    GameConfig config;
    CatCardView.Artwork artwork;
    readonly List<CatCardView> cards = new List<CatCardView>();

    public int CardCount => cards.Count;

    public static CatCardListView Create(Transform parent, GameConfig config, CatCardView.Artwork artwork)
    {
        var rect = UiKit.Box(parent, "CatCards", 0, 0, 1920, 1080);
        var list = rect.gameObject.AddComponent<CatCardListView>();
        list.parent = rect;
        list.config = config;
        list.artwork = artwork;
        return list;
    }

    public void Add(CatActor cat)
    {
        if (cat == null || Find(cat) >= 0) return;
        cards.Add(CatCardView.Create(parent, cat, config, artwork));
        Layout();
    }

    public void Remove(CatActor cat)
    {
        int i = Find(cat);
        if (i < 0) return;
        Destroy(cards[i].gameObject);
        cards.RemoveAt(i);
        Layout();
    }

    public void RemoveById(string catId)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i].Cat != null && cards[i].Cat.Profile.id != catId) continue;
            Destroy(cards[i].gameObject);
            cards.RemoveAt(i);
            i--;
        }
        Layout();
    }

    public void Clear()
    {
        foreach (var card in cards)
            if (card != null) Destroy(card.gameObject);
        cards.Clear();
    }

    int Find(CatActor cat)
    {
        for (int i = 0; i < cards.Count; i++)
            if (cards[i].Cat == cat) return i;
        return -1;
    }

    void Layout()
    {
        float y = 540 - 130;
        foreach (var card in cards)
        {
            var rect = (RectTransform)card.transform;
            rect.anchoredPosition = new Vector2(-960 + 20 + CatCardView.Width / 2, y - card.Height / 2);
            y -= card.Height + Gap;
        }
    }
}
