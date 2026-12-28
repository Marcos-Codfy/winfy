# Testa tema, barra e janela com um Windows simulado. Só cria e apaga uma chave de teste no registro.
param([string]$pasta = "$env:TEMP\winfy-core")
$ErrorActionPreference = 'Stop'
$raiz = Split-Path (Split-Path $PSScriptRoot)
New-Item -ItemType Directory -Force $pasta | Out-Null
& "$raiz\compilar.ps1" -saida "$pasta\testes.exe" -testes $PSScriptRoot -principal Winfy.Tests.CoreTests
& "$pasta\testes.exe" "$raiz\src"
exit $LASTEXITCODE
