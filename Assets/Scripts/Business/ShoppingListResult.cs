namespace BanhMi
{
    /// <summary>How far the automatic shopping list came.</summary>
    public enum ShoppingListResult
    {
        Covered,
        NotEnoughMoney,
        /// <summary>The storage is too small for the whole day. The rest can be bought between two customers.</summary>
        StorageFull
    }
}
