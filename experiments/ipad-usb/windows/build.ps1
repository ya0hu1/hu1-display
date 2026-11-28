# Build only the standalone, synthetic USB test sender. No downloads or hardware access.
[CmdletBinding()]
param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'bin'))
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$files = @('Probe.cs','UsbMux.cs','Pattern.cs','ProbeTests.cs','LoopbackTest.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
& $csc /nologo /codepage:65001 /target:exe /r:System.Xml.Linq.dll ('/out:' + (Join-Path $OutputDirectory 'Hu1.IpadProbe.exe')) $files
if ($LASTEXITCODE -ne 0) { throw 'iPad probe build failed' }
