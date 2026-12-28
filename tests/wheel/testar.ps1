# Testa as roletas. Com -arquivos PASTA, converte cada arquivo dela para todos os formatos (o original não muda).
param([string]$pasta = "$env:TEMP\winfy-roletas", [string]$arquivos = '')
$ErrorActionPreference = 'Stop'
$raiz = Split-Path (Split-Path $PSScriptRoot)
New-Item -ItemType Directory -Force $pasta | Out-Null
& "$raiz\compilar.ps1" -saida "$pasta\testes.exe" -testes $PSScriptRoot -principal Winfy.Wheel.Tests.ConvertTests
if ($arquivos) { & "$pasta\testes.exe" "$raiz\ffmpeg\ffmpeg.exe" $arquivos } else { & "$pasta\testes.exe" }
exit $LASTEXITCODE
