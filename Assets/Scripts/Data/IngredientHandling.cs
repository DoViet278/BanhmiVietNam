namespace BanhMi
{
    /// <summary>How the player physically works with an ingredient.</summary>
    public enum IngredientHandling
    {
        /// <summary>Dragged onto the bread and left where it is dropped.</summary>
        Place,
        /// <summary>Put in the oven, then on the board.</summary>
        Bread,
        /// <summary>Picked up with the butter knife and spread.</summary>
        SpreadWithKnife,
        /// <summary>Squeezed from its bottle along the drag path.</summary>
        Squeeze,
        /// <summary>Cut into slices first; the slices are a separate ingredient.</summary>
        CutFirst
    }
}
