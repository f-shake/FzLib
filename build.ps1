$ErrorActionPreference = 'Stop'

dotnet build FzLib --configuration Release --output ./Publish/libs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet build FzLib.Avalonia/FzLib.Avalonia.csproj --configuration Release --output ./Publish/libs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet pack .\FzLib\FzLib.csproj --configuration Release --output ./Publish/nugets
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet pack .\FzLib.Avalonia\FzLib.Avalonia.csproj --configuration Release --output ./Publish/nugets
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
