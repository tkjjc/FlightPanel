$ErrorActionPreference='Stop'
$dest=Join-Path $env:LOCALAPPDATA 'Programs/FlightPanel-0.1.0'
if(Test-Path -LiteralPath $dest){throw 'FlightPanel-0.1.0 already exists. Use FlightDesk.exe from the extracted folder.'}
New-Item -ItemType Directory -Path $dest | Out-Null
foreach($name in 'FlightDesk.exe','FlightPanel.exe','actions.json','wwwroot','licenses','LICENSE','NOTICE','README.md','CONTRIBUTORS.md','SECURITY.md','docs'){
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $dest -Recurse
}
$folder=[Environment]::GetFolderPath('Programs')
$path=Join-Path $folder 'FlightPanel 0.1.0.lnk'
if(!(Test-Path -LiteralPath $path)){
    $s=(New-Object -ComObject WScript.Shell).CreateShortcut($path)
    $s.TargetPath=Join-Path $dest 'FlightDesk.exe'
    $s.WorkingDirectory=$dest
    $s.Save()
}
Write-Host "Installed in $dest"
