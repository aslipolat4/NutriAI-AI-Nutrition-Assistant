namespace NutriAI.API.Models
{
    public class NutritionEntry
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public DateTime Date { get; set; }
        public string FoodName { get; set; } = "";
        public double Calories { get; set; }
        public double ProteinG { get; set; }
        public double CarbsG { get; set; }
        public double FatG { get; set; }
        public double SugarG { get; set; }
        public double SaltG { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class WaterEntry
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public DateTime Date { get; set; }
        public int AmountMl { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class AddFoodEntryRequest
    {
        public int UserId { get; set; }
        public string? Date { get; set; }
        public string FoodName { get; set; } = "";
        public double Calories { get; set; }
        public double ProteinG { get; set; }
        public double CarbsG { get; set; }
        public double FatG { get; set; }
        public double SugarG { get; set; }
        public double SaltG { get; set; }
    }

    public class AddWaterEntryRequest
    {
        public int UserId { get; set; }
        public string? Date { get; set; }
        public int AmountMl { get; set; }
    }

    public class FoodLookupRequest
    {
        public string FoodName { get; set; } = "";
        public double WeightGrams { get; set; }
    }
}