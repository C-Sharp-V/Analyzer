@echo off

setlocal

call ..\..\Certification\set_tokens.bat

set PROJECTNAME=Analyzers
set TESTPROJECTNAME=%PROJECTNAME%.Test
set CSHARPVTESTPROJECTNAME=%PROJECTNAME%.CSharpV.Test
set PLATFORM=x64
set CONFIGURATION=Debug
rem The target framework aliases of the two builds, one for each version of Roslyn.
set OLDFRAMEWORK=roslyn5.3
set FRAMEWORK=roslyn5.12
set OLDRESULTFILENAME=Coverage-%PROJECTNAME%.%OLDFRAMEWORK%.xml
set OLDRESULTFILEPATH="%~dp0Test\%TESTPROJECTNAME%\bin\%PLATFORM%\%CONFIGURATION%\%OLDFRAMEWORK%\%OLDRESULTFILENAME%"
set RESULTFILENAME=Coverage-%PROJECTNAME%.%FRAMEWORK%.xml
set RESULTFILEPATH="%~dp0Test\%TESTPROJECTNAME%\bin\%PLATFORM%\%CONFIGURATION%\%FRAMEWORK%\%RESULTFILENAME%"
set CSHARPVRESULTFILENAME=Coverage-%PROJECTNAME%.CSharpV.xml
set CSHARPVRESULTFILEPATH="%~dp0Test\%CSHARPVTESTPROJECTNAME%\bin\%PLATFORM%\%CONFIGURATION%\%FRAMEWORK%\%CSHARPVRESULTFILENAME%"

set REPORTGENERATOR_VERSION=5.4.1
set REPORTGENERATOR=ReportGenerator.%REPORTGENERATOR_VERSION%
set REPORTGENERATOR_EXE=".\packages\%REPORTGENERATOR%\tools\net8.0\ReportGenerator.exe"

nuget install ReportGenerator -Version %REPORTGENERATOR_VERSION% -OutputDirectory packages
dotnet tool install -g dotnet-stryker --version 4.16.0

if not exist %REPORTGENERATOR_EXE% goto error_package_not_found

if exist ".\Test\%TESTPROJECTNAME%\publish" rd /S /Q ".\Test\%TESTPROJECTNAME%\publish"

dotnet build ./Test/%TESTPROJECTNAME% /p:Platform=%PLATFORM% -c %CONFIGURATION%
dotnet build ./Test/%CSHARPVTESTPROJECTNAME% /p:Platform=%PLATFORM% -c %CONFIGURATION% -f %FRAMEWORK%

if exist .\Test\%TESTPROJECTNAME%\*.log del .\Test\%TESTPROJECTNAME%\*.log
if exist .\Test\%CSHARPVTESTPROJECTNAME%\*.log del .\Test\%CSHARPVTESTPROJECTNAME%\*.log
if exist %OLDRESULTFILEPATH% del %OLDRESULTFILEPATH%
if exist %RESULTFILEPATH% del %RESULTFILEPATH%
if exist %CSHARPVRESULTFILEPATH% del %CSHARPVRESULTFILEPATH%

rem A failed Debug.Assert ends the run with a negative exit code, which "if errorlevel 1" does not detect.
rem Each run writes its own report, since two runs cannot write the same file. The reports are merged below. The two builds are tested one after the other, since some tests are skipped when another run has started a CAWD compiler.
dotnet test --project ./Test/%TESTPROJECTNAME% --no-build -p:Platform=%PLATFORM% -c %CONFIGURATION% -f %OLDFRAMEWORK% --output Detailed --coverage --coverage-output-format cobertura --coverage-output %OLDRESULTFILEPATH%
if not "%errorlevel%"=="0" goto error_tests_failed
dotnet test --project ./Test/%TESTPROJECTNAME% --no-build -p:Platform=%PLATFORM% -c %CONFIGURATION% -f %FRAMEWORK% --output Detailed --coverage --coverage-output-format cobertura --coverage-output %RESULTFILEPATH%
if not "%errorlevel%"=="0" goto error_tests_failed
dotnet test --project ./Test/%CSHARPVTESTPROJECTNAME% --no-build -p:Platform=%PLATFORM% -c %CONFIGURATION% -f %FRAMEWORK% --output Detailed --coverage --coverage-output-format cobertura --coverage-output %CSHARPVRESULTFILEPATH%
if not "%errorlevel%"=="0" goto error_tests_failed

