English | [繁體中文](README.zh-TW.md)

# linebot-demo: LINE Official Account Auto-Reply Bot

[![CI](https://github.com/Marc-YULIN/linebot-demo/actions/workflows/ci.yml/badge.svg)](https://github.com/Marc-YULIN/linebot-demo/actions/workflows/ci.yml) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![License: MIT](https://img.shields.io/badge/license-MIT-green)

ASP.NET Core (.NET 10) LINE Messaging API bot demo: webhook signature verification, keyword and FAQ replies, quick-reply buttons.

A LINE bot demo built with ASP.NET Core: it verifies the LINE signature, answers frequently asked questions by keyword, and attaches quick-reply buttons to every reply. The demo shop is a fictional café, "Forest Café (森林咖啡)". The bot replies in Chinese.

## What problem it solves

- Customers keep asking the same questions on LINE (what time do you open, where are you, can I bring my dog), and the owner has to answer them again and again
- Nobody replies outside business hours, so customers wait without an answer
- LINE's built-in keyword replies are too rigid and hard to maintain

This bot answers automatically 24 hours a day, and **the shop only has to edit one `faq.json` file to update the replies**. Changes take effect as soon as the file is saved, with no restart needed.

## Demo

<img src="docs/images/linebot-demo.gif" alt="Asking about opening hours in LINE, tapping a quick-reply button, asking about the pet policy, and the reply when the bot has no answer" width="360">

A recording of a real conversation in LINE: asking about opening hours, tapping a quick-reply button, asking about the pet policy, and a question the bot cannot answer.

| User input | Bot reply |
|---|---|
| 請問幾點開門？ (What time do you open?) | 營業時間：週二至週日 09:00–18:00… (Opening hours: Tuesday to Sunday, 09:00–18:00…) |
| 可以帶狗嗎 (Can I bring a dog?) | 歡迎毛小孩！請全程牽繩或放推車… (Pets are welcome! Please keep them on a leash or in a stroller at all times…) |
| 說明 (Help) | Lists all the questions you can ask |
| (Tap the "停車資訊" (Parking info) button below) | 店門口可停機車… (Motorcycles can be parked in front of the shop…) |
| 你們老闆是誰 (Who is your owner?) | 抱歉，這個問題我還不會回答…（附常見問題按鈕） (Sorry, I can't answer this question yet… with FAQ buttons attached) |
| (Send a sticker) | 目前我只看得懂文字訊息喔～ (For now I can only understand text messages~) |

## How it works

```mermaid
sequenceDiagram
    participant U as User (LINE app)
    participant L as LINE platform
    participant B as LineBotDemo
    U->>L: Sends message "幾點開門？" (What time do you open?)
    L->>B: POST /webhook (with X-Line-Signature)
    B->>B: Verify signature (HMAC-SHA256)
    alt Invalid signature
        B-->>L: 401, not processed
    else Valid signature
        B->>B: Match keywords in faq.json
        B->>L: Reply API (answer + quick-reply buttons)
        B-->>L: 200
        L->>U: Shows the reply
    end
```

## Key features

- **Signature verification**: computes HMAC-SHA256 over the raw request body with the channel secret and compares it in constant time, rejecting forged requests
- **FAQ matching**: a topic sent by a button tap takes priority; typed questions are scored by the keywords they hit, and the best-matching question is chosen
- **Quick-reply buttons**: every reply carries FAQ buttons so customers do not have to type (within LINE's limits of 13 buttons and 20 characters per label)
- **Edit content without restarting**: `faq.json` is reloaded automatically when saved
- **Robust**: a failed reply to one event does not affect other events; the "Verify" button in the LINE console passes as-is
- **No secrets in code**: secrets are read only from user-secrets or environment variables; if one is missing, the app fails at startup with a clear message (in Chinese)
- **Privacy**: logs record only the reply type and the matched topic, never user IDs or message content
- **Tested**: 31 tests covering signatures, reply logic, and the whole webhook (WebApplicationFactory)

## Local setup

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download) and a LINE Official Account.

### 1. Create a LINE Messaging API channel

1. Go to the [LINE Developers Console](https://developers.line.biz/console/) and create a Provider and a Messaging API channel
2. On the **Basic settings** tab, copy the **Channel secret**
3. At the bottom of the **Messaging API** tab, issue a **Channel access token (long-lived)**
4. In the response settings of [LINE Official Account Manager](https://manager.line.biz/), turn off "Auto-response messages" so they do not duplicate the bot's replies

### 2. Set the secrets (kept out of git)

```bash
git clone https://github.com/Marc-YULIN/linebot-demo.git
cd linebot-demo

dotnet user-secrets set "Line:ChannelSecret" "<your channel secret>" --project src/LineBotDemo
dotnet user-secrets set "Line:ChannelAccessToken" "<your channel access token>" --project src/LineBotDemo
```

### 3. Start the app

```bash
dotnet run --project src/LineBotDemo
# Now listening on: http://localhost:5080
```

### 4. Make your machine reachable from LINE (pick one)

**Dev Tunnels** (provided by Microsoft, [setup guide](https://learn.microsoft.com/azure/developer/dev-tunnels/get-started)):

```bash
devtunnel user login
devtunnel host -p 5080 --allow-anonymous
```

**ngrok** ([setup guide](https://ngrok.com/download)):

```bash
ngrok http 5080
```

### 5. Set the webhook

1. Go back to the **Messaging API** tab in the LINE Developers Console
2. In **Webhook URL**, enter the URL from the previous step followed by `/webhook`, for example `https://xxxx.devtunnels.ms/webhook`
3. Click **Verify**; Success means it works
4. Turn on **Use webhook**
5. Add the official account as a friend on your phone and send "說明" (Help) to try it out

### Run the tests

```bash
dotnet test
```

## Changing the replies

Edit `src/LineBotDemo/faq.json`. Changes take effect as soon as you save:

```json
{
  "Title": "營業時間",
  "Keywords": [ "幾點", "開門", "營業", "公休" ],
  "Answer": "營業時間：\n週二至週日 09:00–18:00"
}
```

(The example above is in Chinese because the bot matches and replies in Chinese. "營業時間" = opening hours; the keywords mean "what time", "open", "business", "closed day"; the answer reads "Opening hours: Tuesday to Sunday 09:00–18:00".)

- `Title`: the question topic, also the text on the button
- `Keywords`: a message matches if it contains any of these keywords
- `Answer`: the reply text; `\n` is a line break

The same file also lets you change the welcome message (`Welcome`) and the reply used when the bot does not understand (`Fallback`).

## Deployment

You can deploy to Azure App Service, any host that supports .NET, or Docker. Set the secrets through environment variables:

| Environment variable | Value |
|---|---|
| `Line__ChannelSecret` | Channel secret |
| `Line__ChannelAccessToken` | Channel access token |

## Project structure

```text
src/LineBotDemo/
  Program.cs                    Configuration, POST /webhook
  faq.json                      Reply content (the shop can edit it)
  Line/LineSignatureValidator.cs  X-Line-Signature verification
  Line/LineMessagingClient.cs     Calls the LINE Reply API
  Line/LineModels.cs              Data structures for webhooks and messages
  Bot/ReplyEngine.cs              Decides the reply content
  Bot/WebhookHandler.cs           Handles the different event types
tests/LineBotDemo.Tests/
```

## What it can be customized into

- **Keyword auto-replies plus a rich menu**: FAQs for small shops, studios, and tutoring centers
- **AI customer service**: connect OpenAI or Claude to answer free-form questions based on the shop's FAQ and documents
- **Booking / order lookup**: connect Google Sheets or a database so customers can check their own bookings and orders in LINE
- **Proactive notifications**: shipping, arrival, and booking reminders sent as LINE push messages

LINE Official Account monthly fees, AI usage fees, and hosting fees depend on each provider's plan, so it is worth estimating the cost before going live.

## License

[MIT](LICENSE)
