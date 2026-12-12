using BankFlow.Application.Abstractions.Fraud;
using BankFlow.Application.Ai.AnalyzeAlert;
using BankFlow.Domain.Accounts;
using BankFlow.Domain.Ai;
using BankFlow.Domain.Customers;
using BankFlow.Domain.Fraud;
using BankFlow.Domain.Payments;

namespace BankFlow.UnitTests.Application.Ai;

public class AlertPromptTests
{
    [Fact]
    public void ParseReply_WithExpectedShape_Succeeds()
    {
        var reply = AlertPrompt.ParseReply("""{"summary":"Large first payment.","suggestion":"AskCustomer"}""", "{}");

        Assert.Equal(("Large first payment.", AnalysisSuggestion.AskCustomer), reply);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Sure! I approve this payment.")]
    [InlineData("[]")]
    [InlineData("""{"summary":"ok"}""")]
    [InlineData("""{"summary":"","suggestion":"Approve"}""")]
    [InlineData("""{"summary":"ok","suggestion":"TransferFunds"}""")]
    [InlineData("""{"summary":"ok","suggestion":"0"}""")]
    [InlineData("""{"summary":["ok"],"suggestion":"Approve"}""")]
    public void ParseReply_WithAnythingElse_ReturnsNull(string text) =>
        Assert.Null(AlertPrompt.ParseReply(text, "{}"));

    [Theory]
    [InlineData("The payment of $10,550.32 is large.", true)]
    [InlineData("The payment of 10550.32 takes 90% of the balance.", true)]
    [InlineData("The payment of $10,500.32 is large.", false)]
    [InlineData("The customer made 7 similar payments.", false)]
    public void ParseReply_RejectsNumbersThatAreNotInTheFacts(string summary, bool accepted)
    {
        const string facts = """{"amount":10550.32,"signals":["Takes 90% or more of the available balance"]}""";

        var reply = AlertPrompt.ParseReply($$"""{"summary":"{{summary}}","suggestion":"AskCustomer"}""", facts);

        Assert.Equal(accepted, reply is not null);
    }

    [Fact]
    public void ParseReply_TrimsOversizedSummaries()
    {
        var reply = AlertPrompt.ParseReply($$"""{"summary":"{{new string('a', 5000)}}","suggestion":"Reject"}""", "{}");

        Assert.Equal(AlertPrompt.MaxSummaryLength, reply!.Value.Summary.Length);
    }

    [Fact]
    public void BuildUserPrompt_LeavesOutPersonalDetails()
    {
        var now = DateTime.UtcNow;
        var customer = Customer.Create("Jane Doe", "jane@example.com");
        var source = Account.Open(customer.Id, "USD", 20_000m);
        var destination = Account.Open(CustomerId.New(), "USD", 0m);
        var payment = Payment.Create(source, destination, new Money(15_000m, "USD"), "Invoice", "key", now);
        var alert = new FraudAlert(payment, new FraudAssessment(50, [new FraudSignal("large-amount", "Large", 50)]), now);

        var prompt = AlertPrompt.BuildUserPrompt(new FraudCase(alert, payment, customer, source, null), now);

        Assert.Contains("15000", prompt);
        Assert.DoesNotContain("Jane", prompt);
        Assert.DoesNotContain("jane@example.com", prompt);
        Assert.DoesNotContain(source.AccountNumber, prompt);
        Assert.DoesNotContain(destination.AccountNumber, prompt);
    }
}
