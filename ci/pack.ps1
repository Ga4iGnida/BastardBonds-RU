param([Parameter(Mandatory=$true)][string]$Destination)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$files=@('Install.exe','Install.cmd','Uninstall.cmd','Setup.exe','BBRussian.dll','Mono.Cecil.dll','Build.cmd','BuildInstaller.cmd','Cecil-LICENSE.txt','README.md','ru.tsv')
$files+=@(Get-ChildItem src -File -Filter *.cs|ForEach-Object {"src/"+$_.Name})
$files+=@(Get-ChildItem help -File -Filter *.png|ForEach-Object {"help/"+$_.Name})
if($files.Count -ne 26 -or ($files -match 'QA|\.bak|Assembly-CSharp|UnityEngine')){throw 'Unexpected payload'}
$zip=[IO.Compression.ZipFile]::Open($Destination,'Create')
try{
    foreach($name in $files){
        $path=(Resolve-Path -LiteralPath $name).Path
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$path,"BastardBonds-RU/$name")
    }
}finally{$zip.Dispose()}
$read=[IO.Compression.ZipFile]::OpenRead($Destination)
try{
    foreach($file in $files){
        $entry=$read.GetEntry("BastardBonds-RU/$file")
        if(!$entry -or !$entry.Length){throw "Missing $file"}
        $stream=$entry.Open()
        try{
            if((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $file).Hash){throw $file}
        }finally{$stream.Dispose()}
    }
    Write-Host "Verified $($read.Entries.Count) files"
}finally{$read.Dispose()}
