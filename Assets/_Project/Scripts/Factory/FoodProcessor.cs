using UnityEngine;

public sealed class FoodProcessor : TimedRecipeStation
{
    // One processor per base. Independent of the GameObject name and placement.
    public const string SaveId = "factory:food_processor:01";

    public Crop[] recipes = {
        Batch("mushroom", 2, "energy_bar", 1, 15, "process_"),
        Batch("biomass", 2, "food_ration", 1, 30, "process_"),
        Batch("nutrient_gel", 2, "nutrient_pack", 1, 60, "process_")
    };

    public override Crop[] Recipes => recipes;
    public Sprite processing;
    protected override Sprite ActiveSprite => processing;
    protected override Color WorkingColor => new Color(1f, 0.46f, 0.08f);
}
