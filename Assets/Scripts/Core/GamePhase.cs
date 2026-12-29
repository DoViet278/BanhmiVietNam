namespace BanhMi
{
    /// <summary>The three parts of a business day.</summary>
    public enum GamePhase
    {
        /// <summary>Before opening: buying ingredients.</summary>
        Preparing,
        /// <summary>Customers are being served.</summary>
        Open,
        /// <summary>Closed, looking at the day's result.</summary>
        Report
    }
}
