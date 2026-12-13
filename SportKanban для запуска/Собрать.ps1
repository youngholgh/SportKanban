$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repository 'src\SportKanban.Desktop\SportKanban.Desktop.csproj'
$output = Join-Path $repository 'artifacts\SportKanban для запуска'

dotnet publish $project -c Release -r win-x64 --self-contained true -o $output
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Демонстрационный план.json') -Destination $output
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'План для защиты.db') -Destination $output
Write-Output $output
