namespace BanhMi
{
    public enum CookingStepKind { None, PlaceBread, Toast, WaitForToast, TakeBreadOut, Spread, Place, FetchCucumber, Cut, Serve, Served }

    /// <summary>What the player should do next, for the hint line and the tutorial.</summary>
    public readonly struct CookingStep
    {
        public CookingStepKind Kind { get; }
        public string Text { get; }
        /// <summary>The ingredient involved, or null.</summary>
        public IngredientData Ingredient { get; }

        public CookingStep(CookingStepKind kind, string text, IngredientData ingredient = null)
        {
            Kind = kind;
            Text = text;
            Ingredient = ingredient;
        }
    }
}
