# Offline synthetic H.264 probe, x64 Windows, no download or capture.
param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'bin'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$gac="$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL"
$refs=@(foreach($lib in @('System.Runtime','System.Runtime.InteropServices.WindowsRuntime')){
    '/r:'+(Get-ChildItem "$gac\$lib\*\$lib.dll" | Select-Object -First 1).FullName
})
foreach($lib in @('Foundation','Media','Storage')){$refs+="/r:$env:WINDIR\System32\WinMetadata\Windows.$lib.winmd"}
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize+ /platform:x64 ('/out:'+(Join-Path $OutputDirectory 'Synthetic60.exe')) $refs (Join-Path $PSScriptRoot 'Synthetic60.cs')
if($LASTEXITCODE){throw 'Synthetic60 build failed'}
