using UnityEngine;
using UnityEngine.UI;

public class HungerUI : MonoBehaviour
{
    [SerializeField] CatNeeds cat;
    [SerializeField] Slider   hungerSlider;
    [SerializeField] Image    fillImage;
    [SerializeField] Text     percentageText;   // wired to the "100%" label in the cat card

    void Update()
    {
        if (cat == null || hungerSlider == null) return;

        float ratio = cat.Hunger / cat.MaxHunger;
        hungerSlider.value = ratio;

        if (fillImage != null)
            fillImage.color = Color.Lerp(Color.red, new Color(0.2f, 0.75f, 0.3f), ratio);

        if (percentageText != null)
            percentageText.text = $"{Mathf.RoundToInt(ratio * 100)}%";
    }
}
