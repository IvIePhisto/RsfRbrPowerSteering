# RSF RBR Power Steering: Development

## Coding Style

Code follows the Microsoft [C# coding conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions) and [C# identifier naming rules and conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names). The repository's [`.editorconfig`](.editorconfig) captures the project-specific choices, such as explicit types unless the type is apparent, `System` usings after project usings, and blank lines before `return` and after blocks.

## Behavioral Details

When both template cars have the same weight, weight scaling is ignored and only lock-to-lock rotation is used, regardless of the selected weight ratio. Equal template rotations give a constant rotation contribution equal to the mean of their drivetrain-adjusted FFB sensitivities. If both weight and rotation match, neither dimension scales the result; target drivetrain scaling still applies.

Personal car sections with zero-padded IDs (such as `[car010]`) in `rallysimfans_personal.ini` are ignored.

Per-car steering rotation overrides in `rallysimfans_personal.ini` are used for rotation choices and FFB calculations. Applying scaling reads current cache rotations and personal overrides for both target cars and selected template cars, using the edited template sensitivities as calculation inputs. Manually edited template rotations remain independent of their former car selection. Calculated FFB sensitivities are clamped to the supported range of 10–5000.

## Tests and limits

On Windows with the .NET 10 SDK, run the Model, Settings, and ViewModel suites with:

```powershell
dotnet test .\src\RsfRbrPowerSteering.sln --blame-hang-timeout 2m
```

The suites use isolated temporary RSF data and disable parallel tests within each assembly because the application uses process-wide working-directory and settings paths. The command above aborts a stalled test host; the test-only async command pump itself has no timeout.

Tests must not duplicate production texts or constant values. Reference the production resource (for example `ViewModelTexts.RangeMessageFormat` formatted with the production bounds), constant (for example `CarFfbSens.MaximumSensitivity`, `AdjustmentsViewModel.AdjustmentDefault`) or `nameof` for property names, so a change in one place does not break several tests. Each production project exposes its internals to its own test project via `InternalsVisibleTo`; make a private constant `internal` rather than repeating its value. Literals remain appropriate for test input data, expected calculation results, and the external or persisted file formats (RSF INI and JSON files, the settings JSON) whose compatibility the tests protect.

Calculation regressions preserve intermediate midpoint-to-even rounding, followed by drivetrain scaling with midpoint-away-from-zero rounding and clamping to 10–5000 before integer conversion. Extreme cache inputs in overflow tests exercise values accepted by the parser, not realistic vehicle specifications. Missing surface sensitivities remain unset. After a failed reload, scaling stays disabled until a successful retry rather than using stale calculations; resetting defaults does not bypass this guard.

Imports update the exportable in-memory snapshot only after the personal INI write succeeds. A subsequent reload failure does not undo the saved import.

These tests cover managed behavior, not WPF rendering or integration with a running RSF installation. Those checks remain manual. Passing tests do not establish exhaustive behavioral coverage; no mutation-testing or numerical coverage threshold is enforced.
