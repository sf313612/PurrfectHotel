using UnityEngine;
using UnityEngine.UI;

public class HungerUI : MonoBehaviour
{
    [SerializeField] CatNeeds cat;

    [Header("Hunger")]
    [SerializeField] Slider hungerSlider;
    [SerializeField] Image  fillImage;
    [SerializeField] Text   percentageText;
    [SerializeField] Color  hungerColor = new Color(0.573f, 0.616f, 0.282f); // #929D48 оливково-зелений

    [Header("Energy")]
    [SerializeField] Slider energySlider;
    [SerializeField] Image  energyFillImage;
    [SerializeField] Text   energyPercentageText;
    [SerializeField] Color  energyColor = new Color(0.533f, 0.741f, 0.761f); // #88BDC2 блакитний

    [Header("Affection")]
    [SerializeField] Slider affectionSlider;
    [SerializeField] Image  affectionFillImage;
    [SerializeField] Text   affectionPercentageText;
    [SerializeField] Color  affectionColor = new Color(0.933f, 0.616f, 0.518f); // #EE9D84 персиково-рожевий

    [Header("Low Warning")]
    [SerializeField] bool  tintWhenLow = false;
    [SerializeField] Color lowColor = new Color(0.84f, 0.36f, 0.32f);

    void Update()
    {
        if (cat == null) return;

        UpdateBar(cat.Hunger, cat.MaxHunger, hungerSlider, fillImage, percentageText, hungerColor);
        UpdateBar(cat.Energy, cat.MaxEnergy, energySlider, energyFillImage, energyPercentageText, energyColor);
        UpdateBar(cat.Affection, cat.MaxAffection, affectionSlider, affectionFillImage, affectionPercentageText, affectionColor);
    }

    void UpdateBar(float current, float max, Slider slider, Image fill, Text label, Color healthyColor)
    {
        if (slider == null || max <= 0f) return;

        float ratio = current / max;
        slider.value = ratio;

        if (fill != null)
            fill.color = tintWhenLow ? Color.Lerp(lowColor, healthyColor, ratio) : healthyColor;

        if (label != null)
            label.text = $"{Mathf.RoundToInt(ratio * 100)}%";
    }
}