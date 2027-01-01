# Use once per release. Ordinary builds keep the current version.
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $source=[IO.File]::ReadAllText("$PWD\Desktop.cs")
    if($source -notmatch 'AssemblyVersion\("(\d+\.\d+\.\d+)\.0"\)'){throw 'Missing assembly version'}
    $old=$Matches[1]
    $v=[version]$old
    if($v.Build -ge 9){$next="$($v.Major).$($v.Minor+1).1"}else{$next="$($v.Major).$($v.Minor).$($v.Build+1)"}
    $changes=@{}
    foreach($file in 'Desktop.cs','Setup.cs'){
        $data=[IO.File]::ReadAllText("$PWD\$file")
        if(!$data.Contains($old)){throw "Version mismatch in $file"}
        $changes[$file]=$data.Replace($old,$next)
    }
    foreach($file in $changes.Keys){
        [IO.File]::WriteAllText("$PWD\$file",$changes[$file],[Text.UTF8Encoding]::new($true))
    }
    Write-Output "$old -> $next"
    .\package.ps1
} finally { Pop-Location }