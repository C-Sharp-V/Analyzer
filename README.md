# C#V Analyzer

[![Build status](https://ci.appveyor.com/api/projects/status/d6j74gsp9uisswu4?svg=true)](https://ci.appveyor.com/project/dlebansais/analyzer)
[![codecov](https://codecov.io/gh/C-Sharp-V/Analyzer/graph/badge.svg?token=6J510PQDDF)](https://codecov.io/gh/C-Sharp-V/Analyzer)
[![CodeFactor](https://www.codefactor.io/repository/github/c-sharp-v/analyzer/badge)](https://www.codefactor.io/repository/github/c-sharp-v/analyzer)
[![Mutation testing badge](https://img.shields.io/endpoint?style=flat&url=https%3A%2F%2Fbadge-api.stryker-mutator.io%2Fgithub.com%2FC-Sharp-V%2FAnalyzer%2Fmaster)](https://dashboard.stryker-mutator.io/reports/github.com/C-Sharp-V/Analyzer/master)
[![NuGet](https://img.shields.io/nuget/v/C-Sharp-V.Analyzer.svg)](https://www.nuget.org/packages/C-Sharp-V.Analyzer)

This analyzer enforces rules around the use of new documentation tags that C#V introduces, and reports verification errors in the IDE as a background check.

Where possible, code fixes are also provided to simplify the process of correcting violations.

## Supported platforms

The C#V analyzer package is supported on Windows, Linux and macOS (macOS is untested).

The project platform must be `x64`. `AnyCPU` is *not* supported.

## Setup

Note: step 1 is only required if you want to use the background verification feature. If you only want to use the documentation rules, you can skip it.

1. Install the [Verification][csharpv-verification-setup] package.

2. Reference this package:

```xml
<ItemGroup>
    <PackageReference Include="C-Sharp-V.Analyzer" Version="2.3.0">
        <PrivateAssets>all</PrivateAssets>
    </PackageReference>
</ItemGroup>
```

3. Enable the `GenerateDocumentationFile` property in your project file (if not already done in step 1):

```xml
<PropertyGroup>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
</PropertyGroup>
```

The analyzer relies on this property to verify the documentation tags.

## Diagnostics

The table below lists all the diagnostics that this analyzer can report. If a diagnostic is only reported when the [C#V compiler][csharpv-compiler] is used, it is noted in the "Compilers" column.

All diagnostics except [CSV2100](Doc/CSV2100.md) are reported as warnings by default. CSV2100 is reported as an informational message.

Diagnostic | Summary | Category | Code fix | Compilers
-----------|---------|----------|----------|----------
[CSV1000](Doc/CSV1000.md) | Tag `<exception>` is obsolete | Documentation | Yes | C#V only
[CSV1001](Doc/CSV1001.md) | Method may throw undocumented exception | Documentation | No | All
[CSV1002](Doc/CSV1002.md) | Method is documenting an exception it cannot throw | Documentation | No | All
[CSV1003](Doc/CSV1003.md) | Local variable 'result' is not the return value | Naming | No | C#V only
[CSV1004](Doc/CSV1004.md) | The C#V compiler requires GenerateDocumentationFile | Documentation | No | C#V only
[CSV1005](Doc/CSV1005.md) | Method declared not to throw may throw | Documentation | No | All
[CSV2000](Doc/CSV2000.md) | Contract tag not supported on this member | Documentation | No | All
[CSV2001](Doc/CSV2001.md) | Malformed precondition | Documentation | No | All
[CSV2002](Doc/CSV2002.md) | Exception is not a type | Documentation | No | All
[CSV2003](Doc/CSV2003.md) | Invalid exception type | Documentation | No | All
[CSV2004](Doc/CSV2004.md) | Invalid condition in precondition | Contracts | No | C#V only
[CSV2005](Doc/CSV2005.md) | Malformed postcondition | Documentation | No | All
[CSV2006](Doc/CSV2006.md) | Invalid condition in postcondition | Contracts | No | C#V only
[CSV2007](Doc/CSV2007.md) | Description should end with a period | Documentation | No | All
[CSV2008](Doc/CSV2008.md) | Malformed nothrow | Documentation | No | All
[CSV2009](Doc/CSV2009.md) | Duplicate nothrow | Documentation | No | All
[CSV2010](Doc/CSV2010.md) | Nothrow with exception tags | Documentation | No | All
[CSV2011](Doc/CSV2011.md) | Invalid accessor | Documentation | No | All
[CSV2012](Doc/CSV2012.md) | Invariant tag not supported on this member | Documentation | No | All
[CSV2013](Doc/CSV2013.md) | Malformed invariant | Documentation | No | All
[CSV2014](Doc/CSV2014.md) | Invalid condition in invariant | Contracts | No | C#V only
[CSV2015](Doc/CSV2015.md) | Invariant reads mutable state | Contracts | No | C#V only
[CSV2016](Doc/CSV2016.md) | Old value is the same as the current value | Contracts | No | C#V only
[CSV2100](Doc/CSV2100.md) | Contract tags out of order | Style | Yes | All
[CSV3000](Doc/CSV3000.md) | Code contract error | Contracts | No | All

### Background verification

[CSV3000](Doc/CSV3000.md) is reported when a verification error is detected in the code. This background verification starts after 15 seconds of inactivity, and can take some time.

If you installed the Verification package in step 1 but want to disable the background verification, add the following property to your project file:

```xml
<PropertyGroup>
    <CawdBackgroundVerify>false</CawdBackgroundVerify>
</PropertyGroup>
```

Alternatively, you can set the severity of [CSV3000](Doc/CSV3000.md) to `None` in the ruleset file of your project. This will not prevent the background verification from running, but the result will not be presented.

[csharpv-verification-setup]: https://github.com/C-Sharp-V/Verification/blob/master/README.md#setup
[csharpv-compiler]: https://github.com/C-Sharp-V/roslyn