%REPORTGENERATOR_EXE% -reports:%OLDRESULTFILEPATH%;%RESULTFILEPATH%;%CSHARPVRESULTFILEPATH% -targetdir:.\CoverageReports -reporttypes:Html;TextSummary "-assemblyfilters:+CSharpV.Analyzers;+CSharpV.CodeFixes" "-filefilters:-*.g.cs;-*Resources.Designer.cs;-*CSharpV.Analyzers.Resources.cs;-*CSharpV.CodeFixes.Resources.cs;-*\C-Sharp-V.StrykerTools\*"

rem Both test projects run in the same session, so that a mutant counts as killed when the tests of either compiler kill it. Only the build for the most recent Roslyn is mutated, since it has all the code of the other one.
rem Stryker does not support target framework aliases: MutationTest replaces them with regular target frameworks in the projects, which are restored again afterwards.
set MutationTest=true
dotnet stryker --test-project ".\Test\%TESTPROJECTNAME%\%TESTPROJECTNAME%.csproj" --test-project ".\Test\%CSHARPVTESTPROJECTNAME%\%CSHARPVTESTPROJECTNAME%.csproj" --config-file ".\Test\%TESTPROJECTNAME%\stryker-config.json" --configuration:%CONFIGURATION% --reporter progress --reporter html --reporter json  --reporter dashboard --dashboard-api-key "%CSHARPV_ANALYZER_STRYKER_TOKEN%" --version master --output ".\Test\%TESTPROJECTNAME%"
set MutationTest=
dotnet restore
if exist .\Test\%TESTPROJECTNAME%\.gitignore del .\Test\%TESTPROJECTNAME%\.gitignore

echo.
echo Coverage:
if exist .\CoverageReports\Summary.txt findstr /C:"coverage: " .\CoverageReports\Summary.txt
echo Mutation Score:
rem The score is printed once all runs are over, since the output of the runs is too long to find them. Errors and ignored mutants are not part of the score.
powershell -NoProfile -Command "foreach ($Name in @('\')) { $Path = '.\Test\%TESTPROJECTNAME%' + $Name + 'reports\mutation-report.json'; if (-not (Test-Path $Path)) { Write-Host ('  %PROJECTNAME%: no mutation report'); continue }; $Count = @{}; foreach ($File in (Get-Content -Raw $Path | ConvertFrom-Json).files.PSObject.Properties) { foreach ($Mutant in $File.Value.mutants) { $Count[$Mutant.status] = 1 + $Count[$Mutant.status] } }; $Detected = [int]$Count['Killed'] + [int]$Count['Timeout']; $Total = $Detected + [int]$Count['Survived'] + [int]$Count['NoCoverage']; $Score = if ($Total -gt 0) { (100 * $Detected / $Total).ToString('F2') + '%%' } else { 'n/a' }; Write-Host ('  {0}: {1} ({2} killed, {3} timeout, {4} survived, {5} no coverage)' -f $Score, '%PROJECTNAME%', [int]$Count['Killed'], [int]$Count['Timeout'], [int]$Count['Survived'], [int]$Count['NoCoverage']) }"

goto end

:error_package_not_found
echo ERROR: ReportGenerator not found.
goto end

:error_tests_failed
echo ERROR: Tests failed.
goto end

:end
if exist *.log del *.log
if exist *Result*.xml del *Result*.xml
