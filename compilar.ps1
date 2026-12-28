# Compila o Winfy.exe com o compilador C# que já vem no Windows.
# Os testes usam o mesmo script: -testes PASTA -principal CLASSE.
param([string]$saida = "$PSScriptRoot\Winfy.exe", [string]$testes = '', [string]$principal = 'Winfy.Program')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$meta = "$env:WINDIR\System32\WinMetadata"

$opts = '/nologo', '/platform:x64', '/optimize+', '/codepage:65001', "/main:$principal", "/out:$saida", "/lib:$net\WPF"
$opts += 'System.Web.Extensions', 'System.Windows.Forms', 'System.Drawing', 'System.Management', 'UIAutomationClient', 'UIAutomationTypes', 'WindowsBase' | ForEach-Object { "/r:$_.dll" }
$opts += 'Core', 'WinForms' | ForEach-Object { "/r:$root\Microsoft.Web.WebView2.$_.dll" }
# Rádios, rede e música usam as interfaces do próprio Windows 11.
$opts += 'System.Runtime', 'System.Runtime.InteropServices.WindowsRuntime', 'System.Runtime.WindowsRuntime' | ForEach-Object { "/r:$net\$_.dll" }
$opts += 'Foundation', 'Devices', 'Media', 'Networking', 'Storage', 'Data', 'Graphics', 'Globalization' | ForEach-Object { "/r:$meta\Windows.$_.winmd" }

$sources = @("/recurse:$root\src\*.cs")
if ($testes) { $opts += '/target:exe', '/nowarn:0649'; $sources += "$testes\*.cs" }
else { $opts += '/target:winexe', "/win32manifest:$root\app.manifest", "/win32icon:$root\app.ico" }
& "$net\csc.exe" $opts $sources
if ($LASTEXITCODE -ne 0) { throw 'Falha na compilação' }
