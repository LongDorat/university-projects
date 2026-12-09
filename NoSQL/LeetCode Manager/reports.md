# LeetCode Manager — Project Report

## 1. Introduction

**LeetCode Manager** is a cross-platform desktop application for organizing a personal
collection of LeetCode-style coding problems. It is built with **Avalonia UI 12**
(XAML/.NET) and stores its data in **MongoDB**, making it a practical NoSQL
database exercise: problems are documents with nested tags and arbitrary fields,
indexed and queried through the official `MongoDB.Driver`.

The application lets a user:

- Manage one or more saved MongoDB connections (stored locally in a YAML file),
- Browse and search a collection of solved and unsolved problems,
- Create, edit and delete problem entries, and
- Aggregate difficulty statistics directly on the database server.

> Status: coursework project (`NoSQL` module). Target framework `net10.0`, UI theme
> `Fluent2`, target platform desktop (Windows/Linux/macOS via Avalonia).

---

## 2. Architecture

### 2.1 High-level layers

```
LeetcodeManager.slnx
└── app/                        (single project: LeetcodeManager.csproj)
    ├── Program.cs              Entry point → AppBuilder
    ├── App.axaml(.cs)          Application host + View navigation stack
    ├── Models/                 Plain data models (MongoDB documents)
    │   ├── Connection.cs
    │   ├── Problem.cs
    │   └── DifficultyCount.cs
    ├── Services/               Data access + persistence
    │   ├── IDatabaseService.cs  (abstraction)
    │   ├── MongoDatabase.cs     (MongoDB implementation)
    │   ├── IConnectionStore.cs  (abstraction)
    │   └── ConnectionStore.cs   (YAML file implementation)
    └── Views/                  XAML views (code-behind driven)
        ├── MainWindow.axaml(.cs)
        ├── NewConnection.axaml(.cs)
        ├── PreviewConnection.axaml(.cs)
        └── ProblemDetail.axaml(.cs)
```

### 2.2 Layering

| Layer | Responsibility | Key types |
|-------|----------------|-----------|
| **Presentation** | XAML views, input handling, UI state | `MainWindow`, `NewConnection`, `PreviewConnection`, `ProblemDetail` |
| **Application / navigation** | Swap the window's root content, keep a back-stack | `App` |
| **Data access** | Query/insert/update/delete problems and health checks | `IDatabaseService` → `MongoDatabase` |
| **Persistence (local)** | Store connection definitions on disk | `IConnectionStore` → `ConnectionStore` |
| **Model** | Document shape + BSON mapping | `Problem`, `Connection`, `DifficultyCount` |

### 2.3 Flow

1. `Program.Main` builds the Avalonia app; `App.OnFrameworkInitializationCompleted`
   sets `MainWindow` as the root window.
2. `MainWindow` loads saved connections from `ConnectionStore`
   (`%APPDATA%\LeetcodeManager\connections.yaml`).
3. Selecting a connection opens `PreviewConnection`, which lazily constructs a
   `MongoDatabase`, runs a health check, then loads problem documents.
4. Problem create/edit opens `ProblemDetail`; results propagate back through
   C# events and are persisted to MongoDB.

Navigation is implemented in `App` as a `Stack<object?>` of window content:

```csharp
// app/App.axaml.cs
public void NavigateTo(Control page)
{
    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop &&
        desktop.MainWindow is { } window)
    {
        _contentStack.Push(window.Content);
        window.Content = page;
    }
}
```

### 2.4 Design notes

- **Two persistence mechanisms** are intentionally separated:
  - *Connection definitions* → local YAML (`ConnectionStore`).
  - *Problem data* → remote MongoDB (`MongoDatabase`).
- The two services are exposed behind interfaces (`IDatabaseService`,
  `IConnectionStore`), but views instantiate the concrete classes directly,
  and UI event handlers drive all logic (no view-models yet). This is the main
  target for the refactoring discussed in the conclusion.
- Error handling is defensive: all service operations catch expected exceptions
  and log via `Trace`, returning silently to keep the UI stable.

---

## 3. Features

### 3.1 Connection management

Create, edit and delete MongoDB connection profiles. Profiles are persisted to a
YAML document under the user's application-data folder, so they survive restarts.
Editing reuses the same dialog with pre-filled values.

```csharp
// app/Services/ConnectionStore.cs
public ConnectionStore(string directory)
{
    _directory = directory;
    FilePath = Path.Combine(directory, "connections.yaml");
    _deserializer = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();
    _serializer = new SerializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitNull)
        .Build();
}
```

![Connection management — placeholder](docs/images/connections.png)

### 3.2 New / edit connection dialog

An overlay form collects URL, port, username and password. The same control
switches its header to "Edit Connection" and populates fields when an existing
profile is passed in.

```csharp
// app/Views/NewConnection.axaml.cs
public NewConnection(Connection? existing)
{
    InitializeComponent();

    if (existing is null)
    {
        return;
    }

    HeaderText.Text = "Edit Connection";
    UrlTextBox.Text = existing.Url;
    PortUpDown.Value = existing.Port;
    UserNameTextBox.Text = existing.UserName;
    PasswordTextBox.Text = existing.Password;
}
```

