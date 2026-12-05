$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
dotnet run --project "$root/tests/Pixicon.UiTests/Pixicon.UiTests.csproj"
