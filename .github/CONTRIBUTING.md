# Contributing

Open an issue first for non-trivial changes so we can align on direction before code.

## Build and test

```pwsh
dotnet restore YTLiveChat.slnx
dotnet build YTLiveChat.slnx
dotnet test --project tests/YTLiveChat.Tests/YTLiveChat.Tests.csproj
```

## When YouTube changes something

The tests run against samples in `tests/YTLiveChat.Tests/TestData`: YouTube's shapes with made-up contents, reduced to
what the library reads. Real pages and chats are not kept in the repository. The tools read them when needed:

```pwsh
dotnet run --project tools/YTLiveChat.Tools -- check          # the whole library against YouTube as it is now
dotnet run --project tools/YTLiveChat.Tools -- record @channel  # saves the answers of a chat
dotnet run --project tools/YTLiveChat.Tools -- gaps FILE      # what those answers have and the library leaves out
```

A new kind of entry needs its shape in `src/YTLiveChat/Wire`, its reader in `src/YTLiveChat/Reading` and a sample with
invented names, ids and texts.

## Releasing

Tag `vX.Y.Z` on `master`. Publishing a GitHub release triggers the workflow's NuGet push via OIDC trusted publishing. No API keys are stored in the repo.

## House rules

- **Warnings are errors.** `TreatWarningsAsErrors` is on. Fix the diagnostic rather than suppressing
  it; a `NoWarn` or `#pragma` needs a comment saying why the rule genuinely does not apply.
- **Nullable reference types are enabled** everywhere. No `!` without a reason.
- **All I/O is async**, with a `CancellationToken` accepted and propagated. No `.Result`,
  `.GetAwaiter().GetResult()`, or `Thread.Sleep`.
- **Public API carries XML documentation.**
- **The package is trim- and AOT-clean.** `IsAotCompatible` is set, so the trim and AOT analyzers run
  on every build. Serialization goes through a source-generated `JsonSerializerContext`, never the
  reflection-based `JsonSerializer` overloads.

## Tests

- Name tests `{Method}_{Scenario}_{ExpectedResult}`.
- Prefer the purpose-built MSTest assertions (`Assert.HasCount`, `Assert.Contains`,
  `Assert.AreSequenceEqual`) over hand-rolled equality checks; the analyzers point you at them.
- No `Thread.Sleep`. Use `TaskCompletionSource`, channels, or a fake clock.
- New behaviour needs a test. Bug fixes need a test that fails before the fix.

## Commits and pull requests

Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/):

```
fix(chat): read a milestone without a message
```

Keep the subject under 50 characters and in the imperative mood. Add a body only when the reason for
the change would not be obvious to the next reader, and say why.

One logical change per commit. Rebase rather than merge when updating a branch.

## Code of conduct

This project follows the [Contributor Covenant](CODE_OF_CONDUCT.md). By participating you are
expected to uphold it.

## Reporting security issues

Please do not open a public issue. See [SECURITY.md](SECURITY.md).