![New connection dialog — placeholder](docs/images/new-connection.png)

### 3.3 Connection-string builder

The URL field accepts either a raw `mongodb://` URI, a hostname, or a host with
a port. The builder normalizes all of them and injects credentials only when a
username is present.

```csharp
// app/Services/MongoDatabase.cs
private static string BuildConnectionString(Connection connection)
{
    var url = (connection.Url ?? string.Empty).Trim();
    if (url.Length == 0) url = "localhost";

    var hasMongoScheme =
        url.StartsWith("mongodb://", StringComparison.OrdinalIgnoreCase) ||
        url.StartsWith("mongodb+srv://", StringComparison.OrdinalIgnoreCase);

    if (!hasMongoScheme)
    {
        var portNumber = connection.Port;
        var port = portNumber > 0 ? $":{portNumber}" : string.Empty;
        url = $"mongodb://{url}{port}";
    }

    if (string.IsNullOrWhiteSpace(connection.UserName))
    {
        return url;
    }

    var builder = new MongoUrlBuilder(url)
    {
        Username = connection.UserName,
        Password = connection.Password ?? string.Empty,
    };
    return builder.ToMongoUrl().ToString();
}
```

### 3.4 Connection health check / offline screen

Before loading problems the app pings the server with a `ping` command. On
failure a modal overlay offers **Return** or **Refresh**, preventing a broken
connection from blocking the UI.

```csharp
// app/Services/MongoDatabase.cs
public async Task<bool> HealthCheckAsync(CancellationToken cancellationToken = default)
{
    try
    {
        await _database.RunCommandAsync<BsonDocument>(
            new BsonDocument("ping", 1));
        return true;
    }
    catch (Exception ex)
    {
        Trace.TraceError($"Database health check failed: {ex}");
        return false;
    }
}
```

![Offline overlay — placeholder](docs/images/server-offline.png)

### 3.5 Problem listing

All problems are fetched sorted by problem number and displayed in a list with
number, title and difficulty. Selecting a row opens its detail dialog.

```csharp
// app/Services/MongoDatabase.cs
public async Task<IReadOnlyList<Problem>> GetAllAsync(CancellationToken cancellationToken = default)
{
    return await _problems
        .Find(FilterDefinition<Problem>.Empty)
        .SortBy(p => p.Number)
        .ToListAsync(cancellationToken);
}
```

![Problem list — placeholder](docs/images/problem-list.png)

### 3.6 Multi-field search

Search matches title, slug and description with case-insensitive regexes, exact
tag matches, and problem number when the query is numeric. Enter or the Search
button both trigger it.

```csharp
// app/Services/MongoDatabase.cs
var pattern = new BsonRegularExpression(Regex.Escape(query), "i");
var filters = new List<FilterDefinition<Problem>>
{
    Builders<Problem>.Filter.Regex(p => p.Title, pattern),
    Builders<Problem>.Filter.Regex(p => p.Slug, pattern),
    Builders<Problem>.Filter.Regex(p => p.Description, pattern),
    Builders<Problem>.Filter.AnyEq(p => p.Tags, query),
};

if (int.TryParse(query, out var number))
{
    filters.Add(Builders<Problem>.Filter.Eq(p => p.Number, number));
}

return await _problems
    .Find(Builders<Problem>.Filter.Or(filters))
    .SortBy(p => p.Number)
    .ToListAsync(cancellationToken);
```

![Search — placeholder](docs/images/search.png)

### 3.7 Create and edit problems

The problem detail form edits number, title, slug, difficulty, comma-separated
tags, URL, description and solved status. New documents leave `Id` null so the
driver assigns an `ObjectId`; edits preserve `Id` and `CreatedAt`, and
`solvedAt` is stamped the first time the problem is marked solved.

```csharp
// app/Views/ProblemDetail.axaml.cs
var result = new Problem
{
    Id = _problem.Id,
    Number = (int)(NumberUpDown.Value ?? 0),
    Title = TitleTextBox.Text?.Trim() ?? string.Empty,
    Slug = SlugTextBox.Text?.Trim() ?? string.Empty,
    Difficulty = DifficultyBox.SelectedItem as string ?? "Easy",
    Tags = (TagsTextBox.Text ?? string.Empty)
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .ToList(),
    Url = string.IsNullOrWhiteSpace(UrlTextBox.Text) ? null : UrlTextBox.Text.Trim(),
    Description = DescriptionTextBox.Text?.Trim() ?? string.Empty,
    IsSolved = isSolved,
    CreatedAt = _problem.CreatedAt,
    SolvedAt = isSolved ? (_problem.SolvedAt ?? DateTime.UtcNow) : null,
};
```

![Problem detail dialog — placeholder](docs/images/problem-detail.png)

### 3.8 Delete problems

