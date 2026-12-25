Contribute only changes that improve Shared Stack Duel's gameplay, correctness, clarity, accessibility or value as a didactic codebase.

Preserve the project's purpose: a small, fully documented MonoGame falling-block duel that people learn from by reading its code and docs.

When editing:

* Keep `Core/` free of MonoGame references; communicate between systems through `EventBus` events.
* Document every public member with `/// <summary>` (CS1591 is an error), write every `using` explicitly, and keep the build free of warnings.
* Run `dotnet build` and `dotnet test`; add or update tests in `tests/` for changes in `Core/`.
* Write code comments in English that explain why, not only what.
* Keep the duel rules in `Core/Duel.cs` and `Core/Board.cs` and cover changes with `DuelTests` and `BoardTests`; keep shapes and rivals as data in `PieceCatalog` and `OpponentCatalog`.
* Add every new UI text to the table in `scripts/generate-texts.cs` with all five languages (en, pt-BR, es, it, de), then run `dotnet run scripts/generate-texts.cs`; never edit `src/SharedStackDuel/Content/Lang/*.json` by hand. Use Latin-1 characters only and short strings that fit fixed-width menu rows.
* Add rival texts (name, title, rule, intro, win, lose, banter) to every language; tests check enum-derived keys and matching placeholders.
* Keep documentation in sync across `.md`, `.pt-BR.md` and `.ai.md`; if a translation is not possible, update English and state it in the pull request. Documentation must not mention or compare with other games.
* Back balance changes with `BalanceSimulator` results rather than intuition, and update the results table in `docs/04-career-and-balance`.
* Add no images, sounds, music or fonts without redistribution rights; art stays primitive and audio stays synthesized by code.
* Keep `<Version>` in the csproj and `GameInfo.Version` equal when preparing a release (`scripts/publish.ps1` checks this).

For significant changes (new modes, rivals or architecture changes), open an issue first and check consistency with the docs in `docs/`.

Contributions are distributed under the MIT License. The maintainer has final editorial authority.
