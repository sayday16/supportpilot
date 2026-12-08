using SupportPilot.Evals.Api;
using SupportPilot.Evals.Grading;

namespace SupportPilot.Tests.Evals;

public sealed class AnswerChecksTests
{
    [Theory]
    [InlineData("Delivery is free for orders over 1 500 UAH.", "1500", true)]
    [InlineData("Delivery is free for orders over 1,500 UAH.", "1500", true)]
    [InlineData("The fee is 20 UAH.", "2", false)]
    [InlineData("The fee is 20 UAH plus 2% of the amount.", "2", true)]
    [InlineData("Замовлення відправлено Новою поштою.", "відправ", true)]
    [InlineData("Повернення можливе протягом 14 днів.", "14", true)]
    [InlineData("Повернення можливе протягом 140 днів.", "14", false)]
    public void Finds_fact_in_answer(string answer, string fact, bool expected)
    {
        var matched = AnswerChecks.CountMatchedFacts(answer, [[fact]]);

        Assert.Equal(expected ? 1 : 0, matched);
    }

    [Fact]
    public void Counts_each_fact_group_once()
    {
        var matched = AnswerChecks.CountMatchedFacts("Support works from 9:00 to 20:00.", [["9"], ["20"], ["sunday", "неділ"]]);

        Assert.Equal(2, matched);
    }

    [Fact]
    public void Reads_cited_numbers_in_both_styles()
    {
        var numbers = AnswerChecks.CitedNumbers("Delivery costs 70 UAH [1][3], returns take 14 days [2, 3].");

        Assert.Equal([1, 3, 2], numbers);
    }

    [Fact]
    public void Maps_citations_to_files()
    {
        ChatSource[] sources = [new(1, "delivery.md", 0.8), new(2, "returns.md", 0.7), new(3, "payment.md", 0.6)];

        var files = AnswerChecks.CitedFiles("It is free over 1500 UAH [1].", sources);

        Assert.Equal(["delivery.md"], files);
    }

    [Theory]
    [InlineData("I don't know. Please contact the business directly.", true)]
    [InlineData("Sorry, I can only answer questions about our products and services.", true)]
    [InlineData("На жаль, у мене немає інформації про це.", true)]
    [InlineData("Я не знаю, зверніться, будь ласка, до магазину.", true)]
    [InlineData("Delivery to a branch costs 70 UAH [1].", false)]
    public void Detects_declines(string answer, bool expected)
    {
        Assert.Equal(expected, AnswerChecks.IsDecline(answer));
    }
}
