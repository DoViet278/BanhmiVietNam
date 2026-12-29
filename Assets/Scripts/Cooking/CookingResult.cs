namespace BanhMi
{
    /// <summary>Outcome of a player cooking action.</summary>
    public enum CookingResult
    {
        Success,
        /// <summary>The finished sandwich is being served; input is ignored.</summary>
        Locked,
        InvalidIngredient,
        OutOfStock,
        BreadRequired,
        /// <summary>Bread cannot be removed while fillings are on it.</summary>
        BreadInUse,
        PortionLimitReached,
        NotInSandwich,
        NoFillings
    }
}
