namespace BanhMi
{
    /// <summary>Moments that can have a sound. <see cref="SoundLibrary"/> says which one. New values go at the end.</summary>
    public enum GameSound
    {
        // Cooking
        PickUp,
        Place,
        Remove,
        OvenStart,
        ToastReady,
        ToastBurnt,
        KnifeLoad,
        Spread,
        SqueezeSauce,
        Cut,
        CutMissed,
        OvenLoop,

        // Result of an order
        ScoreExcellent,
        ScoreGood,
        ScoreAverage,
        ScorePoor,
        Star,
        Coins,

        // Customers and the day
        CustomerArrive,
        CustomerHappy,
        CustomerSad,
        DayOpen,
        DayEnd,

        // Interface
        ButtonTap,
        WindowOpen,
        WindowClose,
        Error,
        Purchase,
        Notice,

        // Rewards
        RecipeUnlocked,
        LevelUp,
        Upgrade,
        MissionDone,
        RegularFriend,
        EventAnnounced
    }
}
