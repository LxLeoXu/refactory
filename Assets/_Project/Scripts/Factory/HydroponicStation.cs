using UnityEngine;

public sealed class HydroponicStation : TimedRecipeStation
{
    public Crop[] crops = {
        Batch("mushroom", 1, "mushroom", 3, 45),
        Batch("mushroom", 1, "biomass", 2, 30),
        Batch("biomass", 2, "nutrient_gel", 1, 60)
    };
    public Sprite growing;
    public string foodProcessorInputId = "nutrient_gel";
    public override Crop[] Recipes => crops;
    protected override Sprite ActiveSprite => growing;
}
