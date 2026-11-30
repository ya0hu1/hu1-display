# Standalone .NET Framework lab. No download or driver / layout changes.
param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'bin'))
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$sources = @('Preview.cs','Session.cs','LiveSession.cs','CompactFrame.cs','LiveTiming.cs','Routes.cs','Capture.cs','CursorMark.cs','Checks.cs','DemoCard.cs','../windows/UsbMux.cs','../windows/Pattern.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /optimize+ /codepage:65001 /target:exe /r:System.Xml.Linq.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ('/out:'+(Join-Path $OutputDirectory 'Hu1.VddPreview.exe')) $sources
if ($LASTEXITCODE -ne 0) { throw 'Preview build failed' }
