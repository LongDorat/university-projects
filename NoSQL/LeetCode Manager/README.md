# LeetCode Manager

A cross-platform desktop application for organizing a personal collection of
LeetCode-style coding problems. Built with **Avalonia UI 12** on **.NET 10**, it
stores problems in **MongoDB** and keeps saved connection profiles locally in a
YAML file.

Features include connection management, multi-field problem search, full
create/edit/delete, solved tracking, and server-side difficulty aggregation.
See [`reports.md`](reports.md) for a detailed architecture and feature breakdown.

## Built from source only

This project is **not signed with any code-signing key**, so no pre-compiled
binaries are distributed. You must build the application yourself from source
using the instructions below.

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (the project targets `net10.0`)
- A running [MongoDB](https://www.mongodb.com/try/download/community) server
  (local or remote) if you want to load and edit problems

### Build

From the repository root, restore and build the solution:

```sh
dotnet build LeetcodeManager.slnx
```

### Run

Launch the application directly through the SDK:

```sh
dotnet run --project app/LeetcodeManager.csproj
```

On first launch, create a connection with **New Connection** (for example
`localhost` on port `27017`), then select it to browse your problems.

#### VS Code

The repository ships with tasks in [`.vscode/tasks.json`](.vscode/tasks.json):
run **Terminal → Run Task → build and run** to build and launch in one step.

## Disclaimer

This project is **not associated with, endorsed by, or affiliated with the
LeetCode organization** in any way. "LeetCode" is used only to describe the
subject matter of the problems this tool manages. This is a purely educational
project created for coursework and learning purposes.
