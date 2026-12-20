param([switch]$Android,[switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
function Confirm-Exit { if ($LASTEXITCODE -ne 0) {throw "Build failed ($LASTEXITCODE)"} }
npm.cmd --prefix apps/web ci --no-fund --no-audit
Confirm-Exit
npm.cmd --prefix apps/web run build
Confirm-Exit
foreach ($project in 'services/bridge','apps/windows') {
    dotnet publish $project -c Release -r win-x64 --self-contained true -p:DebugType=None -p:DebugSymbols=false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist/FlightPanel
    Confirm-Exit
}
foreach ($file in 'LICENSE','NOTICE','README.md','CONTRIBUTORS.md','SECURITY.md','install.ps1'){Copy-Item -LiteralPath $file -Destination dist/FlightPanel}
New-Item -ItemType Directory dist/FlightPanel/docs -Force | Out-Null
if($Android){
    gradle -p apps/android assembleDebug
    Confirm-Exit
    Copy-Item apps/android/build/outputs/apk/debug/FlightPanel-debug.apk dist/FlightPanel-Android-test.apk
}
if($Test){
    dotnet build tests/Rig -c Release
    Confirm-Exit
    python -X utf8 tests/protocol.py
    Confirm-Exit
    python -X utf8 tests/browser.py
    Confirm-Exit
    $p=Start-Process -FilePath (Resolve-Path dist/FlightPanel/FlightDesk.exe).Path -ArgumentList '--smoke' -WindowStyle Hidden -Wait -PassThru
    if($p.ExitCode -ne 0){throw 'WebView2 smoke test failed'}
}
Copy-Item docs/* dist/FlightPanel/docs
Push-Location dist/FlightPanel
try {
 tar.exe -a -cf ../FlightPanel-Windows-x64.zip FlightDesk.exe FlightPanel.exe actions.json wwwroot licenses LICENSE NOTICE README.md CONTRIBUTORS.md SECURITY.md install.ps1 docs
 Confirm-Exit
}finally{Pop-Location}

