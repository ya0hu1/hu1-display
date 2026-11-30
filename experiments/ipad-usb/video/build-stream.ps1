# First run prepare_stream.py. The USB program embeds only the generated test feed.
param([Parameter(Mandatory=$true)][string]$FixtureDirectory)
$ErrorActionPreference='Stop'
$b=(Resolve-Path $FixtureDirectory).Path
$common=@('FragmentFeed.cs','../vdd/Session.cs','../windows/UsbMux.cs','../windows/Pattern.cs')|ForEach-Object {Join-Path $PSScriptRoot $_}
foreach($pair in @('VideoProbe.cs|Hu1.Video60','tests/LoopPeer.cs|LoopPeer')){
    $names=$pair.Split('|');& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /codepage:65001 /r:System.Xml.Linq.dll ("/resource:$b\fixture.pack,hu1.fixture") ("/out:$b\"+$names[1]+'.exe') $common (Join-Path $PSScriptRoot $names[0]);if($LASTEXITCODE){throw 'stream build failed'}
}
