# AI Meeting Scribe

A Windows desktop application that transcribes meetings in real time using Whisper for speech-to-text and an LLM (via OpenRouter) for summarization and insights.

## Features

- **Real-time transcription** — Live speech-to-text using Whisper
- **AI-powered summaries** — LLM integration via OpenRouter (Claude, etc.)
- **Slack integration** — Post updates and receive replies in Slack channels
- **Flexible audio capture** — Microphone and optional system audio

## Requirements

- .NET 10 SDK
- Windows (WPF application)

## Getting Started

1. **Clone and build**

   ```bash
   dotnet build MeetingScribe.sln
   ```

2. **Configure environment**

   Copy `.env.example` to `.env` and fill in:

   - `SLACK_BOT_TOKEN` — Slack app bot token (for bidirectional Slack)
   - `SLACK_CHANNEL_ID` — Target channel ID (e.g. `#update-vibe`)
   - `OPENROUTER_API_KEY` — API key from [OpenRouter](https://openrouter.ai)
   - `OPENROUTER_MODEL` — Model ID (e.g. `anthropic/claude-sonnet-4-20250514`)

3. **Run the app**

   ```bash
   dotnet run --project src/MeetingScribe.App
   ```

## Project Structure

```
├── src/
│   ├── MeetingScribe.Core/   # Core logic, Whisper, LLM
│   └── MeetingScribe.App/    # WPF application
├── tests/
│   └── MeetingScribe.Core.Tests/
└── MeetingScribe.sln
```

## Configuration

Settings are in `src/MeetingScribe.App/appsettings.json`:

- **Audio** — Sample rate, chunk duration, microphone/system audio
- **Whisper** — Model name, language, thread count
- **OpenRouter** — API key, model, temperature

Environment variables override config (e.g. `OPENROUTER__API_KEY`).

## Contributing

Contributions are welcome! Feel free to open issues and submit pull requests.

## License

MIT License — see [LICENSE](LICENSE) for details.
