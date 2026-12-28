# Testa a bandeja com aparelhos simulados. Não muda nada no Windows. Precisa do Node.
param([string]$pasta = "$env:TEMP\winfy-bandeja")
$ErrorActionPreference = 'Stop'
$raiz = Split-Path (Split-Path $PSScriptRoot)
New-Item -ItemType Directory -Force $pasta | Out-Null
& "$raiz\compilar.ps1" -saida "$pasta\testes.exe" -testes $PSScriptRoot -principal Winfy.Tray.Tests.Tests
node "$PSScriptRoot\gerar.mjs" $pasta
& "$pasta\testes.exe" (Get-ChildItem "$pasta\*.txt").FullName
exit $LASTEXITCODE
