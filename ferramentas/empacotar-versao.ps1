# Compila e monta o dist\Winfy.zip, o arquivo que vai na página de versões.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$dir = "$root\dist\Winfy"
if (Test-Path "$root\dist") { Remove-Item "$root\dist" -Recurse -Force }
New-Item -ItemType Directory -Force "$dir\docs" | Out-Null
& "$root\compilar.ps1" -saida "$dir\Winfy.exe"
Copy-Item "$root\Microsoft.Web.WebView2.*.dll", "$root\WebView2Loader.dll", "$root\app.ico", "$root\LICENSE", "$PSScriptRoot\LEIA-ME.txt", "$root\LICENCAS-DE-TERCEIROS.md" $dir
Copy-Item "$root\ui", "$root\licencas" $dir -Recurse
Copy-Item "$root\docs\USO.md" "$dir\docs"
Compress-Archive $dir "$root\dist\Winfy.zip"
Get-FileHash "$root\dist\Winfy.zip" -Algorithm SHA256 | Format-List Hash
