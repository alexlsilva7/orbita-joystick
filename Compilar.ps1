param([switch]$Publicar,[switch]$Testar,[string]$Raiz)
$ErrorActionPreference='Stop'
if (!$Raiz) {
    $Raiz = if (Test-Path -LiteralPath 'M:\ControleX05\sdk\dotnet.exe') { 'M:\ControleX05' } else { Join-Path $env:LOCALAPPDATA 'OrbitaBuild' }
}
$sdkPrivado=Join-Path $Raiz 'sdk\dotnet.exe'
if (Test-Path -LiteralPath $sdkPrivado) {
    $env:DOTNET_ROOT=Join-Path $Raiz 'sdk'
    $dotnet=$sdkPrivado
    $env:Path=$env:DOTNET_ROOT+';'+$env:Path
} else {
    $comando=Get-Command dotnet -ErrorAction SilentlyContinue
    if (!$comando) { throw 'Instale o SDK .NET 10 ou informe -Raiz com sdk\dotnet.exe.' }
    $dotnet=$comando.Source
}
$env:DOTNET_CLI_HOME=Join-Path $Raiz 'cli'
$env:NUGET_PACKAGES=Join-Path $Raiz 'packages'
$env:NUGET_HTTP_CACHE_PATH=Join-Path $Raiz 'cache'
$env:NUGET_SCRATCH=Join-Path $Raiz 'scratch'
$env:TEMP=$env:TMP=Join-Path $Raiz 'temp'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
$env:DOTNET_NOLOGO='1'
$env:X05_BUILD=Join-Path $Raiz 'build'
New-Item -Path $env:TEMP -ItemType Directory -Force | Out-Null
Push-Location $PSScriptRoot
try {
    & $dotnet build -c Release --nologo -p:NuGetAudit=false
    if($LASTEXITCODE){throw 'Erro na compilacao'}
    if($Testar){
        & $dotnet "$env:X05_BUILD\bin\Release\net10.0-windows\Orbita.dll" --test "$Raiz\testes"
        if($LASTEXITCODE){throw 'Falha nos testes'}
        Get-Content "$Raiz\testes\resultado.txt"
    }
    if($Publicar){
        & $dotnet publish -c Release -r win-x64 --self-contained true -o "$Raiz\Orbita" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=false -p:DebugType=None -p:EnableCompressionInSingleFile=true
        if($LASTEXITCODE){throw 'Erro ao publicar'}
        Copy-Item -LiteralPath "$PSScriptRoot\README.md" -Destination "$Raiz\Orbita\Guia.md"
        New-Item -ItemType Directory -Force -Path "$Raiz\Orbita\docs" | Out-Null
        Copy-Item -LiteralPath "$PSScriptRoot\docs\perfis.png" -Destination "$Raiz\Orbita\docs\perfis.png"
        Copy-Item -LiteralPath "$PSScriptRoot\docs\icone.png" -Destination "$Raiz\Orbita\docs\icone.png"
        Compress-Archive -Path "$Raiz\Orbita\*" -DestinationPath "$Raiz\Orbita-win-x64.zip" -Force
    }
} finally { Pop-Location }
