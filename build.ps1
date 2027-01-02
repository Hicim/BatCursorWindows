$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    if (!(Test-Path "$fw\csc.exe")) { $fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
    $out = Join-Path $PSScriptRoot 'dist\BatCursorWindows'
    New-Item -ItemType Directory -Path $out -Force | Out-Null
    & "$fw\csc.exe" /nologo /codepage:65001 /platform:x86 /optimize+ "/lib:$fw\WPF" /reference:WindowsBase.dll,UIAutomationClient.dll,UIAutomationTypes.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Web.Extensions.dll /resource:moments.bin,moments.bin /resource:scarf.bin,scarf.bin /target:winexe /win32icon:yarasa.ico /win32manifest:app.manifest "/out:$out\Bat Cursor Windows.exe" YarasaCursorApp.cs Companions.cs Desktop.cs Release.cs Glass.cs Life.cs Moments.cs Sounds.cs Friday.cs Activities.cs
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    Copy-Item -LiteralPath yarasa.ico,project.json -Destination $out -Force
    foreach ($dir in 'animasyonlar','animasyonlar_sticker') {
        New-Item -ItemType Directory -Path "$out\$dir","$out\motion\$dir" -Force | Out-Null
        foreach ($clip in Get-ChildItem -LiteralPath $dir -File -Filter '*.gif') {
            Copy-Item -LiteralPath $clip.FullName -Destination "$out\$dir" -Force
            $pack = "motion\$dir\$($clip.BaseName).gz"
            if (Test-Path -LiteralPath $pack) {
                Copy-Item -LiteralPath $pack -Destination "$out\motion\$dir" -Force
            }
        }
    }
    Write-Output "$out\Bat Cursor Windows.exe"
} finally { Pop-Location }