Deleting sends the document id to MongoDB and then reloads the current query
so the list stays consistent with the server.

```csharp
// app/Services/MongoDatabase.cs
public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
{
    await _problems.DeleteOneAsync(p => p.Id == id, cancellationToken);
}
```

### 3.9 Difficulty statistics aggregation

A MongoDB aggregation pipeline groups documents by difficulty and counts each
group, sorted by count. This demonstrates server-side, NoSQL-native analytics
rather than client-side loops.

```csharp
// app/Services/MongoDatabase.cs
PipelineDefinition<Problem, BsonDocument> pipeline = new BsonDocument[]
{
    new("$group", new BsonDocument
    {
        { "_id", "$difficulty" },
        { "count", new BsonDocument("$sum", 1) },
    }),
    new("$sort", new BsonDocument("count", -1)),
};

var documents = await _problems
    .Aggregate(pipeline)
    .ToListAsync(cancellationToken);

return documents
    .Select(document => new DifficultyCount
    {
        Difficulty = document["_id"].IsBsonNull ? "Unknown" : document["_id"].AsString,
        Count = document["count"].AsInt32,
    })
    .ToList();
```

### 3.10 Timestamped document model

Every problem document carries creation and update timestamps that are written
by the data service, keeping the UI models free of persistence concerns.

```csharp
// app/Services/MongoDatabase.cs
public async Task InsertAsync(Problem problem, CancellationToken cancellationToken = default)
{
    var now = DateTime.UtcNow;
    problem.CreatedAt = now;
    problem.UpdatedAt = now;

    await _problems.InsertOneAsync(problem, cancellationToken: cancellationToken);
}
```

---

## 4. Conclusion

LeetCode Manager is a compact but complete demonstration of a NoSQL-backed
desktop client: local configuration in YAML, remote documents in MongoDB,
server-side search and aggregation, and a hand-rolled navigation stack. The
next steps below are the most valuable structural improvements.

### 4.1 Possible expansions

- **Statistics dashboard** — surface `DifficultyCount` in a chart view on the
  connection preview page; today the aggregation exists but is not rendered.
- **Import/export** — bulk import from LeetCode CSV/JSON exports and export the
  collection as JSON.
- **Spaced-repetition workspace** — track solving attempts, revision dates and
  perbons; suggests the next problem to review.
- **Bulk actions** — multi-select, mass tag edits and bulk delete.
- **Themes and accessibility** — client-side theme switching, keyboard
  navigation, high-contrast Fluent variant.
- **Validation** — inline validation for URL, port and required fields
  (currently invalid input is silently accepted).

### 4.2 Migration to MVVM

Today views own their state, call services directly, and push results through
C# events (`Saved`, `Deleted`, `Cancelled`). A typical refactor:

1. Add view-models (`MainWindowViewModel`, `PreviewConnectionViewModel`,
   `ProblemDetailViewModel`) implementing `INotifyPropertyChanged`, and use
   `CommunityToolkit.Mvvm` (`[ObservableProperty]`, `[RelayCommand]`).
2. Replace `Click=` / `SelectionChanged=` handlers with `Command` bindings and
   two-way bindings on-service-data.
3. Replace event plumbing with commands returning results, and move the
   navigation stack into a `NavigationService`.
4. Keep `x:DataType` on templates and enable compiled bindings for safety.

Careful note: `ObservableCollection` updates from `async` handlers must be
marshalled to the UI thread; MVVM framing makes this explicit via
`Dispatcher.UIThread`.

### 4.3 Dependency injection

The class-scope graph is small and can be registered in an
`Microsoft.Extensions.DependencyInjection` container built in `App`:

```csharp
var services = new ServiceCollection();
services.AddSingleton<IConnectionStore>(new ConnectionStore());
services.AddTransient<IDatabaseService>(sp => new MongoDatabase(connection));
services.AddTransient<MainWindowViewModel>();
services.AddSingleton<INavigationService, NavigationService>();
```

This removes hard `new ConnectionStore()` / `new MongoDatabase(...)` calls from
views and lets tests substitute fakes for the two interfaces. `App` becomes the
composition root via a small service-locator or a `ViewModelLocator`.

### 4.4 Database connection options

The `IDatabaseService` abstraction already isolates the storage engine, so the
migration path is to add alternate implementations:

- **Other NoSQL engines** — `LiteDbDatabase`, `RavenDatabase`, or
  `RealmDatabase` behind the same interface, useful for offline mode.
- **Relational fallback** — a EF Core / SQL provider implementing the same
  contract, demonstrating polyglot persistence.
- **Local/cached mode** — write-through local cache so the app works offline
  and syncs once `HealthCheckAsync` succeeds.
- **Secure credentials** — move usernames/passwords from plaintext YAML into
  the OS credential store (`Windows Credential Manager`, `libsecret`,
  Keychain) instead of `connections.yaml`.

Additional hardening: use `MongoClient` as a singleton per connection instead
of per view, add connection pooling settings, and return typed errors rather
than swallowing exceptions so the UI can show actionable messages.
