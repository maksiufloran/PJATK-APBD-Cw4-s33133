namespace LegacyRenewalApp;

// 1. Abstrakcja dla bramek płatności/maili
public interface IBillingGateway
{
    void SaveInvoice(RenewalInvoice invoice);
    void SendEmail(string email, string subject, string body);
}

// Opakowanie (Wrapper) delegujące wywołania do statycznej klasy
public class LegacyBillingGatewayWrapper : IBillingGateway
{
    public void SaveInvoice(RenewalInvoice invoice) => LegacyBillingGateway.SaveInvoice(invoice);
    public void SendEmail(string email, string subject, string body) => LegacyBillingGateway.SendEmail(email, subject, body);
}

// 2. Interfejsy dla repozytoriów
public interface ICustomerRepository
{
    Customer GetById(int customerId);
}

public interface ISubscriptionPlanRepository
{
    SubscriptionPlan GetByCode(string code);
}