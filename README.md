# RSF RBR Power Steering

This utility is for Richard Burns Rally (RBR) as distributed by [RallySimFan.hu (RSF)](https://rallysimfans.hu). It allows to set the force-feedback (FFB) sensitivity for all cars that you have driven previously, based on the lock-to-lock rotation of the steering wheel and/or the vehicle weight. Additional scaling can be applied depending on drive-train and surface.

![Screenshot of RSF RBR Power Steering](Screenshot.png)

## Instructions

### Prerequisites

This utility uses [.NET 8](https://dotnet.microsoft.com/en-us/download/dotnet/8.0). If it is not yet installed, the utility should let you download it on start. If this fails please refer to the link.

### Installation

Put the executable into your RSF RBR directory.

If you want to share the utility between different installations put it anywhere and refer to Usage for more details.

### Usage

Start the executable; the working directory has to be your RSF RBR directory.

For sharing the same executable between different installations you can create one shortcut to the utility per installation, setting the working directory to each installation directory respectively.

When both template cars have the same weight, weight scaling is ignored and only lock-to-lock rotation is used, regardless of the selected weight ratio. Equal template rotations give a constant rotation contribution equal to the mean of their drivetrain-adjusted FFB sensitivities. If both weight and rotation match, neither dimension scales the result; target drivetrain scaling still applies.

Personal car sections with zero-padded IDs (such as `[car010]`) in `rallysimfans_personal.ini` are ignored.

Per-car steering rotation overrides in `rallysimfans_personal.ini` are used for rotation choices and FFB calculations. Applying scaling reads current cache rotations and personal overrides for both target cars and selected template cars, using the edited template sensitivities as calculation inputs. Manually edited template rotations remain independent of their former car selection. Calculated FFB sensitivities are clamped to the supported range of 10–5000.

## Contribution

Reporting issues for bugs and feature requests through GitHub is appreciated. Pull requests will gladly be considered.

### Tests and limits

On Windows with the .NET 8 SDK, run the Model, Settings, and ViewModel suites with:

```powershell
dotnet test .\src\RsfRbrPowerSteering.sln --blame-hang-timeout 2m
```

The suites use isolated temporary RSF data and disable parallel tests within each assembly because the application uses process-wide working-directory and settings paths. The command above aborts a stalled test host; the test-only async command pump itself has no timeout.

Calculation regressions preserve intermediate midpoint-to-even rounding, followed by drivetrain scaling with midpoint-away-from-zero rounding and clamping to 10–5000 before integer conversion. Extreme cache inputs in overflow tests exercise values accepted by the parser, not realistic vehicle specifications. Missing surface sensitivities remain unset. After a failed reload, scaling stays disabled until a successful retry rather than using stale calculations; resetting defaults does not bypass this guard.

Imports update the exportable in-memory snapshot only after the personal INI write succeeds. A subsequent reload failure does not undo the saved import.

These tests cover managed behavior, not WPF rendering or integration with a running RSF installation. Those checks remain manual. Passing tests do not establish exhaustive behavioral coverage; no mutation-testing or numerical coverage threshold is enforced.

## License

For details see the file [`LICENSE.txt`](https://raw.githubusercontent.com/IvIePhisto/RsfRbrPowerSteering/main/LICENSE.txt).

[**CC BY-NC 4.0** ATTRIBUTION-NONCOMMERCIAL 4.0 INTERNATIONAL](https://creativecommons.org/licenses/by-nc/4.0/)

### You are free to:
- **Share** — copy and redistribute the material in any medium or format
- **Adapt** — remix, transform, and build upon the material

The licensor cannot revoke these freedoms as long as you follow the license terms.

### Under the following terms:

- **Attribution** — You must give [appropriate credit](https://creativecommons.org/licenses/by-nc/4.0/#ref-appropriate-credit), provide a link to the license, and [indicate if changes were made](https://creativecommons.org/licenses/by-nc/4.0/#ref-indicate-changes). You may do so in any reasonable manner, but not in any way that suggests the licensor endorses you or your use.
- **NonCommercial** — You may not use the material for [commercial purposes](https://creativecommons.org/licenses/by-nc/4.0/#ref-commercial-purposes).
- **No additional restrictions** — You may not apply legal terms or [technological measures](https://creativecommons.org/licenses/by-nc/4.0/#ref-technological-measures) that legally restrict others from doing anything the license permits.

### Notices:
You do not have to comply with the license for elements of the material in the public domain or where your use is permitted by an applicable [exception or limitation](https://creativecommons.org/licenses/by-nc/4.0/#ref-exception-or-limitation).

No warranties are given. The license may not give you all of the permissions necessary for your intended use. For example, other rights such as [publicity, privacy, or moral rights](https://creativecommons.org/licenses/by-nc/4.0/#ref-publicity-privacy-or-moral-rights) may limit how you use the material.
