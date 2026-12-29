namespace BanhMi
{
    // Values are written to the save file: add new ones at the end, never renumber.

    public enum QualityCriterionId
    {
        IngredientAccuracy = 0,
        Quantity = 1,
        Toasting = 2,
        Butter = 3,
        Pate = 4,
        Sauce = 5,
        Vegetables = 6,
        Placement = 7,
        Time = 8
    }

    public enum QualityRating { Poor = 0, Average = 1, Good = 2, Excellent = 3 }

    public enum CustomerMood { Unhappy = 0, Neutral = 1, Happy = 2 }

    /// <summary>What was noticed about a sandwich. The texts are in <see cref="QualityFeedbackData"/>.</summary>
    public enum FeedbackCode
    {
        AllIngredientsRight = 0,
        QuantitiesRight = 1,
        ToastPerfect = 2,
        SpreadExcellent = 3,
        CutsGood = 5,
        PlacementNeat = 6,
        ServiceFast = 7,

        IngredientMissing = 100,
        IngredientUnwanted = 101,
        TooFew = 102,
        TooMany = 103,
        BreadRaw = 110,
        BreadClearlyUnder = 111,
        BreadSlightlyUnder = 112,
        BreadSlightlyOver = 113,
        BreadBurnt = 114,
        SpreadAlmostNone = 120,
        SpreadThin = 121,
        SpreadSlightlyThin = 122,
        SpreadUneven = 123,
        SpreadTooMuch = 124,
        CutsTooThin = 130,
        CutsTooThick = 131,
        PiecesOutside = 140,
        PiecesPiled = 141,
        PiecesNarrow = 142,
        ServiceSlow = 150,
        PatienceExpired = 151
    }

    /// <summary>Result of the time in the oven.</summary>
    public enum ToastQuality { Raw, ClearlyUnder, SlightlyUnder, Perfect, SlightlyOver, Burnt }

    public enum CutQuality { Good, TooThin, TooThick, MuchTooThin, MuchTooThick }

    public enum ServiceSpeed { Fast, Normal, Slow, Expired }
}
