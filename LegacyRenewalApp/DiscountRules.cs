namespace LegacyRenewalApp;

public interface IDiscountRule
    {
        (decimal DiscountAmount, string Note) Calculate(Customer customer, SubscriptionPlan plan, int seatCount, decimal baseAmount, bool useLoyaltyPoints);
    }

    public class SegmentDiscountRule : IDiscountRule
    {
        public (decimal DiscountAmount, string Note) Calculate(Customer c, SubscriptionPlan p, int s, decimal baseAmt, bool usePts)
        {
            if (c.Segment == "Silver") return (baseAmt * 0.05m, "silver discount; ");
            if (c.Segment == "Gold") return (baseAmt * 0.10m, "gold discount; ");
            if (c.Segment == "Platinum") return (baseAmt * 0.15m, "platinum discount; ");
            if (c.Segment == "Education" && p.IsEducationEligible) return (baseAmt * 0.20m, "education discount; ");
            return (0m, string.Empty);
        }
    }

    public class LoyaltyDiscountRule : IDiscountRule
    {
        public (decimal DiscountAmount, string Note) Calculate(Customer c, SubscriptionPlan p, int s, decimal baseAmt, bool usePts)
        {
            if (c.YearsWithCompany >= 5) return (baseAmt * 0.07m, "long-term loyalty discount; ");
            if (c.YearsWithCompany >= 2) return (baseAmt * 0.03m, "basic loyalty discount; ");
            return (0m, string.Empty);
        }
    }

    public class TeamSizeDiscountRule : IDiscountRule
    {
        public (decimal DiscountAmount, string Note) Calculate(Customer c, SubscriptionPlan p, int s, decimal baseAmt, bool usePts)
        {
            if (s >= 50) return (baseAmt * 0.12m, "large team discount; ");
            if (s >= 20) return (baseAmt * 0.08m, "medium team discount; ");
            if (s >= 10) return (baseAmt * 0.04m, "small team discount; ");
            return (0m, string.Empty);
        }
    }

    public class LoyaltyPointsDiscountRule : IDiscountRule
    {
        public (decimal DiscountAmount, string Note) Calculate(Customer c, SubscriptionPlan p, int s, decimal baseAmt, bool usePts)
        {
            if (usePts && c.LoyaltyPoints > 0)
            {
                int pointsToUse = c.LoyaltyPoints > 200 ? 200 : c.LoyaltyPoints;
                return (pointsToUse, $"loyalty points used: {pointsToUse}; ");
            }
            return (0m, string.Empty);
        }
    }