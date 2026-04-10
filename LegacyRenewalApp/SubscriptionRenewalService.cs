using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly ISubscriptionPlanRepository _planRepository;
        private readonly IBillingGateway _billingGateway;
        private readonly IEnumerable<IDiscountRule> _discountRules;
        private readonly IEnumerable<IPaymentFeeStrategy> _paymentStrategies;
        private readonly IEnumerable<ITaxStrategy> _taxStrategies;
        private readonly IEnumerable<ISupportFeeStrategy> _supportStrategies;

        // Wstrzykiwanie "Poor Man's DI" - zapewnia zachowanie kompatybilności w tył z LegacyRenewalAppConsumer
        public SubscriptionRenewalService() : this(
            new CustomerRepository(),
            new SubscriptionPlanRepository(),
            new LegacyBillingGatewayWrapper(),
            new List<IDiscountRule> { new SegmentDiscountRule(), new LoyaltyDiscountRule(), new TeamSizeDiscountRule(), new LoyaltyPointsDiscountRule() },
            new List<IPaymentFeeStrategy> { new CardPaymentStrategy(), new BankTransferPaymentStrategy(), new PayPalPaymentStrategy(), new InvoicePaymentStrategy() },
            new List<ITaxStrategy> { new SpecificCountryTaxStrategy("Poland", 0.23m), new SpecificCountryTaxStrategy("Germany", 0.19m), new SpecificCountryTaxStrategy("Czech Republic", 0.21m), new SpecificCountryTaxStrategy("Norway", 0.25m) },
            new List<ISupportFeeStrategy> { new PremiumSupportStrategy("START", 250m), new PremiumSupportStrategy("PRO", 400m), new PremiumSupportStrategy("ENTERPRISE", 700m) })
        {
        }

        // Prawdziwy konstruktor do wstrzykiwania zależności
        public SubscriptionRenewalService(
            ICustomerRepository customerRepository,
            ISubscriptionPlanRepository planRepository,
            IBillingGateway billingGateway,
            IEnumerable<IDiscountRule> discountRules,
            IEnumerable<IPaymentFeeStrategy> paymentStrategies,
            IEnumerable<ITaxStrategy> taxStrategies,
            IEnumerable<ISupportFeeStrategy> supportStrategies)
        {
            _customerRepository = customerRepository;
            _planRepository = planRepository;
            _billingGateway = billingGateway;
            _discountRules = discountRules;
            _paymentStrategies = paymentStrategies;
            _taxStrategies = taxStrategies;
            _supportStrategies = supportStrategies;
        }

        public RenewalInvoice CreateRenewalInvoice(
            int customerId, string planCode, int seatCount, string paymentMethod,
            bool includePremiumSupport, bool useLoyaltyPoints)
        {
            ValidateInputs(customerId, planCode, seatCount, paymentMethod);

            string normPlanCode = planCode.Trim().ToUpperInvariant();
            string normPaymentMethod = paymentMethod.Trim().ToUpperInvariant();

            var customer = _customerRepository.GetById(customerId);
            var plan = _planRepository.GetByCode(normPlanCode);

            if (!customer.IsActive)
                throw new InvalidOperationException("Inactive customers cannot renew subscriptions");

            var notes = new StringBuilder();

            // 1. Base Amount
            decimal baseAmount = (plan.MonthlyPricePerSeat * seatCount * 12m) + plan.SetupFee;

            // 2. Discounts
            decimal discountAmount = 0m;
            foreach (var rule in _discountRules)
            {
                var (amount, note) = rule.Calculate(customer, plan, seatCount, baseAmount, useLoyaltyPoints);
                discountAmount += amount;
                notes.Append(note);
            }

            decimal subtotal = Math.Max(baseAmount - discountAmount, 300m);
            if (subtotal == 300m && (baseAmount - discountAmount) < 300m)
                notes.Append("minimum discounted subtotal applied; ");

            // 3. Premium Support
            decimal supportFee = 0m;
            if (includePremiumSupport)
            {
                var supportStrategy = _supportStrategies.FirstOrDefault(s => s.AppliesTo(normPlanCode));
                if (supportStrategy != null)
                {
                    supportFee = supportStrategy.GetFee();
                    notes.Append("premium support included; ");
                }
            }

            // 4. Payment Fee
            var paymentStrategy = _paymentStrategies.FirstOrDefault(s => s.AppliesTo(normPaymentMethod)) 
                ?? throw new ArgumentException("Unsupported payment method");
            
            var (paymentFee, paymentNote) = paymentStrategy.CalculateFee(subtotal + supportFee);
            notes.Append(paymentNote);

            // 5. Taxes
            var taxStrategy = _taxStrategies.FirstOrDefault(s => s.AppliesTo(customer.Country)) ?? new DefaultTaxStrategy();
            decimal taxBase = subtotal + supportFee + paymentFee;
            decimal taxAmount = taxBase * taxStrategy.GetTaxRate();

            // 6. Final Amount
            decimal finalAmount = Math.Max(taxBase + taxAmount, 500m);
            if (finalAmount == 500m && (taxBase + taxAmount) < 500m)
                notes.Append("minimum invoice amount applied; ");

            // 7. Invoice Creation
            var invoice = BuildInvoice(customer, normPlanCode, normPaymentMethod, seatCount, baseAmount, discountAmount, supportFee, paymentFee, taxAmount, finalAmount, notes.ToString());

            // 8. Persist and Notify
            _billingGateway.SaveInvoice(invoice);

            if (!string.IsNullOrWhiteSpace(customer.Email))
            {
                _billingGateway.SendEmail(
                    customer.Email, 
                    "Subscription renewal invoice", 
                    $"Hello {customer.FullName}, your renewal for plan {normPlanCode} has been prepared. Final amount: {invoice.FinalAmount:F2}."
                );
            }

            return invoice;
        }

        private void ValidateInputs(int customerId, string planCode, int seatCount, string paymentMethod)
        {
            if (customerId <= 0) throw new ArgumentException("Customer id must be positive");
            if (string.IsNullOrWhiteSpace(planCode)) throw new ArgumentException("Plan code is required");
            if (seatCount <= 0) throw new ArgumentException("Seat count must be positive");
            if (string.IsNullOrWhiteSpace(paymentMethod)) throw new ArgumentException("Payment method is required");
        }

        private RenewalInvoice BuildInvoice(Customer customer, string planCode, string paymentMethod, int seatCount, decimal baseAmt, decimal discountAmt, decimal supportFee, decimal paymentFee, decimal taxAmt, decimal finalAmt, string notes)
        {
            return new RenewalInvoice
            {
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{customer.Id}-{planCode}",
                CustomerName = customer.FullName,
                PlanCode = planCode,
                PaymentMethod = paymentMethod,
                SeatCount = seatCount,
                BaseAmount = Math.Round(baseAmt, 2, MidpointRounding.AwayFromZero),
                DiscountAmount = Math.Round(discountAmt, 2, MidpointRounding.AwayFromZero),
                SupportFee = Math.Round(supportFee, 2, MidpointRounding.AwayFromZero),
                PaymentFee = Math.Round(paymentFee, 2, MidpointRounding.AwayFromZero),
                TaxAmount = Math.Round(taxAmt, 2, MidpointRounding.AwayFromZero),
                FinalAmount = Math.Round(finalAmt, 2, MidpointRounding.AwayFromZero),
                Notes = notes.Trim(),
                GeneratedAt = DateTime.UtcNow
            };
        }
    }
}