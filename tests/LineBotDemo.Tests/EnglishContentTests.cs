using LineBotDemo.Bot;
using LineBotDemo.Line;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LineBotDemo.Tests;

/// <summary>用 FaqFile=faq.en.json 啟動整個程式，檢查英文內容與英文比對。</summary>
public sealed class EnglishContentTests : IClassFixture<EnglishContentTests.EnglishFactory>
{
    public sealed class EnglishFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder
            .UseEnvironment("Testing")
            .UseSetting("FaqFile", "faq.en.json")
            .UseSetting("Line:ChannelSecret", TestHelpers.ChannelSecret)
            .UseSetting("Line:ChannelAccessToken", TestHelpers.AccessToken);
    }

    private readonly ReplyEngine _engine;
    private readonly BotContent _content;

    public EnglishContentTests(EnglishFactory factory)
    {
        _engine = factory.Services.GetRequiredService<ReplyEngine>();
        _content = factory.Services.GetRequiredService<IOptionsMonitor<BotContent>>().CurrentValue;
    }

    [Theory]
    [InlineData("What time do you open?", "Opening hours")]
    [InlineData("Are you open on Monday?", "Opening hours")]
    [InlineData("What is your location?", "Address & directions")] // location 裡面有 cat，不能命中寵物
    [InlineData("Parking", "Parking")]
    [InlineData("Can I book a table for 6?", "Reservations")]
    [InlineData("menu", "Menu & prices")] // menu 也是說明指令，內容有這題時優先回答
    [InlineData("How much is a latte?", "Menu & prices")]
    [InlineData("Do you take credit cards?", "Payment")]
    [InlineData("Can I pay by card?", "Payment")] // card 開頭是 car，不能被停車搶走
    [InlineData("Can I bring my dogs?", "Pet policy")]
    [InlineData("Do you have WiFi?", "Wi-Fi & outlets")]
    public void MatchesFaq(string input, string expectedTitle)
    {
        var reply = _engine.Reply(input);

        Assert.Equal(ReplyKind.Faq, reply.Kind);
        Assert.Equal(expectedTitle, reply.FaqTitle);
    }

    [Theory]
    [InlineData("Who is the owner?")]
    [InlineData("Are you hiring?")]
    public void FallsBackWhenNothingMatches(string input) =>
        Assert.Equal(ReplyKind.Fallback, _engine.Reply(input).Kind);

    [Fact]
    public void AllRepliesAreEnglish_AndButtonsAreNotCut()
    {
        BotReply[] replies =
        [
            _engine.Welcome(), _engine.Unsupported(), _engine.Reply("help"), _engine.Reply("Who is the owner?"),
            .. _content.Faq.Select(f => _engine.Reply(f.Title)),
        ];

        Assert.All(replies, r => Assert.DoesNotMatch(
            @"[\p{IsCJKUnifiedIdeographs}\p{IsCJKSymbolsandPunctuation}\p{IsKatakana}\p{IsHalfwidthandFullwidthForms}]",
            r.Messages[0].Text));
        Assert.StartsWith("Forest Café (fictional demo shop) can answer", replies[2].Messages[0].Text);
        Assert.All(_content.Faq, f => Assert.True(f.Title.Length <= MessageAction.MaxLabelLength, f.Title));
    }
}
