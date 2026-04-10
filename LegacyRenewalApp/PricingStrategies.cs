namespace LegacyRenewalApp;

// --- STRATEGIE PŁATNOŚCI ---
    public interface IPaymentFeeStrategy
    {
        bool AppliesTo(string paymentMethod);
        (decimal Fee, string Note) CalculateFee(decimal amountToFee);
    }

    public class CardPaymentStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "CARD";
        public (decimal Fee, string Note) CalculateFee(decimal amount) => (amount * 0.02m, "card payment fee; ");
    }

    public class BankTransferPaymentStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "BANK_TRANSFER";
        public (decimal Fee, string Note) CalculateFee(decimal amount) => (amount * 0.01m, "bank transfer fee; ");
    }

    public class PayPalPaymentStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "PAYPAL";
        public (decimal Fee, string Note) CalculateFee(decimal amount) => (amount * 0.035m, "paypal fee; ");
    }

    public class InvoicePaymentStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "INVOICE";
        public (decimal Fee, string Note) CalculateFee(decimal amount) => (0m, "invoice payment; ");
    }

    // --- STRATEGIE PODATKOWE ---
    public interface ITaxStrategy
    {
        bool AppliesTo(string country);
        decimal GetTaxRate();
    }

    public class SpecificCountryTaxStrategy : ITaxStrategy
    {
        private readonly string _country;
        private readonly decimal _rate;
        public SpecificCountryTaxStrategy(string country, decimal rate) { _country = country; _rate = rate; }
        public bool AppliesTo(string country) => country == _country;
        public decimal GetTaxRate() => _rate;
    }

    public class DefaultTaxStrategy : ITaxStrategy
    {
        public bool AppliesTo(string country) => true; // Fallback
        public decimal GetTaxRate() => 0.20m;
    }

    // --- STRATEGIE WSPARCIA PREMIUM ---
    public interface ISupportFeeStrategy
    {
        bool AppliesTo(string planCode);
        decimal GetFee();
    }

    public class PremiumSupportStrategy : ISupportFeeStrategy
    {
        private readonly string _planCode;
        private readonly decimal _fee;
        public PremiumSupportStrategy(string planCode, decimal fee) { _planCode = planCode; _fee = fee; }
        public bool AppliesTo(string planCode) => planCode == _planCode;
        public decimal GetFee() => _fee;
    }