# SoftcoreHideout

SoftcoreHideout is a Single Player Tarkov (SPT) mod designed to bring hideout upgrade requirements in parity with the live version of Escape from Tarkov.

## Features

- **Removes Hardcore FIR Requirements Per Hideout Module Stage**: Eliminates the FIR requirement for some of the more generic items in the hidout. This should follow the same requirements as live PVP tarkov. 

## Requirements

- SPT 5.0.x. Version 2.0.0 and later only load on SPT 5.0; use 1.0.0 for SPT 4.0.

## Installation

1. Download the latest release.
2. Extract the contents into your SPT installation mod folder (`SPT/SPT_Runtime/user/mods/`).
3. Ensure the folder structure is correct (`mods/SoftcoreHideout/Config`).

## Building

Build against the `SPTushonka.*` server packages from nuget.org with the .NET 10 (or .NET 11) SDK:

```
dotnet build -c Release
```
