param([switch]$SmokeTest)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
$dest=(Resolve-Path ..\app).Path
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@('System.Net.Http.dll','System.Web.Extensions.dll','netstandard.dll')
foreach($lib in 'System.Speech','UIAutomationClient','UIAutomationTypes','WindowsBase'){
 $refs+=(Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\$lib" -Filter "$lib.dll" -Recurse | Select-Object -First 1).FullName
}
foreach($lib in 'NAudio','Microsoft.Web.WebView2.Core','Microsoft.Web.WebView2.WinForms'){
 $refs+="$dest\$lib.dll"
}
$flags=$refs | ForEach-Object {"/reference:$_"}
$binary = if ($SmokeTest) { 'Smoke.exe' } else { 'Sky.exe' }
[string[]]$target = if ($SmokeTest) { @('/target:exe','/main:SmokeRunner','..\tests\Smoke.cs') } else { @('/target:winexe') }
& "$fx\csc.exe" /nologo /codepage:65001 /platform:x64 /optimize+ "/out:$dest\$binary" /resource:app.js /resource:lens.js /resource:lens.frag /resource:Sky.html /resource:matrix.c @flags @target *.cs
if ($LASTEXITCODE) { throw 'Build failed' }
if ($SmokeTest) {
    & "$dest\$binary"
    if ($LASTEXITCODE) { throw 'Smoke tests failed' }
}
} finally {
    Pop-Location
}

