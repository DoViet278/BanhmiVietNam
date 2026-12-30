using System;
using System.Collections.Generic;

namespace BanhMi
{
    /// <summary>One judged aspect of a sandwich.</summary>
    [Serializable]
    public class QualityCriterion
    {
        public QualityCriterionId id;
        public string name;
        public float weight;
        /// <summary>0..100. Meaningless while <see cref="applicable"/> is false.</summary>
        public int score;
        /// <summary>False when the order did not need it or nothing was measured.</summary>
        public bool applicable;
    }

    /// <summary>A single observation, good or bad, that explains a score.</summary>
    [Serializable]
    public class QualityFinding
    {
        public FeedbackCode code;
        public QualityCriterionId criterion;
        public bool positive;
        /// <summary>Empty when no single ingredient is meant.</summary>
        public string ingredientId = string.Empty;
        /// <summary>For use inside a sentence.</summary>
        public string ingredientName = string.Empty;
        public int actual;
        public int expected;
    }

    /// <summary>What the customer pays, split by reason. All amounts in VND.</summary>
    [Serializable]
    public struct OrderReward
    {
        /// <summary>Selling price of the recipe.</summary>
        public int price;
        /// <summary>Price after deductions for wrong fillings.</summary>
        public int basePayment;
        public int qualityBonus;
        public int specialBonus;
        /// <summary>From a customer who knows the shop well.</summary>
        public int loyaltyBonus;
        /// <summary>From the events of the day.</summary>
        public int eventBonus;

        public int Bonus => qualityBonus + specialBonus + loyaltyBonus + eventBonus;
        public int Total => basePayment + Bonus;
    }

    /// <summary>
    /// Everything there is to know about one finished order. Plain serializable data: it is shown on the
    /// result screen, written to the save file and passed on with the order-completed event.
    /// </summary>
    [Serializable]
    public class QualityEvaluationResult
    {
        public int orderId;
        public int day;
        public string customerId;
        public string recipeId;
        public int score;
        public QualityRating rating;
        public CustomerMood mood;
        /// <summary>All criteria, also those that did not apply.</summary>
        public List<QualityCriterion> criteria = new List<QualityCriterion>();
        public List<QualityFinding> mistakes = new List<QualityFinding>();
        public List<string> positiveFeedback = new List<string>();
        public List<string> negativeFeedback = new List<string>();
        public string customerComment;
        public float completionSeconds;
        public OrderReward reward;

        public bool IsSatisfied => mood == CustomerMood.Happy;

        /// <summary>The criterion, or null when it is not configured.</summary>
        public QualityCriterion GetCriterion(QualityCriterionId id) => criteria.Find(item => item.id == id);
    }
}
