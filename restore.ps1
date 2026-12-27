# Get the Windows x64 runtime dependencies. Build from the root of a clean checkout.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force -Path '.cache','app','app/transcribe' | Out-Null
function Get-SkyDependency([string]$file,[string]$url,[string]$hash) {
    $path = Join-Path '.cache' $file
    if (!(Test-Path -LiteralPath $path) -or (Get-FileHash -LiteralPath $path).Hash -ne $hash) {
        & curl.exe -fsSL --retry 3 --proto '=https' --proto-redir '=https' $url -o $path
        if ($LASTEXITCODE) { throw "Download failed for $file" }
    }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $hash) { throw "Checksum mismatch for $file" }
    if ($file.EndsWith('.zip')) {
        $dir = Join-Path '.cache' ([IO.Path]::GetFileNameWithoutExtension($file))
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
        & tar.exe -xf $path -C $dir
        if ($LASTEXITCODE) { throw "Extraction failed for $file" }
    } else {
        Copy-Item -LiteralPath $path -Destination 'app/transcribe' -Force
    }
}

Get-SkyDependency 'naudio.zip' 'https://api.nuget.org/v3-flatcontainer/naudio/1.10.0/naudio.1.10.0.nupkg' 'E4A80EED41DAD794695F9C114432DE4667D20BDFA80825AA94D159708CF29217'
Get-SkyDependency 'microsoft.web.webview2.zip' 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.3537.50/microsoft.web.webview2.1.0.3537.50.nupkg' '5EA526BBD728ADDA0DA4D31219267E96460494A427E4894C4E09D9F320F4B9AA'
Get-SkyDependency 'whisper.zip' 'https://github.com/ggml-org/whisper.cpp/releases/download/v1.8.2/whisper-bin-x64.zip' 'B1514EBC099765E39FA37EB780B92A140A94C86BB0B3B3D98226B38825979732'
Get-SkyDependency 'small.en.bin' 'https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small.en-q5_1.bin' 'BFDFF4894DCB76BBF647D56263EA2A96645423F1669176F4844A1BF8E478AD30'
Get-SkyDependency 'silero.bin' 'https://huggingface.co/ggml-org/whisper-vad/resolve/main/ggml-silero-v5.1.2.bin' '29940D98D42B91FBD05CE489F3ECF7C72F0A42F027E4875919A28FB4C04EA2CF'

Copy-Item -LiteralPath '.cache/naudio/lib/net35/NAudio.dll','.cache/microsoft.web.webview2/build/native/x64/WebView2Loader.dll' -Destination 'app' -Force
foreach ($file in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll') {
    Copy-Item -LiteralPath ".cache/microsoft.web.webview2/lib/net462/$file" -Destination 'app' -Force
}
foreach ($file in 'ggml.dll','ggml-base.dll','ggml-cpu.dll','whisper.dll','whisper-cli.exe') {
    Copy-Item -LiteralPath ".cache/whisper/Release/$file" -Destination 'app/transcribe' -Force
}
& .\src\build.ps1
Set-Location $PSScriptRoot
Write-Output 'Built app\Sky.exe'
