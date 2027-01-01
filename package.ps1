$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try{
    .\build.ps1
    Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
    $root="$PWD\dist\BatCursorWindows"
    $archive="$PWD\dist\installer.payload"
    $stream=[IO.File]::Create($archive)
    try{
        $zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
        try{
            foreach($file in Get-ChildItem $root -Recurse -File){
                $rel=$file.FullName.Substring($root.Length+1).Replace('\','/')
                if($rel -match '^(Bat Cursor Windows\.exe|project\.json|yarasa\.ico|animasyonlar(_sticker)?/\w+\.gif|motion/animasyonlar(_sticker)?/\w+\.gz)$'){
                    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$file.FullName,$rel)
                }
            }
            if($zip.Mode -ne 'Create'){throw 'Zip failure'}
        }finally{$zip.Dispose()}
    }finally{$stream.Dispose()}
    $fw="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319"
    & "$fw\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:yarasa.ico /win32manifest:setup.manifest /reference:System.IO.Compression.dll,System.Windows.Forms.dll,Microsoft.CSharp.dll /resource:dist\installer.payload,payload.zip /out:dist\Setup.exe Setup.cs
    if($LASTEXITCODE){throw 'Setup build failed'}
}finally{Pop-Location}