# C#V Analyzer

Roslyn-based analysis of documentation tags to support code contracts.

## Supported platforms

The C#V analyzer package is supported on Windows, Linux and macOS (macOS is untested).

The project platform must be `x64`. `AnyCPU` is *not* supported.

## Setup

Note: step 1 is only required if you want to use the background verification feature. If you only want to use the documentation rules, you can skip it.

1. Install the [Verification][csharpv-verification-setup] package.

2. Reference this package:

```xml
<ItemGroup>
    <PackageReference Include="C-Sharp-V.Analyzer" Version="2.2.1">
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

## Documentation

See the [full documentation][csharpv-analyzer-readme] for the list of diagnostics and how to disable the background verification.

[csharpv-verification-setup]: https://github.com/C-Sharp-V/Verification/blob/master/README.md#setup
[csharpv-analyzer-readme]: https://github.com/C-Sharp-V/Analyzer/blob/master/README.md
