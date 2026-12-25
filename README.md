# Udyat

> One eye on all your AIs: what's left, when it resets and what each agent is doing.

Udyat is a free desktop app for Windows 10/11 that shows how much usage you have left in each of your AI tools, when each limit resets and what your agents are doing right now. A phone widget will come later. The name is the Eye of Horus, whose parts are traditionally read as fractions.

**Status:** in development. There is nothing to download yet.

## Planned features

- **Finds your AI tools on its own**, on Windows and WSL, starting with Claude, Antigravity and OpenCode.
- **One card per real limit**, not per brand: if two tools share an allowance, they share a card.
- **Pace:** compares what you have used with the time that has passed and tells you when you would run out.
- **"Which one next?":** suggests the tool that suits you best right now.
- **Sessions:** working, waiting for you, idle or failed, with the project and model when the tool says so.
- **Local agents:** add your own by process or port and see if they are running.
- **Updates:** tells you when one of your tools has a new version.
- **History:** what you use each day and what is lost unused at each reset. It stays on your PC.
- **Notifications** when a session needs you, a limit is running low or it is back.
- **Honest data:** every number says if it is official, estimated or old. If a limit is unknown, Udyat says so.
- **Phone widget** (Android), paired with a QR code.

Udyat only reads, with one exception you control: a switch that adds its status line to Antigravity's settings, so you can see what each conversation is doing. It uses the tools' own commands and local records, and never opens their credential files. It goes online only to look up the latest version of each tool, and sends nothing about you.

## Build

You need the .NET SDK set in [`global.json`](global.json).

```
dotnet build
dotnet test
dotnet run --project src/Udyat.App
```

## License

[GPL-3.0](LICENSE). Udyat is an independent project: it is not affiliated with or endorsed by the companies behind the AI tools it reads.
